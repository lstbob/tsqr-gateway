using System.Net;
using System.Text.Json;
using TSQR.Gateway.IntegrationTests.Support;

namespace TSQR.Gateway.IntegrationTests;

[Collection(GatewayCollection.Name)]
public sealed class BffDashboardIntegrationTests
{
    private const string DashboardPath = "/api/bff/dashboard";
    private static readonly Guid UserId = Guid.Parse("11111111-2222-3333-4444-555555555555");

    private readonly GatewayFixture _fixture;

    public BffDashboardIntegrationTests(GatewayFixture fixture)
    {
        _fixture = fixture;
        fixture.ResetRecordings();
        SeedDownstreamResponses();
    }

    [Fact]
    public async Task Dashboard_WithoutToken_Returns401()
    {
        var response = await _fixture.Client.GetAsync(DashboardPath);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        foreach (var service in _fixture.AllServices)
            Assert.Empty(service.Requests);
    }

    [Fact]
    public async Task Dashboard_CombinesAllDownstreamResponses()
    {
        var response = await GetDashboard();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal("admin@example.test", root.GetProperty("user").GetProperty("email").GetString());
        Assert.Equal(11, root.GetProperty("stats").GetProperty("totalTools").GetInt32());
        Assert.Equal(22, root.GetProperty("soupKitchenStats").GetProperty("totalEvents").GetInt32());
        Assert.Equal(33, root.GetProperty("communitiesStats").GetProperty("totalCommunities").GetInt32());

        Assert.Equal(4, _fixture.ExchangeCalls.Count);
        Assert.Equivalent(
            new[] { "tsqr-autheo", "tsqr-tool-lib", "tsqr-soup-kitchen", "tsqr-communities" },
            _fixture.ExchangeCalls.Select(call => call.Audience).ToArray());
        AssertCalled("autheo", "/api/auth/me", "tsqr-autheo");
        AssertCalled("tool-lib", "/api/dashboard/stats", "tsqr-tool-lib");
        AssertCalled("soup-kitchen", "/api/dashboard/stats", "tsqr-soup-kitchen");
        AssertCalled("communities", "/api/communities/dashboard/stats", "tsqr-communities");
    }

    [Fact]
    public async Task Dashboard_WhenOneStatsServiceFails_ReturnsZeroForThatPart_AndKeepsTheRest()
    {
        _fixture.Service("soup-kitchen").Respond("GET", "/api/dashboard/stats", 500);

        var response = await GetDashboard();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        var soupKitchen = root.GetProperty("soupKitchenStats");
        foreach (var property in soupKitchen.EnumerateObject())
            Assert.Equal(0, property.Value.GetInt32());
        Assert.Equal(5, soupKitchen.EnumerateObject().Count());
        Assert.Equal("admin@example.test", root.GetProperty("user").GetProperty("email").GetString());
        Assert.Equal(11, root.GetProperty("stats").GetProperty("totalTools").GetInt32());
        Assert.Equal(33, root.GetProperty("communitiesStats").GetProperty("totalCommunities").GetInt32());
    }

    [Fact]
    public async Task Dashboard_WhenAutheoMeFails_Returns401()
    {
        _fixture.Service("autheo").Respond("GET", "/api/auth/me", 500);

        var response = await GetDashboard();

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpResponseMessage> GetDashboard()
    {
        using var request = _fixture.Request(HttpMethod.Get, DashboardPath, _fixture.Tokens.CreateValid());
        return await _fixture.Client.SendAsync(request);
    }

    private void AssertCalled(string clusterId, string path, string audience)
    {
        var call = Assert.Single(_fixture.Service(clusterId).Requests, r => r.Path == path);
        Assert.Equal($"Bearer {GatewayFixture.ServiceToken(audience)}", call.Authorization);
    }

    private void SeedDownstreamResponses()
    {
        _fixture.Service("autheo").Respond("GET", "/api/auth/me", 200, new
        {
            id = UserId,
            email = "admin@example.test",
            fullName = "Admin User",
            role = "Admin",
        });
        _fixture.Service("tool-lib").Respond("GET", "/api/dashboard/stats", 200, new
        {
            totalTools = 11,
            totalMembers = 12,
            activeLoans = 13,
            underMaintenance = 14,
            pendingReservations = 15,
        });
        _fixture.Service("soup-kitchen").Respond("GET", "/api/dashboard/stats", 200, new
        {
            totalEvents = 22,
            upcomingEvents = 23,
            totalVolunteers = 24,
            totalDonations = 25,
            totalGuests = 26,
        });
        _fixture.Service("communities").Respond("GET", "/api/communities/dashboard/stats", 200, new
        {
            totalCommunities = 33,
            active = 34,
            pending = 35,
            suspended = 36,
            archived = 37,
        });
    }
}
