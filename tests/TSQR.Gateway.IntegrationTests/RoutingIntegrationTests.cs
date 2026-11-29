using System.Net;
using System.Text.Json;
using TSQR.Gateway.IntegrationTests.Support;

namespace TSQR.Gateway.IntegrationTests;

[Collection(GatewayCollection.Name)]
public sealed class RoutingIntegrationTests
{
    private readonly GatewayFixture _fixture;

    public RoutingIntegrationTests(GatewayFixture fixture)
    {
        _fixture = fixture;
        fixture.ResetRecordings();
    }

    [Fact]
    public async Task AnonymousRoute_ReachesItsService_WithoutAuthorizationHeader()
    {
        var response = await _fixture.Client.GetAsync("/api/apps");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("support", body.RootElement.GetProperty("service").GetString());
        var forwarded = Assert.Single(_fixture.Service("support").Requests);
        Assert.Equal("GET", forwarded.Method);
        Assert.Equal("/api/apps", forwarded.Path);
        Assert.Null(forwarded.Authorization);
        Assert.Empty(_fixture.ExchangeCalls);
    }

    [Fact]
    public async Task JwksRoute_IsPublic_AndReachesAutheo()
    {
        var response = await _fixture.Client.GetAsync("/.well-known/jwks.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var forwarded = Assert.Single(_fixture.Service("autheo").Requests);
        Assert.Equal("/.well-known/jwks.json", forwarded.Path);
        Assert.Null(forwarded.Authorization);
    }

    [Fact]
    public async Task UnknownApiPath_WithoutToken_Returns401_AndReachesNoService()
    {
        var response = await _fixture.Client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        foreach (var service in _fixture.AllServices)
            Assert.Empty(service.Requests);
        Assert.Empty(_fixture.ExchangeCalls);
    }

    [Fact]
    public async Task NonApiPath_ReachesUiCluster()
    {
        var response = await _fixture.Client.GetAsync("/some-page");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var forwarded = Assert.Single(_fixture.Service("ui").Requests);
        Assert.Equal("/some-page", forwarded.Path);
        Assert.Null(forwarded.Authorization);
    }
}
