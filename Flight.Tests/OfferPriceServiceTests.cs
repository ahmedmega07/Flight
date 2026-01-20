using Flight.Application.Dtos;
using Flight.Application.Services;
using Flight.Domain.Models;
using Flight.Domain.Results;
using Flight.Infrastructure.Cache;
using Flight.Infrastructure.ExternalApis;
using Moq;
using Xunit;

namespace Flight.Tests;

public class OfferPriceServiceTests
{
    #region Test Setup & Helpers

    private Mock<IFlightSearchApiClient> CreateMockFlightSearchApiClient()
    {
        return new Mock<IFlightSearchApiClient>();
    }

    private Mock<IOfferPriceApiClient> CreateMockOfferPriceApiClient()
    {
        return new Mock<IOfferPriceApiClient>();
    }

    private Mock<IFlightSearchCache> CreateMockCache()
    {
        return new Mock<IFlightSearchCache>();
    }

    private FlightSearchResponse CreateValidFlightSearchResponse(bool isNdc = true, string validatingCarrier = "AI")
    {
        return new FlightSearchResponse
        {
            FlightRequestSessionId = "session-123",
            FlightSearchSessionId = null,
            RecommendedFlights = new List<FlightModel>
            {
                new FlightModel
                {
                    Id = "flight-001",
                    IsNdc = isNdc,
                    ValidatingCarrier = validatingCarrier,
                    Price = 3334.0m,
                    DepartureTime = "10:00",
                    ArrivalTime = "14:00"
                }
            }
        };
    }

    private OfferPrice CreateValidOfferPrice()
    {
        return new OfferPrice
        {
            TotalCost = 3334.0m,
            AdultPrice = 3334.0m,
            ValidatingCarrier = "BA",
            IsVerified = true,
            CheckRules = "Fare Family: BASIC ECONOMY",
            TotalApiCostSAR = 2778.0m,
            Offers = new List<Offer>
            {
                new Offer
                {
                    OfferIndex = 0,
                    FareFamilyName = "BASIC ECONOMY",
                    BaggageAllowance = "1 piece(s)",
                    CancellationPenalty = "Non-refundable",
                    DateChangePenalty = "Not changeable",
                    IsPrimaryOffer = true,
                    PriceDifference = 0
                },
                new Offer
                {
                    OfferIndex = 1,
                    FareFamilyName = "STANDARD ECONOMY",
                    BaggageAllowance = "1 piece(s)",
                    CancellationPenalty = "Non-refundable",
                    DateChangePenalty = "Not changeable",
                    IsPrimaryOffer = false,
                    PriceDifference = 287
                },
                new Offer
                {
                    OfferIndex = 2,
                    FareFamilyName = "ECONOMY SELECT",
                    BaggageAllowance = "1 piece(s)",
                    CancellationPenalty = "Non-refundable",
                    DateChangePenalty = "Not changeable",
                    IsPrimaryOffer = false,
                    PriceDifference = 624
                },
                new Offer
                {
                    OfferIndex = 3,
                    FareFamilyName = "ECONOMY SELECT PRO",
                    BaggageAllowance = "1 piece(s)",
                    CancellationPenalty = "Non-refundable",
                    DateChangePenalty = "Not changeable",
                    IsPrimaryOffer = false,
                    PriceDifference = 725
                }
            }
        };
    }

    private GetOfferPriceRequest CreateValidRequest()
    {
        return new GetOfferPriceRequest
        {
            OriginAirportCode = "RUH",
            DestinationAirportCode = "LHR",
            FlightDate = "2026-04-04",
            ReturnDate = "2026-04-10"
        };
    }

    #endregion

    #region Test 1: Success Case with Cache Miss

