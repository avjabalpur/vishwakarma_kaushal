using System.Buffers.Binary;
using VishwakarmaKaushal.Application.Common;

namespace VishwakarmaKaushal.Application.Tests.Common;

public sealed class UploadRulesTests
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    [Fact]
    public void The_type_comes_from_the_content_of_the_file()
    {
        Assert.Equal("image/jpeg", FileRules.DetectContentType([0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.Equal("image/png", FileRules.DetectContentType(PngSignature));
        Assert.Equal("image/webp", FileRules.DetectContentType("RIFF0000WEBP"u8));
        Assert.Equal("application/pdf", FileRules.DetectContentType("%PDF-1.7"u8));
        Assert.Null(FileRules.DetectContentType("MZ program"u8));
        Assert.Null(FileRules.DetectContentType("<svg/>"u8));
        Assert.Null(FileRules.DetectContentType([]));
    }

    [Fact]
    public void A_jpeg_loses_its_location_and_comments_but_not_its_picture()
    {
        byte[] start = [0xFF, 0xD8], jfif = Segment(0xE0, "JFIF"u8), exif = Segment(0xE1, "Exif GPS"u8), comment = Segment(0xFE, "home"u8);
        byte[] picture = [0xFF, 0xDA, 0x00, 0x02, 1, 2, 3, 0xFF, 0xD9];

        Assert.Equal([.. start, .. jfif, .. picture], ImageMetadata.Strip([.. start, .. jfif, .. exif, .. comment, .. picture], "image/jpeg")!);
    }

    [Fact]
    public void A_png_loses_its_text_and_location_but_not_its_picture()
    {
        byte[] picture = Chunk("IDAT"u8, [1, 2, 3]), end = Chunk("IEND"u8, []);

        Assert.Equal([.. PngSignature, .. picture, .. end], ImageMetadata.Strip(
            [.. PngSignature, .. Chunk("eXIf"u8, [9]), .. Chunk("tEXt"u8, [9]), .. picture, .. end], "image/png")!);
    }

    [Fact]
    public void A_webp_loses_its_metadata_and_says_so()
    {
        byte[] flags = WebpChunk("VP8X"u8, [0x0C, 0]), picture = WebpChunk("VP8 "u8, [1, 2]);

        var stripped = ImageMetadata.Strip(Webp([.. flags, .. picture, .. WebpChunk("EXIF"u8, [9, 9])]), "image/webp");

        Assert.Equal(Webp([.. WebpChunk("VP8X"u8, [0, 0]), .. picture]), stripped!);
    }

    [Fact]
    public void A_damaged_or_other_file_is_not_a_photo()
    {
        Assert.Null(ImageMetadata.Strip([0xFF, 0xD8, 0xFF, 0xE1, 0x7F, 0xFF], "image/jpeg")); // says it is longer than it is
        Assert.Null(ImageMetadata.Strip([.. PngSignature, 0xFF, 0xFF, 0xFF, 0xFF, 1, 2, 3, 4, 5, 6, 7, 8], "image/png"));
        Assert.Null(ImageMetadata.Strip("RIFF0000WEBP"u8, "image/webp"));
        Assert.Null(ImageMetadata.Strip("%PDF-1.7"u8, "application/pdf"));
    }

    private static byte[] Segment(byte marker, ReadOnlySpan<byte> data) => [0xFF, marker, 0, (byte)(data.Length + 2), .. data];

    private static byte[] Chunk(ReadOnlySpan<byte> type, byte[] data) => [0, 0, 0, (byte)data.Length, .. type, .. data, 7, 7, 7, 7];

    private static byte[] WebpChunk(ReadOnlySpan<byte> type, byte[] data) => [.. type, (byte)data.Length, 0, 0, 0, .. data];

    private static byte[] Webp(byte[] chunks)
    {
        byte[] file = [.. "RIFF0000WEBP"u8, .. chunks];
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(4), (uint)(file.Length - 8));
        return file;
    }
}
