using Microsoft.AspNetCore.Builder;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Testing;
using TSQR.Gateway.Api.Controllers;

namespace TSQR.Gateway.IntegrationTests.Support;

public sealed class TestPeerStartupFilter : IStartupFilter
{
    public const string PeerHeader = "X-Test-Peer";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
        app =>
        {
            app.Use(async (context, continuation) =>
            {
                if (context.Request.Headers.TryGetValue(PeerHeader, out var peer)
                    && IPAddress.TryParse(peer.ToString(), out var address))
                {
                    context.Connection.RemoteIpAddress = address;
                }

                await continuation();
            });
            next(app);
        };
}

public sealed record ExchangeCall(string? Audience, string? Bearer, string? InternalKey, string? ServiceCredential);

public sealed class GatewayFixture : IAsyncLifetime
{
    public const string InternalKey = "integration-test-internal-key";
    public const string ServiceCredential = "integration-test-gateway-credential";

    public static readonly string[] ClusterIds =
        ["autheo", "tool-lib", "support", "identity", "ui", "soup-kitchen", "communities", "learning"];

    private readonly Dictionary<string, string?> _previousEnvironment = new(StringComparer.Ordinal);
    private readonly Dictionary<string, FakeService> _services = new(StringComparer.Ordinal);
    private readonly object _gate = new();
    private readonly List<ExchangeCall> _exchangeCalls = [];
    private readonly List<HttpClient> _extraClients = [];
    private readonly List<WebApplicationFactory<BffController>> _extraFactories = [];
    private bool _failExchange;
    private WebApplicationFactory<BffController>? _factory;

    public TestTokens Tokens { get; } = new();

    public HttpClient Client { get; private set; } = null!;

    public IReadOnlyList<ExchangeCall> ExchangeCalls
    {
        get
        {
            lock (_gate)
                return _exchangeCalls.ToList();
        }
    }

    public FakeService Service(string clusterId) => _services[clusterId];

    public IEnumerable<FakeService> AllServices => _services.Values;

    public static string ServiceToken(string audience) => $"service-token-for-{audience}";

    public bool FailExchange
    {
        get { lock (_gate) return _failExchange; }
        set { lock (_gate) _failExchange = value; }
    }

    public async Task InitializeAsync()
    {
        foreach (var clusterId in ClusterIds)
        {
            _services[clusterId] = await FakeService.StartAsync(
                clusterId,
                clusterId == "autheo" ? HandleAutheo : null);
        }

        SetEnvironment("InternalApi__Key", InternalKey);
        SetEnvironment("Autheo__ServiceCredential", ServiceCredential);
        SetEnvironment("RateLimiting__PermitLimit", "100000");
        SetEnvironment("Jwt__PublicKey", Tokens.PublicKeyPem);
        SetEnvironment("Jwt__KeyId", TestTokens.KeyId);
        SetEnvironment("Jwt__Issuer", TestTokens.Issuer);
        SetEnvironment("Jwt__Audience", TestTokens.GatewayAudience);
        SetEnvironment("Services__Autheo", _services["autheo"].Address);
        SetEnvironment("Services__ToolLib", _services["tool-lib"].Address);
        SetEnvironment("Services__SoupKitchen", _services["soup-kitchen"].Address);
        SetEnvironment("Services__Communities", _services["communities"].Address);
        foreach (var clusterId in ClusterIds)
        {
            SetEnvironment(
                $"ReverseProxy__Clusters__{clusterId}__Destinations__dest__Address",
                _services[clusterId].Address);
        }

        _factory = new WebApplicationFactory<BffController>();
        Client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    public HttpClient CreateClientWith(IReadOnlyDictionary<string, string> settings)
    {
        var previous = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var (name, value) in settings)
        {
            previous[name] = Environment.GetEnvironmentVariable(name);
            Environment.SetEnvironmentVariable(name, value);
        }

        try
        {
            var factory = new WebApplicationFactory<BffController>().WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services =>
                    services.AddSingleton<IStartupFilter>(new TestPeerStartupFilter())));
            _extraFactories.Add(factory);
            var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            _extraClients.Add(client);
            return client;
        }
        finally
        {
            foreach (var (name, value) in previous)
                Environment.SetEnvironmentVariable(name, value);
        }
    }

    public async Task DisposeAsync()
    {
        foreach (var extraClient in _extraClients)
            extraClient.Dispose();
        foreach (var extraFactory in _extraFactories)
            await extraFactory.DisposeAsync();

        Client?.Dispose();
        if (_factory is not null)
            await _factory.DisposeAsync();

        foreach (var service in _services.Values)
            await service.DisposeAsync();

        foreach (var (name, value) in _previousEnvironment)
            Environment.SetEnvironmentVariable(name, value);

        Tokens.Dispose();
    }

    public void ResetRecordings()
    {
        foreach (var service in _services.Values)
            service.Reset();

        lock (_gate)
        {
            _exchangeCalls.Clear();
            _failExchange = false;
        }
    }

    public HttpRequestMessage Request(HttpMethod method, string path, string? userToken = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (userToken is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userToken);

        return request;
    }

    private void SetEnvironment(string name, string value)
    {
        _previousEnvironment[name] = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, value);
    }

    private async Task<bool> HandleAutheo(HttpContext context, RecordedRequest request)
    {
        if (request.Method != "POST" || request.Path != "/internal/auth/exchange")
            return false;

        var audience = ReadAudience(request.Body);
        var bearer = request.Authorization is { } header && header.StartsWith("Bearer ", StringComparison.Ordinal)
            ? header["Bearer ".Length..]
            : null;

        bool fail;
        lock (_gate)
        {
            _exchangeCalls.Add(new ExchangeCall(audience, bearer, request.InternalApiKey, request.ServiceCredential));
            fail = _failExchange;
        }

        if (request.InternalApiKey != InternalKey)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return true;
        }

        if (fail || audience is null)
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            return true;
        }

        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(
            new { accessToken = ServiceToken(audience), expiresAt = DateTime.UtcNow.AddMinutes(5) },
            JsonSerializerOptions.Web));
        return true;
    }

    private static string? ReadAudience(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.TryGetProperty("audience", out var audience)
                ? audience.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

[CollectionDefinition(Name)]
public sealed class GatewayCollection : ICollectionFixture<GatewayFixture>
{
    public const string Name = "Gateway";
}
