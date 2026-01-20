using System;
using Flight.Domain.Models;
using Microsoft.Extensions.Caching.Memory;

namespace Flight.Infrastructure.Cache;

public class FlightSearchCache : IFlightSearchCache
{
    private readonly IMemoryCache _memoryCache;

    public FlightSearchCache(IMemoryCache memoryCache)
    {
        _memoryCache = memoryCache;
    }

    public void Set(string key, FlightSearchResponse response, TimeSpan expiration)
    {
      
        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration
        };

        _memoryCache.Set(key, response, options);
    }

    public bool TryGet(string key, out FlightSearchResponse? response)
    {
        if (_memoryCache.TryGetValue(key, out var cached) && cached is FlightSearchResponse)
        {
            response = (FlightSearchResponse)cached!;
            return true;
        }

        response = null;
        return false;
    }
}
