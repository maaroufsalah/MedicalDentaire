using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Identity;

public sealed record UserDto(Guid Id, string Email, string FullName, bool IsActive, string PreferredLocale, DateTime? LastLoginAt, IReadOnlyList<Guid> RoleIds, IReadOnlyList<string> RoleNames);

public sealed record RoleDto(Guid Id, string Name, string? Description, bool IsSystem, IReadOnlyList<string> Permissions, int UserCount);

public sealed record ListUsers(PageRequest Page) : IQuery<PagedResult<UserDto>>;

public sealed record CreateUser(string Email, string FullName, string Password, string PreferredLocale, IReadOnlyList<Guid> RoleIds) : ICommand<UserDto>;

public sealed record UpdateUser(Guid Id, string FullName, bool IsActive, string PreferredLocale, IReadOnlyList<Guid> RoleIds) : ICommand<UserDto>;

public sealed record ResetUserPassword(Guid Id, string Password) : ICommand<Unit>;

public sealed record ListRoles : IQuery<IReadOnlyList<RoleDto>>;

public sealed record SaveRole(Guid? Id, string Name, string? Description, IReadOnlyList<string> Permissions) : ICommand<RoleDto>;

public sealed record DeleteRole(Guid Id) : ICommand<Unit>;

internal sealed class CreateUserValidator : AbstractValidator<CreateUser>
{
    public CreateUserValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
        RuleFor(x => x.PreferredLocale).Locale();
    }
}

internal sealed class UpdateUserValidator : AbstractValidator<UpdateUser>
{
    public UpdateUserValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PreferredLocale).Locale();
    }
}

internal sealed class ResetUserPasswordValidator : AbstractValidator<ResetUserPassword>
{
    public ResetUserPasswordValidator() => RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
}

internal sealed class SaveRoleValidator : AbstractValidator<SaveRole>
{
    public SaveRoleValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Description).MaximumLength(ValidationRules.Text);
        RuleForEach(x => x.Permissions).Must(p => Permissions.All.Contains(p)).WithErrorCode(ValidationCodes.PermissionUnknown).WithMessage("Unknown permission {PropertyValue}.");
    }
}

