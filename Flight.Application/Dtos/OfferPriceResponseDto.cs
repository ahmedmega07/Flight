namespace Flight.Application.Dtos;

public class OfferPriceResponseDto
{
    public decimal TotalCost { get; set; }
    public decimal AdultPrice { get; set; }
    public string ValidatingCarrier { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public List<OfferDto> Offers { get; set; } = new();
}