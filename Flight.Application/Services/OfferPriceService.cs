
using Flight.Application.Dtos;
using Flight.Domain.Models;
using Flight.Domain.Results;
using Flight.Infrastructure.Cache;
using Flight.Infrastructure.ExternalApis;

namespace Flight.Application.Services;

public class OfferPriceService : IOfferPriceService
{
    private readonly IFlightSearchApiClient _flightSearchApiClient;
    private readonly IOfferPriceApiClient _offerPriceApiClient;
    private readonly IFlightSearchCache _cache;
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromHours(1);

    public OfferPriceService(
        IFlightSearchApiClient flightSearchApiClient,
        IOfferPriceApiClient offerPriceApiClient,
        IFlightSearchCache cache)
    {
        _flightSearchApiClient = flightSearchApiClient;
        _offerPriceApiClient = offerPriceApiClient;
        _cache = cache;
    }

    public async Task<Result<OfferPriceResponseDto>> GetOfferPriceAsync(GetOfferPriceRequest request)
    {
        try
        {
            if (request == null) return new Result<OfferPriceResponseDto>.Failure("Request cannot be null");

            // include ReturnDate so cache entries are unique per full request
            var cacheKey = $"{request.OriginAirportCode}_{request.DestinationAirportCode}_{request.FlightDate}_{request.ReturnDate}";

            FlightSearchResponse searchResponse;
            if (_cache.TryGet(cacheKey, out var cachedResponse))
            {
                searchResponse = cachedResponse!;
            }
            else
            {
                searchResponse = await _flightSearchApiClient.SearchFlightsAsync(request.OriginAirportCode, request.DestinationAirportCode, request.FlightDate, request.ReturnDate);
                _cache.Set(cacheKey, searchResponse, CacheExpiration);
            }

         
            var ndcFlight = searchResponse.RecommendedFlights.FirstOrDefault(f => f.IsNdc && f.ValidatingCarrier == "AI");
            if (ndcFlight == null)
                return new Result<OfferPriceResponseDto>.Failure("No NDC-enabled flight found for carrier AI");

   
            var sessionId = searchResponse.GetSessionId();
            var offerPrice = await _offerPriceApiClient.GetOfferPriceAsync(sessionId, ndcFlight.Id);

     
            var offerDtos = offerPrice.Offers.Take(3).Select(o => new OfferDto
            {
                OfferIndex = o.OfferIndex,
                FareFamilyName = o.FareFamilyName,
                PriceDifference = o.PriceDifference
            }).ToList();

            var responseDto = new OfferPriceResponseDto
            {
                TotalCost = offerPrice.TotalCost,
                AdultPrice = offerPrice.AdultPrice,
                ValidatingCarrier = offerPrice.ValidatingCarrier,
                IsVerified = offerPrice.IsVerified,
                Offers = offerDtos
            };

            return new Result<OfferPriceResponseDto>.Success(responseDto);
        }
        catch (Exception ex)
        {
            return new Result<OfferPriceResponseDto>.Failure(
                $"Error getting offer price: {ex.Message}");
        }
    }
}