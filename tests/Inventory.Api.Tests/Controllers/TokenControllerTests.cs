using System.Text;
using FluentAssertions;
using Inventory.Api.Contracts.Auth;
using Inventory.Api.Controllers;
using Inventory.Infrastructure.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Inventory.Api.Tests.Controllers;

public sealed class TokenControllerTests
{
    private readonly IClientCredentialsValidator _validator = Substitute.For<IClientCredentialsValidator>();
    private readonly IJwtTokenService _jwtTokenService = Substitute.For<IJwtTokenService>();
    private readonly TokenController _sut;
    public TokenControllerTests()
    {
        _sut = new TokenController(_validator, _jwtTokenService)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
    }
    [Fact]
    public void IssueToken_UnsupportedGrantType_ReturnsBadRequest()
    {
        var request = new TokenRequest { GrantType = "password", ClientId = "c", ClientSecret = "s" };
        var result = _sut.IssueToken(request);
        result.Should().BeOfType<BadRequestObjectResult>();
    }
    [Fact]
    public void IssueToken_InvalidCredentialsInBody_ReturnsUnauthorized()
    {
        _validator.AreValid("client", "wrong-secret").Returns(false);
        var request = new TokenRequest { GrantType = "client_credentials", ClientId = "client", ClientSecret = "wrong-secret" };
        var result = _sut.IssueToken(request);
        result.Should().BeOfType<UnauthorizedObjectResult>();
    }
    [Fact]
    public void IssueToken_ValidCredentialsInBody_ReturnsOkWithToken()
    {
        _validator.AreValid("client", "secret").Returns(true);
        _jwtTokenService.GenerateAccessToken("client").Returns("signed-jwt");
        _jwtTokenService.AccessTokenLifetimeSeconds.Returns(3600);
        var request = new TokenRequest { GrantType = "client_credentials", ClientId = "client", ClientSecret = "secret" };
        var result = _sut.IssueToken(request);
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<TokenResponse>().Subject;
        response.AccessToken.Should().Be("signed-jwt");
        response.ExpiresIn.Should().Be(3600);
    }
    [Fact]
    public void IssueToken_ValidCredentialsInBasicAuthHeader_ReturnsOkWithToken()
    {
        _validator.AreValid("client", "secret").Returns(true);
        _jwtTokenService.GenerateAccessToken("client").Returns("signed-jwt");
        _jwtTokenService.AccessTokenLifetimeSeconds.Returns(3600);
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes("client:secret"));
        _sut.ControllerContext.HttpContext.Request.Headers.Authorization = $"Basic {encoded}";
        var request = new TokenRequest { GrantType = "client_credentials", ClientId = string.Empty, ClientSecret = string.Empty };
        var result = _sut.IssueToken(request);
        result.Should().BeOfType<OkObjectResult>();
        _validator.Received(1).AreValid("client", "secret");
    }
    [Fact]
    public void IssueToken_InvalidBasicAuthHeader_FallsBackToBodyAndReturnsUnauthorized()
    {
        _validator.AreValid(string.Empty, string.Empty).Returns(false);
        _sut.ControllerContext.HttpContext.Request.Headers.Authorization = "Bearer not-basic";
        var request = new TokenRequest { GrantType = "client_credentials", ClientId = string.Empty, ClientSecret = string.Empty };
        var result = _sut.IssueToken(request);
        result.Should().BeOfType<UnauthorizedObjectResult>();
    }
}
