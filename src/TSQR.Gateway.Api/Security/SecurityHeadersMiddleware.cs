using Microsoft.AspNetCore.Http;

namespace TSQR.Gateway.Api.Security;

public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    private const string ReportOnlyPolicy =
        "default-src 'self'; base-uri 'self'; object-src 'none'; form-action 'self'; frame-ancestors 'none'";

    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["Content-Security-Policy-Report-Only"] = ReportOnlyPolicy;
            headers["Content-Security-Policy"] = "frame-ancestors 'none'";
            headers["X-Content-Type-Options"] = "nosniff";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";

            if (context.Request.IsHttps)
                headers["Strict-Transport-Security"] = "max-age=31536000";
            else
                headers.Remove("Strict-Transport-Security");

            return Task.CompletedTask;
        });

        return next(context);
    }
}
