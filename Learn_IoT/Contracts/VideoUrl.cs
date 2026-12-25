namespace Learn_IoT.Contracts;

internal static class VideoUrl
{
    internal const string Pattern = @"^https://(?:(?:www\.|m\.)?youtube\.com/(?:watch\?v=|shorts/|embed/|live/)|youtu\.be/)[a-zA-Z0-9_-]{11}(?:[?&#][^\s]*)?$";
}
