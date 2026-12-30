using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Settings;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Feedback;

/// <summary>
/// Customers and professionals send feedback, suggestions and complaints about the platform and read the answers.
/// At most feedback.daily_limit (admin setting) messages per person in 24 hours.
/// </summary>
public sealed class FeedbackSubmission(IFeedbackRepository feedback, IAppSettings settings, IUnitOfWork unitOfWork, ICurrentUser currentUser, IClock clock)
{
    public async Task<Result> SubmitAsync(FeedbackInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var userId = currentUser.RequireUserId();
        var message = input.Message?.Trim();
        var source = input.Source ?? FeedbackSources.Website;
        if (input.Kind is null || !FeedbackKinds.All.Contains(input.Kind) || !FeedbackSources.All.Contains(source)
            || string.IsNullOrEmpty(message) || message.Length > FeedbackRules.MaxMessageLength)
        {
            return FeedbackErrors.Invalid;
        }

        var now = clock.UtcNow;
        var limit = await settings.GetInt64Async(AppSettingKeys.FeedbackDailyLimit, ct).ConfigureAwait(false);
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var sent = await feedback.CountSinceAsync(userId, now.AddDays(-1), ct).ConfigureAwait(false);
        if (sent >= Math.Max(1, limit)) return FeedbackErrors.DailyLimit;

        await feedback.AddAsync(new NewFeedback(Guid.CreateVersion7(now), userId, input.Kind, message, source, now), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>The signed-in person's own messages with the answers, newest first, 10 per page.</summary>
    public Task<PagedResult<MyFeedback>> ListMineAsync(ListQuery list, PageRequest page, CancellationToken ct) =>
        feedback.ListForUserAsync(currentUser.RequireUserId(), list, page, ct);
}
