using Flight.Domain.Models;

namespace Flight.Infrastructure.ExternalApis;

public interface IFlightSearchApiClient
{
    Task<FlightSearchResponse> SearchFlightsAsync(
        string origin,
        string destination,
        string flightDate,
        string returnDate);
}