    [Fact]
    public async Task GetOfferPriceAsync_WithValidRequest_CacheMiss_ReturnsSuccess()
    {
        // Arrange
        var mockSearchClient = CreateMockFlightSearchApiClient();
        var mockOfferClient = CreateMockOfferPriceApiClient();
        var mockCache = CreateMockCache();

        var searchResponse = CreateValidFlightSearchResponse(isNdc: true, validatingCarrier: "AI");
        var offerPrice = CreateValidOfferPrice();
        var request = CreateValidRequest();

        // Setup cache to return miss (TryGet returns false)
        mockCache
            .Setup(c => c.TryGet(It.IsAny<string>(), out It.Ref<FlightSearchResponse?>.IsAny))
            .Returns(false);

        // Setup flight search API
        mockSearchClient
            .Setup(c => c.SearchFlightsAsync(
                request.OriginAirportCode,
                request.DestinationAirportCode,
                request.FlightDate,
                request.ReturnDate))
            .ReturnsAsync(searchResponse);

        // Setup offer price API
        mockOfferClient
            .Setup(c => c.GetOfferPriceAsync(
                searchResponse.GetSessionId(),
                searchResponse.RecommendedFlights[0].Id))
            .ReturnsAsync(offerPrice);

        var service = new OfferPriceService(
            mockSearchClient.Object,
            mockOfferClient.Object,
            mockCache.Object);

        // Act
        var result = await service.GetOfferPriceAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.IsType<Result<OfferPriceResponseDto>.Success>(result);

        var successResult = result as Result<OfferPriceResponseDto>.Success;
        Assert.NotNull(successResult?.Data);
        Assert.Equal(3334.0m, successResult.Data.TotalCost);
        Assert.Equal(3334.0m, successResult.Data.AdultPrice);
        Assert.Equal("BA", successResult.Data.ValidatingCarrier);
        Assert.True(successResult.Data.IsVerified);

        // Verify only 3 offers returned
        Assert.Equal(3, successResult.Data.Offers.Count);
        Assert.Equal("BASIC ECONOMY", successResult.Data.Offers[0].FareFamilyName);
        Assert.Equal("STANDARD ECONOMY", successResult.Data.Offers[1].FareFamilyName);
        Assert.Equal("ECONOMY SELECT", successResult.Data.Offers[2].FareFamilyName);

        // Verify cache was called
        mockCache.Verify(c => c.TryGet(It.IsAny<string>(), out It.Ref<FlightSearchResponse?>.IsAny), Times.Once);
        mockCache.Verify(c => c.Set(It.IsAny<string>(), It.IsAny<FlightSearchResponse>(), It.IsAny<TimeSpan>()), Times.Once);
    }

    #endregion

    #region Test 2: Success Case with Cache Hit

    [Fact]
    public async Task GetOfferPriceAsync_WithCacheHit_ReturnsCachedData()
    {
        // Arrange
        var mockSearchClient = CreateMockFlightSearchApiClient();
        var mockOfferClient = CreateMockOfferPriceApiClient();
        var mockCache = CreateMockCache();

        var searchResponse = CreateValidFlightSearchResponse(isNdc: true, validatingCarrier: "AI");
        var offerPrice = CreateValidOfferPrice();
        var request = CreateValidRequest();

        // Setup cache to return hit (TryGet returns true with data)
        mockCache
            .Setup(c => c.TryGet(It.IsAny<string>(), out searchResponse))
            .Returns(true);

        // Setup offer price API
        mockOfferClient
            .Setup(c => c.GetOfferPriceAsync(
                searchResponse.GetSessionId(),
                searchResponse.RecommendedFlights[0].Id))
            .ReturnsAsync(offerPrice);

        var service = new OfferPriceService(
            mockSearchClient.Object,
            mockOfferClient.Object,
            mockCache.Object);

        // Act
        var result = await service.GetOfferPriceAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.IsType<Result<OfferPriceResponseDto>.Success>(result);

        var successResult = result as Result<OfferPriceResponseDto>.Success;
        Assert.NotNull(successResult?.Data);
        Assert.Equal(3334.0m, successResult.Data.TotalCost);

        // Verify flight search API was NOT called
        mockSearchClient.Verify(
            c => c.SearchFlightsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);

        // Verify cache.Set was NOT called (because we got a cache hit)
        mockCache.Verify(
            c => c.Set(It.IsAny<string>(), It.IsAny<FlightSearchResponse>(), It.IsAny<TimeSpan>()),
            Times.Never);
    }

    #endregion

    #region Test 3: Failure - No NDC Flight from AI

