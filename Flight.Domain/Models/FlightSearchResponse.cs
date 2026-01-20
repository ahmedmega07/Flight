using System.Text.Json.Serialization;

namespace Flight.Domain.Models;

public class FlightSearchResponse
{
    [JsonPropertyName("flightSearchSessionId")]
    public string? FlightSearchSessionId { get; set; }

    [JsonPropertyName("flightRequestSessionId")]
    public string? FlightRequestSessionId { get; set; }

    [JsonPropertyName("recommendedFlights")]
    public List<FlightModel> RecommendedFlights { get; set; } = new();

   
    public string GetSessionId()
    {
        return !string.IsNullOrEmpty(FlightRequestSessionId)
            ? FlightRequestSessionId
            : FlightSearchSessionId ?? string.Empty;
    }
}