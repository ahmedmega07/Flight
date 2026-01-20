using System.Text.Json.Serialization;

namespace Flight.Domain.Models;

public class OfferPrice
{
    [JsonPropertyName("totalCost")]
    public decimal TotalCost { get; set; }

    [JsonPropertyName("adultPrice")]
    public decimal AdultPrice { get; set; }

    [JsonPropertyName("validatingCarrier")]
    public string ValidatingCarrier { get; set; } = string.Empty;

    [JsonPropertyName("isVerified")]
    public bool IsVerified { get; set; }

    [JsonPropertyName("checkRules")]
    public string CheckRules { get; set; } = string.Empty;

    [JsonPropertyName("totalApiCostSAR")]
    public decimal TotalApiCostSAR { get; set; }

    [JsonPropertyName("offers")]
    public List<Offer> Offers { get; set; } = new();
}