using System.Collections.Concurrent;
using MedicalDentaire.Application.Mail;

namespace MedicalDentaire.IntegrationTests.Infrastructure;

/// <summary>Captures the messages the outbound worker would send through SMTP.</summary>
public sealed class FakeEmailSender : IEmailSender
{
    public ConcurrentQueue<(SmtpConnection Smtp, EmailMessage Message)> Sent { get; } = new();

    public Task SendAsync(SmtpConnection smtp, EmailMessage message, CancellationToken cancellationToken)
    {
        Sent.Enqueue((smtp, message));
        return Task.CompletedTask;
    }
}
