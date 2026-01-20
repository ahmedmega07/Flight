using Flight.Domain.Models;
using Flight.Infrastructure.Security;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace Flight.Infrastructure.ExternalApis;

public class OfferPriceApiClient : IOfferPriceApiClient
{
    private readonly HttpClient _httpClient;
    private readonly IHmacAuthenticationService _hmacService;
    private const string OfferPriceEndpoint = "/api/en/FlightSearchTask/offer-price";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public OfferPriceApiClient(
        HttpClient httpClient,
        IHmacAuthenticationService hmacService)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _hmacService = hmacService ?? throw new ArgumentNullException(nameof(hmacService));
    }

    public async Task<OfferPrice> GetOfferPriceAsync(string flightRequestSessionId, string selectedFlightId)
    {

        var requestBody = new
        {
            FlightRequestSessionId = flightRequestSessionId,
            SelectedFlightId = selectedFlightId
        };

        string jsonBody = JsonSerializer.Serialize(requestBody);


        var baseAddress = _httpClient.BaseAddress?.ToString()?.TrimEnd('/') ?? string.Empty;
        string fullUrl = baseAddress + OfferPriceEndpoint;

        string authHeader = _hmacService.GenerateAuthorizationHeader("POST", fullUrl, jsonBody);

        using var request = new HttpRequestMessage(HttpMethod.Post, OfferPriceEndpoint);
        request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
        request.Headers.Add("TRPS-Auth", authHeader);


        using var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        
        string responseContent = await response.Content.ReadAsStringAsync();

       
        return ParseResponse(responseContent);
    }

    private OfferPrice ParseResponse(string responseContent)
    {
        try
        {
         
            var offerPrice = JsonSerializer.Deserialize<OfferPrice>(responseContent, JsonOptions);
            if (offerPrice != null)
            {
                return offerPrice;
            }
        }
        catch (JsonException)
        {
         
            try
            {
                return ParseXmlResponse(responseContent);
            }
            catch (Exception xmlEx)
            {
                throw new InvalidOperationException(
                    $"Failed to parse offer price response as both JSON and XML: {xmlEx.Message}", xmlEx);
            }
        }

        throw new InvalidOperationException("Failed to parse OfferPrice response: result was null.");
    }

    private OfferPrice ParseXmlResponse(string xmlContent)
    {
        var doc = XDocument.Parse(xmlContent);
        var ns = XNamespace.Get("http://schemas.xmlsoap.org/soap/envelope/");

      
        var body = doc.Descendants(ns + "Body").FirstOrDefault();
        if (body == null)
            throw new InvalidOperationException("Invalid SOAP response: Body not found");
        return new OfferPrice(); 
    }



}