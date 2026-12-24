namespace Learn_IoT.Controllers;

internal static class UploadMedia
{
    internal static string? DetectMediaType(ReadOnlySpan<byte> data)
    {
        if (data.Length < 16) return null;
        if (data.StartsWith(new byte[] { 0xff, 0xd8, 0xff })) return "image/jpeg";
        if (data.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) &&
            data[12..].StartsWith("IHDR"u8)) return "image/png";
        if (data.StartsWith("RIFF"u8) && data[8..].StartsWith("WEBPVP8"u8)) return "image/webp";
        if (data[4..].StartsWith("ftyp"u8) &&
            (data[8..].StartsWith("iso"u8) || data[8..].StartsWith("mp4"u8) ||
             data[8..].StartsWith("avc1"u8) || data[8..].StartsWith("M4V "u8)))
            return "video/mp4";
        return null;
    }
}
