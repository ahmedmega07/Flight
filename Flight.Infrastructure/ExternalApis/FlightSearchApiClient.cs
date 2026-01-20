using Flight.Domain.Models;
using Flight.Infrastructure.Security;
using System.Text;
using System.Text.Json;

namespace Flight.Infrastructure.ExternalApis;

public class FlightSearchApiClient : IFlightSearchApiClient
{
    private readonly HttpClient _httpClient;
    private readonly IHmacAuthenticationService _hmacService;
    private const string SearchEndpoint = "/api/en/FlightSearchTask/search";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public FlightSearchApiClient(
        HttpClient httpClient,
        IHmacAuthenticationService hmacService)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _hmacService = hmacService ?? throw new ArgumentNullException(nameof(hmacService));
    }

    public async Task<FlightSearchResponse> SearchFlightsAsync(
        string origin,
        string destination,
        string flightDate,
        string returnDate)
    {
       
        var requestBody = new
        {
            ClassType = "M,Y",
            FlightDate = flightDate,
            ReturnDate = returnDate,
            OriginAirportCode = origin,
            DestinationAirportCode = destination,
            AdultsCount = 1,
            ChildrenCount = 0,
            InfantsCount = 0,
            IsRoundTrip = true,
            IsMultiCity = false,
            IsOriginCity = false,
            IsDestinationCity = false,
            IncludedBaggage = true
        };

        string jsonBody = JsonSerializer.Serialize(requestBody);

        var baseAddress = _httpClient.BaseAddress?.ToString()?.TrimEnd('/') ?? string.Empty;
        string fullUrl = baseAddress + SearchEndpoint;

        string authHeader = _hmacService.GenerateAuthorizationHeader("POST", fullUrl, jsonBody);

        using var request = new HttpRequestMessage(HttpMethod.Post, SearchEndpoint);
        request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
        request.Headers.Add("TRPS-Auth", authHeader);

        // Send request
        using var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

    
        string responseJson = await response.Content.ReadAsStringAsync();

        var searchResponse = JsonSerializer.Deserialize<FlightSearchResponse>(responseJson, JsonOptions);

        return searchResponse ?? new FlightSearchResponse();
    }
}