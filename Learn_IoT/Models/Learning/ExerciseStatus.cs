using System.Text.Json.Serialization;

namespace Learn_IoT.Models;

[JsonConverter(typeof(JsonStringEnumConverter<ExerciseStatus>))]
public enum ExerciseStatus
{
    NotSubmitted,
    Pending,
    Passed,
    Failed
}
