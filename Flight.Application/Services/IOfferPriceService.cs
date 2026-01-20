using Flight.Application.Dtos;
using Flight.Domain.Results;

namespace Flight.Application.Services;

public interface IOfferPriceService
{
    Task<Result<OfferPriceResponseDto>> GetOfferPriceAsync(GetOfferPriceRequest request);
}