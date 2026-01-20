using Flight.Infrastructure.Security;
using Xunit;

namespace Flight.Tests;

public class HmacAuthenticationServiceTests
{
    private const string TestAppId = "0e1dbb9f-39fc-419a-a3bf-3db2aa1141f5";

    // Valid Base64 encoded secret for testing
    private const string TestAppSecret = "dGVzdHNlY3JldGtleWZvcnRlc3Rpbmdob21hY3NlcnZpY2U=";

    [Fact]
    public void GenerateAuthorizationHeader_WithValidInputs_ReturnsHeaderStartingWithTrpsamx()
    {
        // Arrange
        var service = new HmacAuthenticationService(TestAppId, TestAppSecret);

        // Act
        string header = service.GenerateAuthorizationHeader(
            "POST",
            "https://trips-api-test.azurewebsites.net/api/en/FlightSearchTask/search",
            "{}");

        // Assert
        Assert.NotNull(header);
        Assert.StartsWith("trpsamx ", header);
    }

    [Fact]
    public void GenerateAuthorizationHeader_WithEmptyBody_ReturnsValidHeader()
    {
        // Arrange
        var service = new HmacAuthenticationService(TestAppId, TestAppSecret);

        // Act
        string header = service.GenerateAuthorizationHeader(
            "POST",
            "https://trips-api-test.azurewebsites.net/api/en/FlightSearchTask/search",
            "");

        // Assert
        Assert.NotNull(header);
        Assert.StartsWith("trpsamx ", header);
    }

    [Fact]
    public void GenerateAuthorizationHeader_ReturnsCorrectFormat()
    {
        // Arrange
        var service = new HmacAuthenticationService(TestAppId, TestAppSecret);

        // Act
        string header = service.GenerateAuthorizationHeader(
            "POST",
            "https://trips-api-test.azurewebsites.net/api/en/FlightSearchTask/search",
            "{}");

        // Assert
        // Format should be: "trpsamx {AppId}:{Signature}:{Nonce}:{Timestamp}"
        Assert.StartsWith("trpsamx ", header);

        var parts = header.Replace("trpsamx ", "").Split(':');
        Assert.Equal(4, parts.Length);

        // First part should be AppId
        Assert.Equal(TestAppId, parts[0]);

        // Second part should be Base64 signature (non-empty)
        Assert.NotEmpty(parts[1]);

        // Third part should be Nonce (32 hex characters = 16 bytes)
        Assert.Equal(32, parts[2].Length);

        // Fourth part should be timestamp (numeric)
        Assert.True(long.TryParse(parts[3], out _));
    }

    [Fact]
    public void GenerateAuthorizationHeader_WithJsonBody_ReturnsValidHeader()
    {
        // Arrange
        var service = new HmacAuthenticationService(TestAppId, TestAppSecret);
        var jsonBody = """
        {
            "ClassType": "M,Y",
            "FlightDate": "2026-04-04",
            "OriginAirportCode": "RUH",
            "DestinationAirportCode": "LHR"
        }
        """;

        // Act
        string header = service.GenerateAuthorizationHeader(
            "POST",
            "https://trips-api-test.azurewebsites.net/api/en/FlightSearchTask/search",
            jsonBody);

        // Assert
        Assert.NotNull(header);
        Assert.StartsWith("trpsamx ", header);
        Assert.Contains(":", header);
    }

    [Fact]
    public void GenerateAuthorizationHeader_GeneratesDifferentNonceEachTime()
    {
        // Arrange
        var service = new HmacAuthenticationService(TestAppId, TestAppSecret);

        // Act
        string header1 = service.GenerateAuthorizationHeader("POST", "https://test.com/api", "{}");
        string header2 = service.GenerateAuthorizationHeader("POST", "https://test.com/api", "{}");

        // Assert - Nonces should be different
        var nonce1 = header1.Replace("trpsamx ", "").Split(':')[2];
        var nonce2 = header2.Replace("trpsamx ", "").Split(':')[2];
        Assert.NotEqual(nonce1, nonce2);
    }
}