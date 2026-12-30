using Npgsql;

namespace VishwakarmaKaushal.Api.Errors;

/// <summary>
/// Problems that are the request's fault although they surface as an exception: a value that cannot be read (such as the
/// date 2026-13-45, thrown in Development) and text with a NUL character, which PostgreSQL cannot store. Both are a bad
/// request, not a server error.
/// </summary>
internal static class BadRequestErrors
{
    public static int StatusFor(Exception exception) => exception switch
    {
        BadHttpRequestException bad => bad.StatusCode,
        PostgresException { SqlState: PostgresErrorCodes.CharacterNotInRepertoire or PostgresErrorCodes.UntranslatableCharacter } =>
            StatusCodes.Status400BadRequest,
        _ => StatusCodes.Status500InternalServerError,
    };
}
