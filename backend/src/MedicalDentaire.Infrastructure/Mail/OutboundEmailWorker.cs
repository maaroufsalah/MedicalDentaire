using MedicalDentaire.Application.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MedicalDentaire.Infrastructure.Mail;

/// <summary>
/// Sends the queued e-mails in the background (poll every <c>Mail:PollSeconds</c>, 10 s by default). One API instance
/// runs it; a second instance would need a row lock (FOR UPDATE SKIP LOCKED) before scaling out.
/// </summary>
internal sealed class OutboundEmailWorker(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<OutboundEmailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue("Mail:PollSeconds", 10)));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                int processed;
                do
                {
                    await using var scope = scopes.CreateAsyncScope();
                    processed = await scope.ServiceProvider.GetRequiredService<IOutboundEmailProcessor>().ProcessDueAsync(stoppingToken);
                }
                while (processed > 0 && !stoppingToken.IsCancellationRequested);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Database unreachable for a moment: try again at the next tick.
                logger.LogWarning(ex, "Outbound e-mail queue could not be processed");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
