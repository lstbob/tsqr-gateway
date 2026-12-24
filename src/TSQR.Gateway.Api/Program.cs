using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Authorization;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using TSQR.Common.WebApi;
using TSQR.Gateway.Api.Observability;
using TSQR.Gateway.Api.Security;
using Yarp.ReverseProxy.Transforms;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddJsonConsole(json =>
    {
        json.IncludeScopes = true;
        json.UseUtcTimestamp = true;
        json.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
    });
}

var otlpEndpoint = builder.Configuration["OpenTelemetry:Endpoint"]
    ?? Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");

builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("tsqr-gateway"))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSource("tsqr-gateway");

        if (!string.IsNullOrWhiteSpace(otlpEndpoint))
        {
            tracing.AddOtlpExporter(exporter =>
                exporter.Endpoint = new Uri(otlpEndpoint));
        }
    })
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation();

        if (!string.IsNullOrWhiteSpace(otlpEndpoint))
        {
            metrics.AddOtlpExporter(exporter =>
                exporter.Endpoint = new Uri(otlpEndpoint));
        }
    });

if (!string.IsNullOrWhiteSpace(otlpEndpoint))
{
    builder.Logging.AddOpenTelemetry(logging =>
    {
        logging.IncludeFormattedMessage = true;
        logging.IncludeScopes = true;
        logging.ParseStateValues = true;
        logging.AddOtlpExporter(exporter =>
            exporter.Endpoint = new Uri(otlpEndpoint));
    });
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<CorrelationIdHandler>();
builder.Services.ConfigureHttpClientDefaults(httpClient =>
    httpClient.AddHttpMessageHandler<CorrelationIdHandler>());

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IServiceTokenExchange, ServiceTokenExchange>();
builder.Services.AddHttpClient(ServiceTokenExchange.HttpClientName, client =>
{
    var url = builder.Configuration["Services:Autheo"] ?? "http://localhost:5068";
    client.BaseAddress = new Uri(url);
    client.Timeout = TimeSpan.FromSeconds(5);
});

if (string.IsNullOrWhiteSpace(builder.Configuration["Autheo:ServiceCredential"]))
{
    throw new InvalidOperationException(
        "Autheo:ServiceCredential is required for gateway token exchange.");
}

builder.Services.AddTsqrJwtAuthentication(builder.Configuration);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Authenticated", policy => policy.RequireAuthenticatedUser());
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownProxies.Clear();
    options.KnownIPNetworks.Clear();
    foreach (var network in builder.Configuration.GetSection("ForwardedHeaders:TrustedNetworks").Get<string[]>() ?? [])
    {
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
    }
});

var permitLimit = builder.Configuration.GetValue("RateLimiting:PermitLimit", 120);
var windowSeconds = builder.Configuration.GetValue("RateLimiting:WindowSeconds", 60);
var exemptNetworks = (builder.Configuration.GetSection("RateLimiting:ExemptNetworks").Get<string[]>() ?? [])
    .Select(System.Net.IPNetwork.Parse)
    .ToArray();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var address = context.Connection.RemoteIpAddress;
        if (address is { IsIPv4MappedToIPv6: true })
            address = address.MapToIPv4();

        if (address is not null && exemptNetworks.Any(network => network.Contains(address)))
            return RateLimitPartition.GetNoLimiter("exempt");

        return RateLimitPartition.GetFixedWindowLimiter(
            address?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromSeconds(windowSeconds),
                QueueLimit = 0,
            });
    });
});

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(ServiceTokenExchangeTransform.Add)
    .AddTransforms(context =>
        context.AddRequestHeaderRemove(ServiceTokenExchange.ServiceCredentialHeader));

// Named HTTP clients used by the BffController so it is not pinned to
// hard-coded localhost URLs. Addresses come from configuration ("Services"
// section) and are overridden per environment via appsettings.Docker.json.
builder.Services.AddHttpClient("autheo", c =>
{
    var url = builder.Configuration["Services:Autheo"] ?? "http://localhost:5068";
    c.BaseAddress = new Uri(url);
});
builder.Services.AddHttpClient("tool-lib", c =>
{
    var url = builder.Configuration["Services:ToolLib"] ?? "http://localhost:5079";
    c.BaseAddress = new Uri(url);
});
builder.Services.AddHttpClient("support", c =>
{
    var url = builder.Configuration["Services:Support"] ?? "http://localhost:5070";
    c.BaseAddress = new Uri(url);
});
builder.Services.AddHttpClient("soup-kitchen", c =>
{
    var url = builder.Configuration["Services:SoupKitchen"] ?? "http://localhost:5080";
    c.BaseAddress = new Uri(url);
});
builder.Services.AddHttpClient("communities", c =>
{
    var url = builder.Configuration["Services:Communities"] ?? "http://localhost:5090";
    c.BaseAddress = new Uri(url);
});
builder.Services.AddControllers();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.Map("/api/auth/change-email", () => Results.NotFound()).AllowAnonymous();
app.MapReverseProxy();
app.MapControllers();

app.Run();