namespace Learn_IoT.Models;

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<HelpReason>))]
public enum HelpReason { Error, RaisedHand, StaffObservation, Other }
