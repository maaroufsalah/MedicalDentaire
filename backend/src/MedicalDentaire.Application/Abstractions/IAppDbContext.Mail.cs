using MedicalDentaire.Domain.Mail;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Abstractions;

public partial interface IAppDbContext
{
    DbSet<MailSettings> MailSettings { get; }
    DbSet<MailTemplate> MailTemplates { get; }
    DbSet<OutboundEmail> OutboundEmails { get; }
    DbSet<OutboundEmailAttachment> OutboundEmailAttachments { get; }
    DbSet<OutboundEmailDocument> OutboundEmailDocuments { get; }
}
