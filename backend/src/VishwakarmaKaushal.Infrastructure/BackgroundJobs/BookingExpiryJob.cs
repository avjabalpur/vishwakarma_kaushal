using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VishwakarmaKaushal.Application.Bookings;

namespace VishwakarmaKaushal.Infrastructure.BackgroundJobs;

/// <summary>
/// Every minute, expires booking requests past their answer deadline. Several API instances may run it at once: each
/// batch skips rows another instance has locked.
/// </summary>
public sealed partial class BookingExpiryJob(IServiceScopeFactory scopes, TimeProvider time, ILogger<BookingExpiryJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);
        do
        {
            try
            {
                int expired;
                do
                {
                    await using var scope = scopes.CreateAsyncScope();
                    expired = await scope.ServiceProvider.GetRequiredService<BookingExpiry>().ExpireDueAsync(stoppingToken).ConfigureAwait(false);
                    if (expired > 0) LogExpired(expired);
                }
                while (expired == BookingExpiry.BatchSize && !stoppingToken.IsCancellationRequested);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
#pragma warning disable CA1031 // a failed run must not stop the job; the next tick tries again
            catch (Exception ex)
#pragma warning restore CA1031
            {
                LogFailed(ex);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Expired {Count} unanswered booking requests")]
    private partial void LogExpired(int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Expiring unanswered booking requests failed")]
    private partial void LogFailed(Exception exception);
}
