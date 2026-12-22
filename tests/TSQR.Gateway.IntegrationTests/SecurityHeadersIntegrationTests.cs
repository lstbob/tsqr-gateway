using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using TSQR.Gateway.IntegrationTests.Support;

namespace TSQR.Gateway.IntegrationTests;

[Collection(GatewayCollection.Name)]
public sealed class SecurityHeadersIntegrationTests
{
    private const string ReportOnlyPolicy =
        "default-src 'self'; base-uri 'self'; object-src 'none'; form-action 'self'; frame-ancestors 'none'";

    private readonly GatewayFixture _fixture;

    public SecurityHeadersIntegrationTests(GatewayFixture fixture)
    {
        _fixture = fixture;
        fixture.ResetRecordings();
    }

    private static void AssertSecurityHeaders(HttpResponseMessage response)
    {
        Assert.Equal(ReportOnlyPolicy, Single(response, "Content-Security-Policy-Report-Only"));
        Assert.Equal("frame-ancestors 'none'", Single(response, "Content-Security-Policy"));
        Assert.Equal("nosniff", Single(response, "X-Content-Type-Options"));
        Assert.Equal("strict-origin-when-cross-origin", Single(response, "Referrer-Policy"));
    }

    private static string Single(HttpResponseMessage response, string name)
    {
        Assert.True(response.Headers.TryGetValues(name, out var values), $"Missing header {name}.");
        return Assert.Single(values);
    }

    [Fact]
    public async Task ProxiedResponse_HasSecurityHeaders()
    {
        var response = await _fixture.Client.GetAsync("/api/apps");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertSecurityHeaders(response);
    }

    [Fact]
    public async Task GatewayMadeUnauthorizedResponse_HasSecurityHeaders()
    {
        var response = await _fixture.Client.GetAsync("/api/bff/dashboard");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        AssertSecurityHeaders(response);
    }

    [Fact]
    public async Task DownstreamSecurityHeaders_AreReplacedByTheGatewayValues()
    {
        var response = await _fixture.Client.GetAsync("/api/apps");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var settings = new Dictionary<string, string>();
        var service = await FakeService.StartAsync("header-setter", (context, _) =>
        {
            context.Response.Headers["Content-Security-Policy"] = "default-src *";
            context.Response.Headers["X-Content-Type-Options"] = "sniff";
            context.Response.Headers["Referrer-Policy"] = "unsafe-url";
            context.Response.Headers["Strict-Transport-Security"] = "max-age=1";
            return Task.FromResult(false);
        });
        await using var _ = service;
        settings["ReverseProxy__Clusters__identity__Destinations__dest__Address"] = service.Address;
        var client = _fixture.CreateClientWith(settings);

        var proxied = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, proxied.StatusCode);
        AssertSecurityHeaders(proxied);
        Assert.False(proxied.Headers.Contains("Strict-Transport-Security"));
    }

    [Fact]
    public async Task HttpsRequest_GetsHsts_AndHttpRequest_DoesNot()
    {
        var https = _fixture.CreateClientWith(new Dictionary<string, string>());
        using var secure = new HttpRequestMessage(HttpMethod.Get, "/api/apps");
        secure.Headers.Add(TestPeerStartupFilter.PeerHeader, "127.0.0.1");
        secure.Headers.Add("X-Forwarded-Proto", "https");

        var secureResponse = await https.SendAsync(secure);
        var plainResponse = await _fixture.Client.GetAsync("/api/apps");

        Assert.Equal("max-age=31536000", Single(secureResponse, "Strict-Transport-Security"));
        Assert.False(plainResponse.Headers.Contains("Strict-Transport-Security"));
    }
}
