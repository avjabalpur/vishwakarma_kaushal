namespace VishwakarmaKaushal.Application.Common.Abstractions;

/// <summary>
/// Private file storage (identity documents, work photos). Files are never publicly reachable: they are read back
/// only through API endpoints that check permissions. Local disk in development; S3 later (same port).
/// </summary>
public interface IFileStorage
{
    /// <summary>Stores the content under a new random key (e.g. "documents/0193…") and returns that key.</summary>
    Task<string> SaveAsync(Stream content, string folder, CancellationToken cancellationToken);

    /// <summary>Opens a stored file for reading, or null when it does not exist.</summary>
    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);
}
