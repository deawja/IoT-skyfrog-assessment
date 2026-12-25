using System.Text.Json.Serialization;

namespace Learn_IoT.Models;

[JsonConverter(typeof(JsonStringEnumConverter<DatabaseHealth>))]
public enum DatabaseHealth
{
    [JsonStringEnumMemberName("ok")]
    Ok
}
