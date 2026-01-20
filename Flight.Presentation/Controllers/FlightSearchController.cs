using Flight.Application.Dtos;
using Flight.Application.Services;
using Flight.Domain.Results;
using Microsoft.AspNetCore.Mvc;

namespace Flight.Presentation.Controllers;

[ApiController]
[Route("api/en/[controller]")]
public class FlightSearchController : ControllerBase
{
    private readonly IOfferPriceService _offerPriceService;

    public FlightSearchController(IOfferPriceService offerPriceService)
    {
        _offerPriceService = offerPriceService;
    }

 
    [HttpPost("offer-price")]
    public async Task<IActionResult> GetOfferPrice([FromBody] GetOfferPriceRequest request)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var result = await _offerPriceService.GetOfferPriceAsync(request);

        return result switch
        {
            Result<OfferPriceResponseDto>.Success successResult => Ok(successResult.Data),
            Result<OfferPriceResponseDto>.Failure failureResult => BadRequest(new { error = failureResult.ErrorMessage }),
            _ => StatusCode(500, new { error = "Unknown error" })
        };
    }
}