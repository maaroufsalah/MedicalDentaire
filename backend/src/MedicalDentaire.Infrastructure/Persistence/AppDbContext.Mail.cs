using MedicalDentaire.Domain.Mail;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Persistence;

public sealed partial class AppDbContext
{
    public DbSet<MailSettings> MailSettings => Set<MailSettings>();
    public DbSet<MailTemplate> MailTemplates => Set<MailTemplate>();
    public DbSet<OutboundEmail> OutboundEmails => Set<OutboundEmail>();
    public DbSet<OutboundEmailAttachment> OutboundEmailAttachments => Set<OutboundEmailAttachment>();
    public DbSet<OutboundEmailDocument> OutboundEmailDocuments => Set<OutboundEmailDocument>();
}
