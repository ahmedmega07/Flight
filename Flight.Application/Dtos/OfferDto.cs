namespace Flight.Application.Dtos;

public class OfferDto
{
    public int OfferIndex { get; set; }
    public string FareFamilyName { get; set; } = string.Empty;
    public decimal PriceDifference { get; set; }
}