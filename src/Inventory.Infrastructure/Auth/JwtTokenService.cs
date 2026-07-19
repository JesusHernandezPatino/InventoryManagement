using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Inventory.Infrastructure.Auth;

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly OAuthClientOptions _options;
    public JwtTokenService(IOptions<OAuthClientOptions> options)
    {
        _options = options.Value;
    }
    public int AccessTokenLifetimeSeconds => _options.AccessTokenLifetimeMinutes * 60;
    public string GenerateAccessToken(string clientId)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, clientId),
            new Claim("client_id", clientId),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(_options.Issuer, _options.Audience, claims, expires: DateTime.UtcNow.AddSeconds(AccessTokenLifetimeSeconds), signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
