using VishwakarmaKaushal.Application.Common.Abstractions;

namespace VishwakarmaKaushal.Infrastructure.Common;

public sealed class SystemClock(TimeProvider timeProvider) : IClock
{
    public DateTimeOffset UtcNow => timeProvider.GetUtcNow();
}
