namespace VishwakarmaKaushal.Application.Common;

/// <summary>
/// What uploads are accepted. The content type is decided from the file's first bytes (its signature), never from
/// the name or the browser's claim, so a renamed executable cannot pass as a PDF or photo.
/// </summary>
public static class FileRules
{
    public const long MaxDocumentBytes = 5 * 1024 * 1024;
    public const long MaxPhotoBytes = 5 * 1024 * 1024;

    public static readonly IReadOnlySet<string> DocumentTypes = new HashSet<string> { "image/jpeg", "image/png", "image/webp", "application/pdf" };
    public static readonly IReadOnlySet<string> PhotoTypes = new HashSet<string> { "image/jpeg", "image/png", "image/webp" };

    /// <summary>Detects JPEG, PNG, WebP or PDF from the first bytes; null for anything else.</summary>
    public static string? DetectContentType(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) return "image/jpeg";
        if (header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return "image/png";
        if (header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8)) return "image/webp";
        if (header.Length >= 5 && header[..5].SequenceEqual("%PDF-"u8)) return "application/pdf";
        return null;
    }
}
