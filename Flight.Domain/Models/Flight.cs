using System.Text.Json.Serialization;

namespace Flight.Domain.Models;

public class FlightModel
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("validatingCarrier")]
    public string ValidatingCarrier { get; set; } = string.Empty;

    [JsonPropertyName("isNdc")]
    public bool IsNdc { get; set; }

    [JsonPropertyName("price")]
    public decimal Price { get; set; }

    [JsonPropertyName("departureTime")]
    public string DepartureTime { get; set; } = string.Empty;

    [JsonPropertyName("arrivalTime")]
    public string ArrivalTime { get; set; } = string.Empty;
}