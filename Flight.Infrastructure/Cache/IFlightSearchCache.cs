using Flight.Domain.Models;

namespace Flight.Infrastructure.Cache;

public interface IFlightSearchCache
{
    void Set(string key, FlightSearchResponse response, TimeSpan expiration);

    bool TryGet(string key, out FlightSearchResponse? response);
}