internal sealed class UserHandlers(IAppDbContext db, UserManager<User> users, ICurrentUser currentUser, IAuditTrail audit)
    : IQueryHandler<ListUsers, PagedResult<UserDto>>, ICommandHandler<CreateUser, UserDto>, ICommandHandler<UpdateUser, UserDto>,
        ICommandHandler<ResetUserPassword, Unit>
{
    public async Task<PagedResult<UserDto>> Handle(ListUsers query, CancellationToken ct)
    {
        var like = query.Page.Like;
        var source = db.Users.AsNoTracking();
        if (like != null) source = source.Where(u => EF.Functions.ILike(u.FullName, like) || EF.Functions.ILike(u.Email!, like));
        var page = await source
            .OrderBy(u => u.FullName)
            .Select(u => new { u.Id, u.Email, u.FullName, u.IsActive, u.PreferredLocale, u.LastLoginAt })
            .ToPageAsync(query.Page, ct);
        var ids = page.Items.Select(u => u.Id).ToList();
        var roles = await (from ur in db.UserRoles
                           join r in db.Roles on ur.RoleId equals r.Id
                           where ids.Contains(ur.UserId)
                           select new { ur.UserId, r.Id, r.Name }).ToListAsync(ct);
        return new PagedResult<UserDto>(page.Items.Select(u => new UserDto(u.Id, u.Email!, u.FullName, u.IsActive, u.PreferredLocale, u.LastLoginAt,
            roles.Where(r => r.UserId == u.Id).Select(r => r.Id).ToList(), roles.Where(r => r.UserId == u.Id).Select(r => r.Name!).ToList())).ToList(),
            page.Total, page.Page, page.PageSize);
    }

    public async Task<UserDto> Handle(CreateUser c, CancellationToken ct)
    {
        var user = new User { Email = c.Email.Trim(), UserName = c.Email.Trim(), FullName = c.FullName.Trim(), PreferredLocale = c.PreferredLocale, EmailConfirmed = true };
        var result = await users.CreateAsync(user, c.Password);
        ThrowIfFailed(result);
        await SetRolesAsync(user.Id, c.RoleIds, ct);
        audit.Record("UserCreated", nameof(User), user.Id, new { c.Email, c.RoleIds });
        await db.SaveChangesAsync(ct);
        return await GetAsync(user.Id, ct);
    }

    public async Task<UserDto> Handle(UpdateUser c, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == c.Id, ct) ?? throw new NotFoundException("User", c.Id);
        if (user.Id == currentUser.UserId && !c.IsActive) throw new DomainException("CANNOT_DISABLE_SELF", "You cannot disable your own account.");
        user.FullName = c.FullName.Trim();
        user.IsActive = c.IsActive;
        user.PreferredLocale = c.PreferredLocale;
        await SetRolesAsync(user.Id, c.RoleIds, ct);
        if (!c.IsActive)
        {
            // Disabling an account ends its sessions immediately.
            await db.RefreshTokens.Where(t => t.UserId == user.Id).ExecuteDeleteAsync(ct);
        }

        audit.Record("UserUpdated", nameof(User), user.Id, new { c.IsActive, c.RoleIds });
        await db.SaveChangesAsync(ct);
        return await GetAsync(user.Id, ct);
    }

    public async Task<Unit> Handle(ResetUserPassword c, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == c.Id, ct) ?? throw new NotFoundException("User", c.Id);
        var token = await users.GeneratePasswordResetTokenAsync(user);
        ThrowIfFailed(await users.ResetPasswordAsync(user, token, c.Password));
        await db.RefreshTokens.Where(t => t.UserId == user.Id).ExecuteDeleteAsync(ct);
        audit.Record("PasswordReset", nameof(User), user.Id);
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }

    private async Task SetRolesAsync(Guid userId, IReadOnlyList<Guid> roleIds, CancellationToken ct)
    {
        var set = db.UserRoles;
        var valid = await db.Roles.Where(r => roleIds.Contains(r.Id)).Select(r => r.Id).ToListAsync(ct);
        var current = await set.Where(r => r.UserId == userId).ToListAsync(ct);
        set.RemoveRange(current.Where(r => !valid.Contains(r.RoleId)));
        set.AddRange(valid.Where(id => current.All(r => r.RoleId != id)).Select(id => new IdentityUserRole<Guid> { UserId = userId, RoleId = id }));
    }

    private async Task<UserDto> GetAsync(Guid id, CancellationToken ct)
    {
        var page = await Handle(new ListUsers(new PageRequest(1, 200)), ct);
        return page.Items.First(u => u.Id == id);
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (result.Succeeded) return;
        var duplicate = result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName");
        throw duplicate
            ? new ConflictException("EMAIL_TAKEN", "This email is already used.")
            : new DomainException("PASSWORD_POLICY", string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}

internal sealed class RoleHandlers(IAppDbContext db, IAuditTrail audit)
    : IQueryHandler<ListRoles, IReadOnlyList<RoleDto>>, ICommandHandler<SaveRole, RoleDto>, ICommandHandler<DeleteRole, Unit>
{
    public async Task<IReadOnlyList<RoleDto>> Handle(ListRoles query, CancellationToken ct)
    {
        var userRoles = db.UserRoles;
        return await db.Roles.AsNoTracking().OrderByDescending(r => r.IsSystem).ThenBy(r => r.Name)
            .Select(r => new RoleDto(r.Id, r.Name!, r.Description, r.IsSystem,
                r.IsSystem ? new List<string>() : r.Permissions.Select(p => p.Permission).ToList(),
                userRoles.Count(u => u.RoleId == r.Id)))
            .ToListAsync(ct);
    }

    public async Task<RoleDto> Handle(SaveRole c, CancellationToken ct)
    {
        var role = c.Id is { } id
            ? await db.Roles.Include(r => r.Permissions).FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException("Role", id)
            : db.Roles.Add(new Role()).Entity;
        if (role.IsSystem) throw new DomainException("SYSTEM_ROLE", "The administrator role cannot be modified.");
        role.Name = c.Name.Trim();
        role.NormalizedName = role.Name.ToUpperInvariant();
        role.Description = c.Description;
        role.Permissions.RemoveAll(p => !c.Permissions.Contains(p.Permission));
        foreach (var p in c.Permissions.Distinct().Where(p => role.Permissions.All(x => x.Permission != p)))
        {
            role.Permissions.Add(new RolePermission { RoleId = role.Id, Permission = p });
        }

        audit.Record("RoleSaved", nameof(Role), role.Id, new { role.Name, c.Permissions });
        await db.SaveChangesAsync(ct);
        return (await Handle(new ListRoles(), ct)).First(r => r.Id == role.Id);
    }

    public async Task<Unit> Handle(DeleteRole c, CancellationToken ct)
    {
        var role = await db.Roles.Include(r => r.Permissions).FirstOrDefaultAsync(r => r.Id == c.Id, ct) ?? throw new NotFoundException("Role", c.Id);
        if (role.IsSystem) throw new DomainException("SYSTEM_ROLE", "The administrator role cannot be deleted.");
        if (await db.UserRoles.AnyAsync(r => r.RoleId == c.Id, ct))
        {
            throw new ConflictException("ROLE_IN_USE", "Remove this role from its users first.");
        }

        db.Remove(role);
        audit.Record("RoleDeleted", nameof(Role), role.Id, new { role.Name, Permissions = role.Permissions.Select(p => p.Permission).ToList() });
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }
}

// ---------- Audit log ----------

public sealed record AuditLogDto(Guid Id, DateTime At, string? UserName, string Action, string EntityType, string? EntityId, string? Changes, string? Ip);

public sealed record ListAuditLogs(PageRequest Page, string? EntityType, Guid? UserId, DateOnly? From, DateOnly? To) : IQuery<PagedResult<AuditLogDto>>;

internal sealed class AuditHandlers(IAppDbContext db) : IQueryHandler<ListAuditLogs, PagedResult<AuditLogDto>>
{
    public Task<PagedResult<AuditLogDto>> Handle(ListAuditLogs q, CancellationToken ct)
    {
        var fromUtc = q.From?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = q.To?.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var like = q.Page.Like;
        return (from a in db.AuditLogs.AsNoTracking()
                join u in db.Users.AsNoTracking() on a.UserId equals u.Id into users
                from u in users.DefaultIfEmpty()
                where (q.EntityType == null || a.EntityType == q.EntityType)
                      && (q.UserId == null || a.UserId == q.UserId)
                      && (fromUtc == null || a.At >= fromUtc) && (toUtc == null || a.At < toUtc)
                      && (like == null || EF.Functions.ILike(a.Action, like) || EF.Functions.ILike(a.EntityType, like) || (a.EntityId != null && EF.Functions.ILike(a.EntityId, like)))
                orderby a.At descending
                select new AuditLogDto(a.Id, a.At, u != null ? u.FullName : null, a.Action, a.EntityType, a.EntityId, a.Changes, a.Ip))
            .ToPageAsync(q.Page, ct);
    }
}
