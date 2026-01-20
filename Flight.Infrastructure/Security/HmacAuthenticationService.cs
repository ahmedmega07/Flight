using System.Security.Cryptography;
using System.Text;

namespace Flight.Infrastructure.Security;

public class HmacAuthenticationService : IHmacAuthenticationService
{
    private readonly string APP_ID;
    private readonly byte[] _apiSecretBytes;

    public HmacAuthenticationService(string appId, string apiSecret)
    {
        APP_ID = appId;
        _apiSecretBytes = Convert.FromBase64String(apiSecret);
    }

    public string GenerateAuthorizationHeader(string method, string requestUri, string body = "")
    {
        var httpMethod = method.ToUpper();
        
        var encodedUri = Uri.EscapeDataString(requestUri).ToLower();

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var nonce = GenerateRandomNonce();

        string bodyHash = "";
        if (!string.IsNullOrEmpty(body))
        {
            using (var sha512 = SHA512.Create())
            {
                var bodyBytes = Encoding.UTF8.GetBytes(body);
                var hashBytes = sha512.ComputeHash(bodyBytes);
                bodyHash = Convert.ToBase64String(hashBytes);
            }
        }

        var signatureString = $"{APP_ID}{httpMethod}{encodedUri}{timestamp}{nonce}{bodyHash}";

        string signature;
        using (var hmac = new HMACSHA256(_apiSecretBytes))
        {
            var signatureBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(signatureString));
            signature = Convert.ToBase64String(signatureBytes);
        }

        return $"trpsamx {APP_ID}:{signature}:{nonce}:{timestamp}";
    }

    private string GenerateRandomNonce()
    {
        using (var rng = RandomNumberGenerator.Create())
        {
            var nonceBytes = new byte[16];
            rng.GetBytes(nonceBytes);
            return BitConverter.ToString(nonceBytes).Replace("-", "").ToLower();
        }
    }
}