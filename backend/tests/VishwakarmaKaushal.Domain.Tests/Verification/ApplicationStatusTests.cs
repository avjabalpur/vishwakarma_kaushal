using VishwakarmaKaushal.Domain.Verification;

namespace VishwakarmaKaushal.Domain.Tests.Verification;

public sealed class ApplicationStatusTests
{
    [Theory]
    [InlineData(ApplicationStatus.Draft, true, false, true)]
    [InlineData(ApplicationStatus.Submitted, false, true, true)]
    [InlineData(ApplicationStatus.UnderReview, false, true, true)]
    [InlineData(ApplicationStatus.ChangesRequested, true, false, true)]
    [InlineData(ApplicationStatus.Approved, false, false, false)]
    [InlineData(ApplicationStatus.Rejected, false, false, false)]
    [InlineData(ApplicationStatus.Withdrawn, false, false, false)]
    public void No_step_of_an_application_can_be_skipped(string status, bool canSubmit, bool canDecide, bool open)
    {
        Assert.Equal(canSubmit ? null : VerificationErrors.NotEditable, ApplicationStatus.CanSubmit(status).Error);
        Assert.Equal(canDecide ? null : VerificationErrors.NotAwaitingDecision, ApplicationStatus.CanDecide(status).Error);
        Assert.Equal(open, ApplicationStatus.IsOpen(status));
    }
}
