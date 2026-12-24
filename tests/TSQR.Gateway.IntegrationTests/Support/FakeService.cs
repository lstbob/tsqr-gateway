using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace TSQR.Gateway.IntegrationTests.Support;

public sealed record RecordedRequest(
    string Method,
    string Path,
    string PathAndQuery,
    string? Authorization,
    string? InternalApiKey,
    string? ServiceCredential,
    string? CorrelationId,
    string Body);

public delegate Task<bool> FakeInterceptor(HttpContext context, RecordedRequest request);

public sealed class FakeService : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly object _gate = new();
    private readonly List<RecordedRequest> _requests = [];
    private readonly Dictionary<string, (int Status, string Json)> _overrides = new(StringComparer.Ordinal);

    private FakeService(string name, WebApplication app, string address)
    {
        Name = name;
        _app = app;
        Address = address;
    }

    public string Name { get; }

    public string Address { get; }

    public IReadOnlyList<RecordedRequest> Requests
    {
        get
        {
            lock (_gate)
                return _requests.ToList();
        }
    }

    public static async Task<FakeService> StartAsync(string name, FakeInterceptor? interceptor = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var app = builder.Build();

        FakeService? service = null;
        app.Run(async context =>
        {
            var recorded = await Record(context);
            service!.Add(recorded);

            if (interceptor is not null && await interceptor(context, recorded))
                return;

            var (status, json) = service.Resolve(recorded);
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(json);
        });

        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.First()
            .TrimEnd('/');
        service = new FakeService(name, app, address);
        return service;
    }

    public void Respond(string method, string path, int status, object? body = null)
    {
        var json = body is null ? "{}" : JsonSerializer.Serialize(body, JsonSerializerOptions.Web);
        lock (_gate)
            _overrides[$"{method} {path}"] = (status, json);
    }

    public void Reset()
    {
        lock (_gate)
        {
            _requests.Clear();
            _overrides.Clear();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
    }

    private static async Task<RecordedRequest> Record(HttpContext context)
    {
        var request = context.Request;
        using var reader = new StreamReader(request.Body);
        var body = await reader.ReadToEndAsync();
        return new RecordedRequest(
            request.Method,
            request.Path.Value ?? string.Empty,
            request.Path.Value + request.QueryString.Value,
            request.Headers.TryGetValue("Authorization", out var authorization) ? authorization.ToString() : null,
            request.Headers.TryGetValue("X-Internal-Api-Key", out var key) ? key.ToString() : null,
            request.Headers.TryGetValue("X-Service-Credential", out var credential) ? credential.ToString() : null,
            request.Headers.TryGetValue("X-Correlation-Id", out var correlation) ? correlation.ToString() : null,
            body);
    }

    private void Add(RecordedRequest request)
    {
        lock (_gate)
            _requests.Add(request);
    }

    private (int Status, string Json) Resolve(RecordedRequest request)
    {
        lock (_gate)
        {
            if (_overrides.TryGetValue($"{request.Method} {request.Path}", out var found))
                return found;
        }

        return (200, JsonSerializer.Serialize(
            new { service = Name, path = request.Path },
            JsonSerializerOptions.Web));
    }
}
