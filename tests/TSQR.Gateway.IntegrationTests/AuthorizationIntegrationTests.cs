using System.Net;
using TSQR.Gateway.IntegrationTests.Support;

namespace TSQR.Gateway.IntegrationTests;

[Collection(GatewayCollection.Name)]
public sealed class AuthorizationIntegrationTests
{
    private readonly GatewayFixture _fixture;

    public AuthorizationIntegrationTests(GatewayFixture fixture)
    {
        _fixture = fixture;
        fixture.ResetRecordings();
    }

    [Fact]
    public async Task ProtectedRoute_WithoutToken_Returns401_AndNothingIsForwarded()
    {
        var response = await _fixture.Client.GetAsync("/api/profile/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(_fixture.Service("identity").Requests);
        Assert.Empty(_fixture.ExchangeCalls);
        foreach (var service in _fixture.AllServices)
            Assert.Empty(service.Requests);
    }

    [Theory]
    [InlineData("other-key")]
    [InlineData("wrong-audience")]
    [InlineData("expired")]
    public async Task ProtectedRoute_WithInvalidToken_Returns401(string kind)
    {
        var token = kind switch
        {
            "other-key" => _fixture.Tokens.CreateSignedByOtherKey(),
            "wrong-audience" => _fixture.Tokens.CreateWithAudience("tsqr-identity"),
            _ => _fixture.Tokens.CreateExpired(),
        };

        using var request = _fixture.Request(HttpMethod.Get, "/api/profile/me", token);
        var response = await _fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(_fixture.Service("identity").Requests);
        Assert.Empty(_fixture.ExchangeCalls);
    }

    [Fact]
    public async Task ProtectedRoute_WithValidToken_ForwardsServiceToken()
    {
        var userToken = _fixture.Tokens.CreateValid();

        using var request = _fixture.Request(HttpMethod.Get, "/api/profile/me", userToken);
        var response = await _fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var exchange = Assert.Single(_fixture.ExchangeCalls);
        Assert.Equal("tsqr-identity", exchange.Audience);
        Assert.Equal(GatewayFixture.InternalKey, exchange.InternalKey);
        Assert.Equal(GatewayFixture.ServiceCredential, exchange.ServiceCredential);
        Assert.Equal(userToken, exchange.Bearer);
        var forwarded = Assert.Single(_fixture.Service("identity").Requests);
        Assert.Equal("/api/profile/me", forwarded.Path);
        Assert.Equal($"Bearer {GatewayFixture.ServiceToken("tsqr-identity")}", forwarded.Authorization);
        Assert.DoesNotContain(userToken, forwarded.Authorization);
    }

    [Fact]
    public async Task SoupKitchenRoute_StripsPrefixAndUsesSoupKitchenAudience()
    {
        var userToken = _fixture.Tokens.CreateValid();

        using var request = _fixture.Request(HttpMethod.Get, "/api/soup-kitchen/events", userToken);
        var response = await _fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var exchange = Assert.Single(_fixture.ExchangeCalls);
        Assert.Equal("tsqr-soup-kitchen", exchange.Audience);
        var forwarded = Assert.Single(_fixture.Service("soup-kitchen").Requests);
        Assert.Equal("/api/events", forwarded.Path);
        Assert.Equal($"Bearer {GatewayFixture.ServiceToken("tsqr-soup-kitchen")}", forwarded.Authorization);
    }

    [Fact]
    public async Task ProtectedRoute_WhenExchangeFails_ForwardsNoAuthorizationHeader()
    {
        _fixture.FailExchange = true;
        var userToken = _fixture.Tokens.CreateValid();

        using var request = _fixture.Request(HttpMethod.Get, "/api/profile/me", userToken);
        var response = await _fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(_fixture.ExchangeCalls);
        var forwarded = Assert.Single(_fixture.Service("identity").Requests);
        Assert.Null(forwarded.Authorization);
    }

    [Fact]
    public async Task ExchangedToken_IsCached_ForSameUserTokenAndAudience()
    {
        var userToken = _fixture.Tokens.CreateValid();

        for (var call = 0; call < 2; call++)
        {
            using var request = _fixture.Request(HttpMethod.Get, "/api/profile/me", userToken);
            var response = await _fixture.Client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        Assert.Single(_fixture.ExchangeCalls);
        Assert.Equal(2, _fixture.Service("identity").Requests.Count);
    }
}
