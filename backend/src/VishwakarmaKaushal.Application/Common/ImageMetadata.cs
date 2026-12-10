using System.Buffers.Binary;

namespace VishwakarmaKaushal.Application.Common;

/// <summary>
/// Removes hidden metadata from public photos without re-encoding them: EXIF (which can hold the GPS location of a
/// customer's home and the camera), XMP, IPTC and comments. The image data itself is copied unchanged. The website
/// already re-draws photos before upload (which drops metadata and applies the rotation); this is the server's own
/// guarantee. A JPEG that relied on EXIF rotation may show turned when uploaded without the website.
/// </summary>
public static class ImageMetadata
{
    /// <summary>The photo without metadata, or null when it is not a well-formed JPEG, PNG or WebP.</summary>
    public static byte[]? Strip(ReadOnlySpan<byte> data, string contentType) => contentType switch
    {
        "image/jpeg" => StripJpeg(data),
        "image/png" => StripPng(data),
        "image/webp" => StripWebp(data),
        _ => null,
    };

    private static byte[]? StripJpeg(ReadOnlySpan<byte> data)
    {
        if (data.Length < 4 || data[0] != 0xFF || data[1] != 0xD8) return null;
        using var output = new MemoryStream(data.Length);
        output.Write(data[..2]);
        var position = 2;
        while (position + 4 <= data.Length)
        {
            if (data[position] != 0xFF) return null;
            var marker = data[position + 1];
            if (marker == 0xFF) { position++; continue; } // fill byte
            if (marker is 0x01 or (>= 0xD0 and <= 0xD7))
            {
                output.Write(data.Slice(position, 2));
                position += 2;
                continue;
            }

            if (marker == 0xDA)
            {
                // start of scan: the compressed image and the end marker follow; copy the rest as it is
                output.Write(data[position..]);
                return output.ToArray();
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(position + 2, 2));
            if (length < 2 || position + 2 + length > data.Length) return null;
            // APP1: EXIF and XMP; APP12, APP13: camera and IPTC data; COM: comments. APP0 (JFIF), APP2 (colour
            // profile) and APP14 (Adobe colour) stay, so colours look right.
            var drop = marker is 0xE1 or 0xEC or 0xED or 0xFE;
            if (!drop) output.Write(data.Slice(position, 2 + length));
            position += 2 + length;
        }

        return null;
    }

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static byte[]? StripPng(ReadOnlySpan<byte> data)
    {
        if (data.Length < 8 || !data[..8].SequenceEqual(PngSignature)) return null;
        using var output = new MemoryStream(data.Length);
        output.Write(data[..8]);
        var position = 8;
        while (position + 12 <= data.Length)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(position, 4));
            if (length > int.MaxValue - 12 || position + 12 + (int)length > data.Length) return null;
            var type = data.Slice(position + 4, 4);
            var size = 12 + (int)length;
            var drop = type.SequenceEqual("eXIf"u8) || type.SequenceEqual("tEXt"u8) || type.SequenceEqual("zTXt"u8)
                || type.SequenceEqual("iTXt"u8) || type.SequenceEqual("tIME"u8);
            if (!drop) output.Write(data.Slice(position, size));
            position += size;
            if (type.SequenceEqual("IEND"u8)) return output.ToArray();
        }

        return null;
    }

    private static byte[]? StripWebp(ReadOnlySpan<byte> data)
    {
        if (data.Length < 12 || !data[..4].SequenceEqual("RIFF"u8) || !data.Slice(8, 4).SequenceEqual("WEBP"u8)) return null;
        var riffEnd = 8 + (long)BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(4, 4));
        if (riffEnd > data.Length) return null;

        using var output = new MemoryStream(data.Length);
        output.Write(data[..12]);
        var position = 12;
        while (position + 8 <= riffEnd)
        {
            var type = data.Slice(position, 4);
            var length = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(position + 4, 4));
            var padded = length + (length & 1);
            if (position + 8 + padded > riffEnd) return null;
            var chunk = data.Slice(position, 8 + (int)padded);
            if (type.SequenceEqual("VP8X"u8) && length >= 1)
            {
                var copy = chunk.ToArray();
                copy[8] &= unchecked((byte)~(0x08 | 0x04)); // no EXIF, no XMP any more
                output.Write(copy);
            }
            else if (!type.SequenceEqual("EXIF"u8) && !type.SequenceEqual("XMP "u8))
            {
                output.Write(chunk);
            }

            position += 8 + (int)padded;
        }

        var result = output.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(4, 4), (uint)(result.Length - 8));
        return result;
    }
}
