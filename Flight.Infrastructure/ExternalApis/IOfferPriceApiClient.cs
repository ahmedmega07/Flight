using Flight.Domain.Models;

namespace Flight.Infrastructure.ExternalApis;

public interface IOfferPriceApiClient
{
    Task<OfferPrice> GetOfferPriceAsync(string flightRequestSessionId, string selectedFlightId);
}