namespace Learn_IoT.Services;

public enum ResultKind { Success, Created, Done, Missing, Invalid, Conflict, Denied, Download, Forbidden }

public record DownloadContent(byte[] Bytes, string ContentType, bool EnableRangeProcessing);

public sealed record ServiceResult
{
    private ServiceResult(ResultKind kind, object? value = null)
    {
        Kind = kind;
        Value = value;
    }

    public ResultKind Kind { get; }
    public object? Value { get; }

    public static ServiceResult Success(object data) => new(ResultKind.Success, data);
    public static ServiceResult Created(object data) => new(ResultKind.Created, data);
    public static ServiceResult Done() => new(ResultKind.Done);
    public static ServiceResult Missing() => new(ResultKind.Missing);
    public static ServiceResult Forbidden() => new(ResultKind.Forbidden);
    public static ServiceResult BadRequest(string message) => new(ResultKind.Invalid, message);
    public static ServiceResult Conflict(string message) => new(ResultKind.Conflict, message);
    public static ServiceResult Denied(string message) => new(ResultKind.Denied, message);
    public static ServiceResult Download(byte[] bytes, string contentType, bool enableRangeProcessing = false) =>
        new(ResultKind.Download, new DownloadContent(bytes, contentType, enableRangeProcessing));
}
