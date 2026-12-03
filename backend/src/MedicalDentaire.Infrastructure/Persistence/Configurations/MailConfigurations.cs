using MedicalDentaire.Domain.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MedicalDentaire.Infrastructure.Persistence.Configurations;

internal sealed class MailSettingsConfiguration : IEntityTypeConfiguration<MailSettings>
{
    public void Configure(EntityTypeBuilder<MailSettings> b)
    {
        b.HasIndex(x => x.TenantId).IsUnique();
        b.Property(x => x.Version).IsRowVersion();
        b.Property(x => x.Host).HasMaxLength(200);
        b.Property(x => x.Username).HasMaxLength(200);
        b.Property(x => x.PasswordProtected).HasMaxLength(2000);
        b.Property(x => x.SenderName).HasMaxLength(200);
        b.Property(x => x.SenderAddress).HasMaxLength(200);
        b.Property(x => x.ReplyTo).HasMaxLength(200);
    }
}

internal sealed class MailTemplateConfiguration : IEntityTypeConfiguration<MailTemplate>
{
    public void Configure(EntityTypeBuilder<MailTemplate> b)
    {
        b.Property(x => x.Key).HasMaxLength(40);
        b.Property(x => x.Subject).HasMaxLength(300);
        b.Property(x => x.Body).HasMaxLength(10000);
        b.HasIndex(x => new { x.TenantId, x.Key, x.Language }).IsUnique();
    }
}

internal sealed class OutboundEmailConfiguration : IEntityTypeConfiguration<OutboundEmail>
{
    public void Configure(EntityTypeBuilder<OutboundEmail> b)
    {
        b.ToTable("outbound_emails");
        b.Property(x => x.To).HasMaxLength(2000);
        b.Property(x => x.Cc).HasMaxLength(2000);
        b.Property(x => x.Subject).HasMaxLength(300);
        b.Property(x => x.Body).HasMaxLength(20000);
        b.Property(x => x.LastError).HasMaxLength(1000);
        // The worker picks queued e-mails across tenants by due time.
        b.HasIndex(x => new { x.Status, x.NextAttemptAt });
        b.HasIndex(x => new { x.TenantId, x.PartnerId, x.Purpose });
        b.HasMany(x => x.Attachments).WithOne().HasForeignKey(x => x.OutboundEmailId).OnDelete(DeleteBehavior.ClientCascade);
        b.HasMany(x => x.Documents).WithOne().HasForeignKey(x => x.OutboundEmailId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class OutboundEmailAttachmentConfiguration : IEntityTypeConfiguration<OutboundEmailAttachment>
{
    public void Configure(EntityTypeBuilder<OutboundEmailAttachment> b)
    {
        b.ToTable("outbound_email_attachments");
        b.Property(x => x.FileName).HasMaxLength(200);
        b.Property(x => x.ContentType).HasMaxLength(100);
    }
}

internal sealed class OutboundEmailDocumentConfiguration : IEntityTypeConfiguration<OutboundEmailDocument>
{
    public void Configure(EntityTypeBuilder<OutboundEmailDocument> b)
    {
        b.ToTable("outbound_email_documents");
        b.HasIndex(x => new { x.TenantId, x.DocumentType, x.DocumentId });
    }
}
