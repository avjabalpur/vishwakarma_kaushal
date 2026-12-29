using Npgsql;

namespace VishwakarmaKaushal.Api.Errors;

/// <summary>
/// PostgreSQL text cannot hold a NUL character, so a request that sends one (in a search or any other text) is a bad
/// request (400), not a server error.
/// </summary>
internal static class UnstorableText
{
    public static int StatusFor(Exception exception) =>
        exception is PostgresException { SqlState: PostgresErrorCodes.CharacterNotInRepertoire or PostgresErrorCodes.UntranslatableCharacter }
            ? StatusCodes.Status400BadRequest
            : StatusCodes.Status500InternalServerError;
}
