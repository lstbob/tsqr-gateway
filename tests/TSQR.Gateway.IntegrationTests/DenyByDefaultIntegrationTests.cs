using System.Net;
using TSQR.Gateway.IntegrationTests.Support;

namespace TSQR.Gateway.IntegrationTests;

[Collection(GatewayCollection.Name)]
public sealed class DenyByDefaultIntegrationTests
{
    private const string TrustedPeer = "10.1.2.3";
    private const string UntrustedPeer = "198.51.100.7";
    private const string NoPolicyPath = "/api/no-policy-probe";

    private readonly GatewayFixture _fixture;

    public DenyByDefaultIntegrationTests(GatewayFixture fixture)
    {
        _fixture = fixture;
        fixture.ResetRecordings();
    }

    private static Dictionary<string, string> Limit(int permits) => new()
    {
        ["RateLimiting__PermitLimit"] = permits.ToString(),
        ["RateLimiting__WindowSeconds"] = "60",
        ["ForwardedHeaders__TrustedNetworks__0"] = "10.0.0.0/8",
    };

    private Dictionary<string, string> NoPolicyRoute() => new()
    {
        ["ReverseProxy__Routes__no-policy-probe__ClusterId"] = "identity",
        ["ReverseProxy__Routes__no-policy-probe__Match__Path"] = NoPolicyPath,
        ["ReverseProxy__Routes__no-policy-probe__Match__Methods__0"] = "GET",
    };

    private static HttpRequestMessage Get(string path, string? peer = null, string? forwardedFor = null, string? token = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (peer is not null)
            request.Headers.Add(TestPeerStartupFilter.PeerHeader, peer);
        if (forwardedFor is not null)
            request.Headers.Add("X-Forwarded-For", forwardedFor);
        if (token is not null)
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    [Fact]
    public async Task A_route_with_no_policy_refuses_a_visitor()
    {
        var client = _fixture.CreateClientWith(NoPolicyRoute());

        using var request = Get(NoPolicyPath);
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        foreach (var service in _fixture.AllServices)
            Assert.Empty(service.Requests);
        Assert.Empty(_fixture.ExchangeCalls);
    }

    [Fact]
    public async Task A_route_with_no_policy_accepts_a_signed_in_user()
    {
        var client = _fixture.CreateClientWith(NoPolicyRoute());

        using var request = Get(NoPolicyPath, token: _fixture.Tokens.CreateValid());
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(_fixture.Service("identity").Requests);
    }

    [Fact]
    public async Task A_client_above_the_permit_limit_is_refused()
    {
        var client = _fixture.CreateClientWith(Limit(2));

        for (var i = 0; i < 2; i++)
        {
            using var allowed = Get("/api/team", peer: "203.0.113.10");
            Assert.NotEqual(HttpStatusCode.TooManyRequests, (await client.SendAsync(allowed)).StatusCode);
        }

        using var third = Get("/api/team", peer: "203.0.113.10");
        var response = await client.SendAsync(third);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(2, _fixture.Service("support").Requests.Count);
    }

    [Fact]
    public async Task A_trusted_edge_proxy_shows_the_client_address()
    {
        var client = _fixture.CreateClientWith(Limit(1));

        using var first = Get("/api/team", peer: TrustedPeer, forwardedFor: "203.0.113.10");
        using var second = Get("/api/team", peer: TrustedPeer, forwardedFor: "203.0.113.11");
        var firstResponse = await client.SendAsync(first);
        var secondResponse = await client.SendAsync(second);

        Assert.NotEqual(HttpStatusCode.TooManyRequests, firstResponse.StatusCode);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, secondResponse.StatusCode);
    }

    [Fact]
    public async Task An_untrusted_peer_cannot_choose_its_address()
    {
        var client = _fixture.CreateClientWith(Limit(1));

        using var first = Get("/api/team", peer: UntrustedPeer, forwardedFor: "203.0.113.10");
        using var second = Get("/api/team", peer: UntrustedPeer, forwardedFor: "203.0.113.11");
        var firstResponse = await client.SendAsync(first);
        var secondResponse = await client.SendAsync(second);

        Assert.NotEqual(HttpStatusCode.TooManyRequests, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, secondResponse.StatusCode);
    }
}
