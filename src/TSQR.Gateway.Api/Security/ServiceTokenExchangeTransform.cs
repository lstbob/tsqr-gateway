using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Transforms;
using Yarp.ReverseProxy.Transforms.Builder;

namespace TSQR.Gateway.Api.Security;

public static class ServiceTokenExchangeTransform
{
    public const string AuthenticatedPolicy = "Authenticated";

    public const string ExchangeMetadataKey = "TokenExchange";
    public const string OptionalExchange = "Optional";

    /// <summary>
    /// Replaces the user token with a short-lived service-scoped token before
    /// YARP forwards the request. A public route takes part only when its
    /// metadata sets <c>TokenExchange</c> to <c>Optional</c>.
    /// </summary>
    public static void Add(TransformBuilderContext context)
    {
        if (!ExchangesToken(context.Route))
        {
            return;
        }

        var clusterId = context.Route.ClusterId;
        if (string.IsNullOrWhiteSpace(clusterId)
            || string.Equals(clusterId, "ui", StringComparison.Ordinal))
        {
            return;
        }

        var audience = ServiceAudiences.ForCluster(clusterId);
        context.AddRequestTransform(async transformContext =>
        {
            var authorization = transformContext.HttpContext.Request.Headers.Authorization.ToString();
            if (!authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return;

            var userToken = authorization["Bearer ".Length..].Trim();
            var exchange = transformContext.HttpContext.RequestServices
                .GetRequiredService<IServiceTokenExchange>();
            var serviceToken = await exchange.ExchangeAsync(
                userToken,
                audience,
                transformContext.CancellationToken);

            if (string.IsNullOrWhiteSpace(serviceToken))
            {
                // Fail closed. Never forward a gateway-audience user token to
                // a downstream service that expects its own audience.
                transformContext.ProxyRequest.Headers.Remove("Authorization");
                return;
            }

            transformContext.ProxyRequest.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", serviceToken);
        });
    }

    private static bool ExchangesToken(RouteConfig route) =>
        string.Equals(route.AuthorizationPolicy, AuthenticatedPolicy, StringComparison.Ordinal)
        || (route.Metadata is { } metadata
            && metadata.TryGetValue(ExchangeMetadataKey, out var mode)
            && string.Equals(mode, OptionalExchange, StringComparison.Ordinal));
}
