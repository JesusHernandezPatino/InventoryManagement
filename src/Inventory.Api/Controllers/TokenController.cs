using System.Text;
using Inventory.Api.Contracts.Auth;
using Inventory.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

[ApiController]
[Route("connect")]
[AllowAnonymous]
public sealed class TokenController : ControllerBase
{
    private readonly IClientCredentialsValidator _clientCredentialsValidator;
    private readonly IJwtTokenService _jwtTokenService;
    public TokenController(IClientCredentialsValidator clientCredentialsValidator, IJwtTokenService jwtTokenService)
    {
        _clientCredentialsValidator = clientCredentialsValidator;
        _jwtTokenService = jwtTokenService;
    }
    /// <summary>Issues a JWT access token for the OAuth2 Client Credentials grant. Accepts client_id/client_secret in the form body or via HTTP Basic auth.</summary>
    [HttpPost("token")]
    [Consumes("application/x-www-form-urlencoded")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult IssueToken([FromForm] TokenRequest request)
    {
        if (request.GrantType != "client_credentials")
            return BadRequest(new { error = "unsupported_grant_type" });
        var credentials = string.IsNullOrEmpty(request.ClientId)
            ? TryReadBasicAuthCredentials(Request) ?? (request.ClientId, request.ClientSecret)
            : (request.ClientId, request.ClientSecret);
        if (!_clientCredentialsValidator.AreValid(credentials.ClientId, credentials.ClientSecret))
            return Unauthorized(new { error = "invalid_client" });
        var accessToken = _jwtTokenService.GenerateAccessToken(credentials.ClientId);
        var response = new TokenResponse(accessToken, "Bearer", _jwtTokenService.AccessTokenLifetimeSeconds);

        return Ok(response);
    }
    private static (string ClientId, string ClientSecret)? TryReadBasicAuthCredentials(HttpRequest httpRequest)
    {
        var header = httpRequest.Headers.Authorization.ToString();
        if (!header.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
            return null;
        var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(header["Basic ".Length..]));
        var separatorIndex = decoded.IndexOf(':');
        if (separatorIndex < 0)
            return null;

        return (decoded[..separatorIndex], decoded[(separatorIndex + 1)..]);
    }
}
