using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using TSQR.Gateway.Api.Security;

namespace TSQR.Gateway.Tests;

public class SecurityHeadersMiddlewareTests
{
    private const string ReportOnlyPolicy =
        "default-src 'self'; base-uri 'self'; object-src 'none'; form-action 'self'; frame-ancestors 'none'";

    [Fact]
    public async Task Sets_all_non_tls_headers_with_exact_values()
    {
        var (context, feature) = NewContext("http");
        var nextCalled = false;
        var middleware = new SecurityHeadersMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);
        await feature.StartAsync();

        Assert.True(nextCalled);
        var headers = context.Response.Headers;
        Assert.Equal(ReportOnlyPolicy, headers["Content-Security-Policy-Report-Only"].ToString());
        Assert.Equal("frame-ancestors 'none'", headers["Content-Security-Policy"].ToString());
        Assert.Equal("nosniff", headers["X-Content-Type-Options"].ToString());
        Assert.Equal("strict-origin-when-cross-origin", headers["Referrer-Policy"].ToString());
    }

    [Fact]
    public async Task A_request_over_TLS_gets_HSTS()
    {
        var (context, feature) = NewContext("https");
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);
        await feature.StartAsync();

        Assert.Equal("max-age=31536000", context.Response.Headers["Strict-Transport-Security"].ToString());
    }

    [Fact]
    public async Task A_request_without_TLS_gets_no_HSTS()
    {
        var (context, feature) = NewContext("http");
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);
        await feature.StartAsync();

        Assert.False(context.Response.Headers.ContainsKey("Strict-Transport-Security"));
    }

    [Fact]
    public async Task The_gateway_value_replaces_a_downstream_value()
    {
        var (context, feature) = NewContext("http");
        var middleware = new SecurityHeadersMiddleware(ctx =>
        {
            ctx.Response.Headers.Append("X-Content-Type-Options", "sniff");
            ctx.Response.Headers.Append("Content-Security-Policy", "default-src *");
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);
        await feature.StartAsync();

        var nosniff = context.Response.Headers["X-Content-Type-Options"];
        Assert.Single(nosniff);
        Assert.Equal("nosniff", nosniff.ToString());
        var csp = context.Response.Headers["Content-Security-Policy"];
        Assert.Single(csp);
        Assert.Equal("frame-ancestors 'none'", csp.ToString());
    }

    private static (DefaultHttpContext Context, DeferredResponseFeature Feature) NewContext(string scheme)
    {
        var context = new DefaultHttpContext();
        var feature = new DeferredResponseFeature();
        context.Features.Set<IHttpResponseFeature>(feature);
        context.Request.Scheme = scheme;
        return (context, feature);
    }

    private sealed class DeferredResponseFeature : HttpResponseFeature
    {
        private readonly List<(Func<object, Task> Callback, object State)> _callbacks = [];

        public override void OnStarting(Func<object, Task> callback, object state) =>
            _callbacks.Add((callback, state));

        public async Task StartAsync()
        {
            for (var i = _callbacks.Count - 1; i >= 0; i--)
                await _callbacks[i].Callback(_callbacks[i].State);
        }
    }
}
