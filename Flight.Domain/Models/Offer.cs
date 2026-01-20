using System.Text.Json.Serialization;

namespace Flight.Domain.Models;

public class Offer
{
    [JsonPropertyName("fareFamilyDescription")]
    public string FareFamilyDescription { get; set; } = string.Empty;

    [JsonPropertyName("priceDifference")]
    public decimal PriceDifference { get; set; }

    [JsonPropertyName("offerIndex")]
    public int OfferIndex { get; set; }

    [JsonPropertyName("fareFamilyName")]
    public string FareFamilyName { get; set; } = string.Empty;

    [JsonPropertyName("baggageAllowance")]
    public string BaggageAllowance { get; set; } = string.Empty;

    [JsonPropertyName("cancellationPenalty")]
    public string CancellationPenalty { get; set; } = string.Empty;

    [JsonPropertyName("dateChangePenalty")]
    public string DateChangePenalty { get; set; } = string.Empty;

    [JsonPropertyName("isPrimaryOffer")]
    public bool IsPrimaryOffer { get; set; }
}