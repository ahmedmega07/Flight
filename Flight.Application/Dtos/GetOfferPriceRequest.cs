using System.ComponentModel.DataAnnotations;

namespace Flight.Application.Dtos;

public class GetOfferPriceRequest
{
    [Required(ErrorMessage = "Origin airport code is required")]
    public string OriginAirportCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Destination airport code is required")]
    public string DestinationAirportCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Flight date is required")]
    [RegularExpression(@"^\d{4}-\d{2}-\d{2}$", ErrorMessage = "Flight date must be in yyyy-MM-dd format")]
    public string FlightDate { get; set; } = string.Empty;

    [Required(ErrorMessage = "Return date is required")]
    [RegularExpression(@"^\d{4}-\d{2}-\d{2}$", ErrorMessage = "Return date must be in yyyy-MM-dd format")]
    public string ReturnDate { get; set; } = string.Empty;
}