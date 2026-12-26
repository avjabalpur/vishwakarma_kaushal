using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VishwakarmaKaushal.Application.Commission;

namespace VishwakarmaKaushal.Infrastructure.BackgroundJobs;

/// <summary>
/// Every hour, brings professionals' commission standing up to date: blocks those with an overdue amount, unblocks
/// those who paid and sends the one reminder before an amount falls due. Each professional is checked in a transaction
/// that locks their row, so several API instances may run it at once.
/// </summary>
public sealed partial class CommissionStandingJob(IServiceScopeFactory scopes, TimeProvider time, ILogger<CommissionStandingJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var checkedCount = await scope.ServiceProvider.GetRequiredService<CommissionStanding>().CheckAllAsync(stoppingToken)
                    .ConfigureAwait(false);
                if (checkedCount > 0) LogChecked(checkedCount);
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

    [LoggerMessage(Level = LogLevel.Information, Message = "Checked the commission standing of {Count} professionals")]
    private partial void LogChecked(int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Checking commission standing failed")]
    private partial void LogFailed(Exception exception);
}
