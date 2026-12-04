using System.Net;
using TSQR.Gateway.IntegrationTests.Support;

namespace TSQR.Gateway.IntegrationTests;

[Collection(GatewayCollection.Name)]
public sealed class RateLimitExemptionIntegrationTests
{
    private readonly GatewayFixture _fixture;

    public RateLimitExemptionIntegrationTests(GatewayFixture fixture)
    {
        _fixture = fixture;
        fixture.ResetRecordings();
    }

    private static Dictionary<string, string> Settings() => new()
    {
        ["RateLimiting__PermitLimit"] = "1",
        ["RateLimiting__WindowSeconds"] = "60",
        ["RateLimiting__ExemptNetworks__0"] = "10.9.0.0/16",
        ["ForwardedHeaders__TrustedNetworks__0"] = "10.8.0.5/32",
    };

    private static async Task<HttpStatusCode> Send(HttpClient client, string peer, string? forwardedFor = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/team");
        request.Headers.Add(TestPeerStartupFilter.PeerHeader, peer);
        if (forwardedFor is not null)
            request.Headers.Add("X-Forwarded-For", forwardedFor);
        return (await client.SendAsync(request)).StatusCode;
    }

    [Fact]
    public async Task An_exempt_internal_peer_is_not_limited()
    {
        var client = _fixture.CreateClientWith(Settings());

        for (var i = 0; i < 3; i++)
            Assert.NotEqual(HttpStatusCode.TooManyRequests, await Send(client, "10.9.1.1"));
    }

    [Fact]
    public async Task A_non_edge_peer_in_the_docker_range_is_counted_against_its_own_address()
    {
        var client = _fixture.CreateClientWith(Settings());

        Assert.NotEqual(HttpStatusCode.TooManyRequests, await Send(client, "172.18.0.9", "203.0.113.1"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await Send(client, "172.18.0.9", "203.0.113.2"));
    }
}
