namespace Learn_IoT.Models;

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<HelpStatus>))]
public enum HelpStatus { Waiting, InProgress, Closed }
