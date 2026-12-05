using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using VishwakarmaKaushal.Application.Common.Abstractions;

namespace VishwakarmaKaushal.Infrastructure.Storage;

/// <summary>Settings from "Storage". Provider = "Local" until S3 is set up.</summary>
public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string Provider { get; init; } = "Local";

    /// <summary>Folder for Local storage; relative paths are resolved against the API's content root.</summary>
    public string LocalPath { get; init; } = "App_Data/uploads";
}

/// <summary>
/// Stores files on the local disk, outside any web-served folder. Keys are random ("documents/{uuid}"), never names
/// or phone numbers. Files are only reachable through authorized API endpoints.
/// </summary>
public sealed partial class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<StorageOptions> options, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(environment);
        _root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.Value.LocalPath));
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream content, string folder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!SafeFolder().IsMatch(folder))
        {
            throw new ArgumentException("Invalid storage folder.", nameof(folder));
        }

        var key = $"{folder}/{Guid.CreateVersion7():N}";
        var path = ResolvePath(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(file, cancellationToken).ConfigureAwait(false);
        return key;
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken)
    {
        var path = ResolvePath(storageKey);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
            : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        var path = ResolvePath(storageKey);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    /// <summary>Maps a key to a path and refuses anything that would escape the storage root.</summary>
    private string ResolvePath(string storageKey)
    {
        if (!SafeKey().IsMatch(storageKey))
        {
            throw new ArgumentException("Invalid storage key.", nameof(storageKey));
        }

        var path = Path.GetFullPath(Path.Combine(_root, storageKey));
        if (!path.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException("Invalid storage key.", nameof(storageKey));
        }

        return path;
    }

    [GeneratedRegex("^[a-z][a-z-]{0,30}$")]
    private static partial Regex SafeFolder();

    [GeneratedRegex("^[a-z][a-z-]{0,30}/[0-9a-f]{32}$")]
    private static partial Regex SafeKey();
}
