namespace Flight.Infrastructure.Security;

public interface IHmacAuthenticationService
{
    string GenerateAuthorizationHeader(string method, string requestUri, string body = "");

}