    [Fact]
    public async Task GetOfferPriceAsync_WithNoNdcFlightFromAI_ReturnsFailure()
    {
        // Arrange
        var mockSearchClient = CreateMockFlightSearchApiClient();
        var mockOfferClient = CreateMockOfferPriceApiClient();
        var mockCache = CreateMockCache();

        // Create response with flight that is NOT from "AI"
        var searchResponse = CreateValidFlightSearchResponse(isNdc: true, validatingCarrier: "BA");
        var request = CreateValidRequest();

        // Setup cache to return miss
        mockCache
            .Setup(c => c.TryGet(It.IsAny<string>(), out It.Ref<FlightSearchResponse?>.IsAny))
            .Returns(false);

        // Setup flight search API
        mockSearchClient
            .Setup(c => c.SearchFlightsAsync(
                request.OriginAirportCode,
                request.DestinationAirportCode,
                request.FlightDate,
                request.ReturnDate))
            .ReturnsAsync(searchResponse);

        var service = new OfferPriceService(
            mockSearchClient.Object,
            mockOfferClient.Object,
            mockCache.Object);

        // Act
        var result = await service.GetOfferPriceAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.IsType<Result<OfferPriceResponseDto>.Failure>(result);

        var failureResult = result as Result<OfferPriceResponseDto>.Failure;
        Assert.NotNull(failureResult?.ErrorMessage);
        Assert.Contains("No NDC-enabled flight found for carrier AI", failureResult.ErrorMessage);

        // Verify offer price API was NOT called
        mockOfferClient.Verify(
            c => c.GetOfferPriceAsync(It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    #endregion

    #region Test 4: Failure - No NDC Flight at All

    [Fact]
    public async Task GetOfferPriceAsync_WithNoNdcFlight_ReturnsFailure()
    {
        // Arrange
        var mockSearchClient = CreateMockFlightSearchApiClient();
        var mockOfferClient = CreateMockOfferPriceApiClient();
        var mockCache = CreateMockCache();

        // Create response with flight that is NOT NDC
        var searchResponse = CreateValidFlightSearchResponse(isNdc: false, validatingCarrier: "AI");
        var request = CreateValidRequest();

        // Setup cache to return miss
        mockCache
            .Setup(c => c.TryGet(It.IsAny<string>(), out It.Ref<FlightSearchResponse?>.IsAny))
            .Returns(false);

        // Setup flight search API
        mockSearchClient
            .Setup(c => c.SearchFlightsAsync(
                request.OriginAirportCode,
                request.DestinationAirportCode,
                request.FlightDate,
                request.ReturnDate))
            .ReturnsAsync(searchResponse);

        var service = new OfferPriceService(
            mockSearchClient.Object,
            mockOfferClient.Object,
            mockCache.Object);

        // Act
        var result = await service.GetOfferPriceAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.IsType<Result<OfferPriceResponseDto>.Failure>(result);

        var failureResult = result as Result<OfferPriceResponseDto>.Failure;
        Assert.Contains("No NDC-enabled flight found for carrier AI", failureResult.ErrorMessage);
    }

    #endregion

    #region Test 5: Exception Handling - Flight Search API Throws

    [Fact]
    public async Task GetOfferPriceAsync_WhenFlightSearchThrows_ReturnsFailure()
    {
        // Arrange
        var mockSearchClient = CreateMockFlightSearchApiClient();
        var mockOfferClient = CreateMockOfferPriceApiClient();
        var mockCache = CreateMockCache();

        var request = CreateValidRequest();

        // Setup cache to return miss
        mockCache
            .Setup(c => c.TryGet(It.IsAny<string>(), out It.Ref<FlightSearchResponse?>.IsAny))
            .Returns(false);

        // Setup flight search API to throw exception
        mockSearchClient
            .Setup(c => c.SearchFlightsAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ThrowsAsync(new HttpRequestException("External API is unavailable"));

        var service = new OfferPriceService(
            mockSearchClient.Object,
            mockOfferClient.Object,
            mockCache.Object);

        // Act
        var result = await service.GetOfferPriceAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.IsType<Result<OfferPriceResponseDto>.Failure>(result);

        var failureResult = result as Result<OfferPriceResponseDto>.Failure;
        Assert.Contains("Error getting offer price", failureResult?.ErrorMessage);
    }

    #endregion

    #region Test 6: Exception Handling - Offer Price API Throws

    [Fact]
    public async Task GetOfferPriceAsync_WhenOfferPriceThrows_ReturnsFailure()
    {
        // Arrange
        var mockSearchClient = CreateMockFlightSearchApiClient();
        var mockOfferClient = CreateMockOfferPriceApiClient();
        var mockCache = CreateMockCache();

        var searchResponse = CreateValidFlightSearchResponse(isNdc: true, validatingCarrier: "AI");
        var request = CreateValidRequest();

        // Setup cache to return miss
        mockCache
            .Setup(c => c.TryGet(It.IsAny<string>(), out It.Ref<FlightSearchResponse?>.IsAny))
            .Returns(false);

        // Setup flight search API
        mockSearchClient
            .Setup(c => c.SearchFlightsAsync(
                request.OriginAirportCode,
                request.DestinationAirportCode,
                request.FlightDate,
                request.ReturnDate))
            .ReturnsAsync(searchResponse);

        // Setup offer price API to throw exception
        mockOfferClient
            .Setup(c => c.GetOfferPriceAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new HttpRequestException("Offer price API is unavailable"));

        var service = new OfferPriceService(
            mockSearchClient.Object,
            mockOfferClient.Object,
            mockCache.Object);

        // Act
        var result = await service.GetOfferPriceAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.IsType<Result<OfferPriceResponseDto>.Failure>(result);

        var failureResult = result as Result<OfferPriceResponseDto>.Failure;
        Assert.Contains("Error getting offer price", failureResult?.ErrorMessage);
    }

    #endregion

    #region Test 7: GetSessionId Helper Method Works

    [Fact]
    public async Task GetOfferPriceAsync_UsesGetSessionId_FromFlightRequestSessionId()
    {
        // Arrange
        var mockSearchClient = CreateMockFlightSearchApiClient();
        var mockOfferClient = CreateMockOfferPriceApiClient();
        var mockCache = CreateMockCache();

        // Create response where FlightRequestSessionId is set
        var searchResponse = new FlightSearchResponse
        {
            FlightRequestSessionId = "request-session-123",
            FlightSearchSessionId = "search-session-456",
            RecommendedFlights = new List<FlightModel>
            {
                new FlightModel
                {
                    Id = "flight-001",
                    IsNdc = true,
                    ValidatingCarrier = "AI",
                    Price = 3334.0m,
                    DepartureTime = "10:00",
                    ArrivalTime = "14:00"
                }
            }
        };

        var offerPrice = CreateValidOfferPrice();
        var request = CreateValidRequest();

        // Setup cache to return miss
        mockCache
            .Setup(c => c.TryGet(It.IsAny<string>(), out It.Ref<FlightSearchResponse?>.IsAny))
            .Returns(false);

        // Setup flight search API
        mockSearchClient
            .Setup(c => c.SearchFlightsAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ReturnsAsync(searchResponse);

        // Setup offer price API
        mockOfferClient
            .Setup(c => c.GetOfferPriceAsync("request-session-123", "flight-001"))
            .ReturnsAsync(offerPrice);

        var service = new OfferPriceService(
            mockSearchClient.Object,
            mockOfferClient.Object,
            mockCache.Object);

        // Act
        var result = await service.GetOfferPriceAsync(request);

        // Assert
        Assert.IsType<Result<OfferPriceResponseDto>.Success>(result);

        // Verify GetOfferPriceAsync was called with FlightRequestSessionId
        mockOfferClient.Verify(
            c => c.GetOfferPriceAsync("request-session-123", "flight-001"),
            Times.Once);
    }

    #endregion

    #region Test 8: Returns Only 3 Offers Max

    [Fact]
    public async Task GetOfferPriceAsync_ReturnsMaximum3Offers()
    {
        // Arrange
        var mockSearchClient = CreateMockFlightSearchApiClient();
        var mockOfferClient = CreateMockOfferPriceApiClient();
        var mockCache = CreateMockCache();

        var searchResponse = CreateValidFlightSearchResponse(isNdc: true, validatingCarrier: "AI");

        // Create offer price with MORE than 3 offers
        var offerPrice = new OfferPrice
        {
            TotalCost = 3334.0m,
            AdultPrice = 3334.0m,
            ValidatingCarrier = "BA",
            IsVerified = true,
            CheckRules = "Fare Family: BASIC ECONOMY",
            TotalApiCostSAR = 2778.0m,
            Offers = new List<Offer>
            {
                new Offer { OfferIndex = 0, FareFamilyName = "BASIC ECONOMY", PriceDifference = 0 },
                new Offer { OfferIndex = 1, FareFamilyName = "STANDARD ECONOMY", PriceDifference = 287 },
                new Offer { OfferIndex = 2, FareFamilyName = "ECONOMY SELECT", PriceDifference = 624 },
                new Offer { OfferIndex = 3, FareFamilyName = "ECONOMY SELECT PRO", PriceDifference = 725 },
                new Offer { OfferIndex = 4, FareFamilyName = "PREMIUM ECONOMY", PriceDifference = 6620 }
            }
        };

        var request = CreateValidRequest();

        mockCache
            .Setup(c => c.TryGet(It.IsAny<string>(), out It.Ref<FlightSearchResponse?>.IsAny))
            .Returns(false);

        mockSearchClient
            .Setup(c => c.SearchFlightsAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ReturnsAsync(searchResponse);

        mockOfferClient
            .Setup(c => c.GetOfferPriceAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(offerPrice);

        var service = new OfferPriceService(
            mockSearchClient.Object,
            mockOfferClient.Object,
            mockCache.Object);

        // Act
        var result = await service.GetOfferPriceAsync(request);

        // Assert
        var successResult = result as Result<OfferPriceResponseDto>.Success;
        Assert.NotNull(successResult?.Data);

        // Should return only 3 offers, not all 5
        Assert.Equal(3, successResult.Data.Offers.Count);
        Assert.Equal(0, successResult.Data.Offers[0].OfferIndex);
        Assert.Equal(1, successResult.Data.Offers[1].OfferIndex);
        Assert.Equal(2, successResult.Data.Offers[2].OfferIndex);
    }

    #endregion
}