using System.Text.Json.Serialization;

namespace Learn_IoT.Models;

[JsonConverter(typeof(JsonStringEnumConverter<CampSessionStatus>))]
public enum CampSessionStatus { Upcoming, Active, Completed }
