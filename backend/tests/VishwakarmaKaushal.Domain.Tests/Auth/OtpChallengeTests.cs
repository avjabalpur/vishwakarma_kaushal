using VishwakarmaKaushal.Domain.Auth;
using VishwakarmaKaushal.Domain.Users;

namespace VishwakarmaKaushal.Domain.Tests.Auth;

public sealed class OtpChallengeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 6, 0, 0, TimeSpan.Zero);

    private static OtpChallenge NewChallenge() =>
        OtpChallenge.Create(PhoneNumber.Parse("9876543210").Value, "hash", Now, TimeSpan.FromMinutes(5));

    [Fact]
    public void The_right_code_works_once()
    {
        var challenge = NewChallenge();

        Assert.True(challenge.Verify(codeMatches: true, Now.AddMinutes(1)).IsSuccess);
        Assert.Equal(Now.AddMinutes(1), challenge.ConsumedAt);
        Assert.Equal(AuthErrors.OtpExpired, challenge.Verify(codeMatches: true, Now.AddMinutes(2)).Error);
    }

    [Fact]
    public void The_code_expires_exactly_at_the_end_of_its_lifetime()
    {
        Assert.True(NewChallenge().Verify(codeMatches: true, Now.AddMinutes(5).AddTicks(-1)).IsSuccess);
        Assert.Equal(AuthErrors.OtpExpired, NewChallenge().Verify(codeMatches: true, Now.AddMinutes(5)).Error);
    }

    [Fact]
    public void After_five_wrong_guesses_even_the_right_code_is_refused()
    {
        var challenge = NewChallenge();
        for (var guess = 1; guess < OtpChallenge.MaxAttempts; guess++)
        {
            Assert.Equal(AuthErrors.OtpInvalid, challenge.Verify(codeMatches: false, Now).Error);
        }

        Assert.Equal(AuthErrors.OtpTooManyAttempts, challenge.Verify(codeMatches: false, Now).Error);
        Assert.Equal(AuthErrors.OtpTooManyAttempts, challenge.Verify(codeMatches: true, Now).Error);
        Assert.Null(challenge.ConsumedAt);
    }
}
