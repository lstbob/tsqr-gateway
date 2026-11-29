using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace TSQR.Gateway.IntegrationTests.Support;

public sealed class TestTokens : IDisposable
{
    public const string KeyId = "test-key-1";
    public const string Issuer = "tsqr-autheo";
    public const string GatewayAudience = "tsqr-gateway";

    private readonly RSA _rsa = RSA.Create(2048);

    public string PublicKeyPem => _rsa.ExportSubjectPublicKeyInfoPem();

    public string CreateValid() => Mint(_rsa, GatewayAudience, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(5));

    public string CreateWithAudience(string audience) =>
        Mint(_rsa, audience, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(5));

    public string CreateExpired() =>
        Mint(_rsa, GatewayAudience, DateTime.UtcNow.AddMinutes(-10), DateTime.UtcNow.AddMinutes(-5));

    public string CreateSignedByOtherKey()
    {
        using var other = RSA.Create(2048);
        return Mint(other, GatewayAudience, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(5));
    }

    public void Dispose() => _rsa.Dispose();

    private static string Mint(RSA rsa, string audience, DateTime notBefore, DateTime expires)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            NotBefore = notBefore,
            Expires = expires,
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", Guid.NewGuid().ToString()),
                new Claim("jti", Guid.NewGuid().ToString("N")),
                new Claim("role", "Admin"),
                new Claim("permission", "tools.read"),
                new Claim("community_id", "1"),
            ]),
            SigningCredentials = new SigningCredentials(
                new RsaSecurityKey(rsa) { KeyId = KeyId },
                SecurityAlgorithms.RsaSha256),
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
