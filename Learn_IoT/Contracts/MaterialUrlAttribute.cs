using System.ComponentModel.DataAnnotations;

namespace Learn_IoT.Contracts;

public sealed class MaterialUrlAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        value is null or "" || (value is string url && url.Length <= 2048 &&
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        uri.Host.Length > 0 && uri.UserInfo.Length == 0 && uri.IsWellFormedOriginalString());
}
