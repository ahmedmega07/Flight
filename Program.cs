Flight.Presentation\Program.cs
using Flight.Application.Services;
using Flight.Infrastructure.Cache;
using Flight.Infrastructure.ExternalApis;
using Flight.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);


var flightApiConfig = builder.Configuration.GetSection("FlightApi");
var appId = builder.Configuration["FlightApi:AppId"];
var appSecret = builder.Configuration["FlightApi:AppSecret"];
var flightSearchBaseUrl = flightApiConfig["FlightSearchBaseUrl"];
var offerPriceBaseUrl = flightApiConfig["OfferPriceBaseUrl"];

if (string.IsNullOrEmpty(appId) || string.IsNullOrEmpty(appSecret))
{
    throw new InvalidOperationException("Secrets not configured. Run: dotnet user-secrets set");
}


builder.Services.AddControllers();


builder.Services.AddMemoryCache();

builder.Services.AddScoped<IHmacAuthenticationService>(_ => new HmacAuthenticationService(appId, appSecret));
builder.Services.AddSingleton<IFlightSearchCache, FlightSearchCache>();
builder.Services.AddScoped<IOfferPriceService, OfferPriceService>();


builder.Services.AddHttpClient<IFlightSearchApiClient, FlightSearchApiClient>((_, client) =>
{
    if (!string.IsNullOrEmpty(flightSearchBaseUrl))
    {
        client.BaseAddress = new Uri(flightSearchBaseUrl);
    }
}).AddTypedClient((httpClient, serviceProvider) =>
{
    var hmacService = serviceProvider.GetRequiredService<IHmacAuthenticationService>();
    return new FlightSearchApiClient(httpClient, hmacService);
});

builder.Services.AddHttpClient<IOfferPriceApiClient, OfferPriceApiClient>((_, client) =>
{
    if (!string.IsNullOrEmpty(offerPriceBaseUrl))
    {
        client.BaseAddress = new Uri(offerPriceBaseUrl);
    }
}).AddTypedClient((httpClient, serviceProvider) =>
{
    var hmacService = serviceProvider.GetRequiredService<IHmacAuthenticationService>();
    return new OfferPriceApiClient(httpClient, hmacService);
});

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();