using Microsoft.Extensions.DependencyInjection;
using TSQR.Gateway.Api.Security;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Transforms.Builder;

namespace TSQR.Gateway.Tests;

public class ServiceTokenExchangeTransformTests
{
    [Fact]
    public void Add_AuthenticatedRoute_AddsTheTransform()
    {
        var context = Context(new RouteConfig
        {
            RouteId = "r",
            ClusterId = "support",
            AuthorizationPolicy = ServiceTokenExchangeTransform.AuthenticatedPolicy,
        });

        ServiceTokenExchangeTransform.Add(context);

        Assert.Single(context.RequestTransforms);
    }

    [Fact]
    public void Add_PublicRouteWithOptionalExchange_AddsTheTransform()
    {
        var context = Context(new RouteConfig
        {
            RouteId = "r",
            ClusterId = "support",
            Metadata = new Dictionary<string, string>
            {
                [ServiceTokenExchangeTransform.ExchangeMetadataKey] = ServiceTokenExchangeTransform.OptionalExchange,
            },
        });

        ServiceTokenExchangeTransform.Add(context);

        Assert.Single(context.RequestTransforms);
    }

    [Fact]
    public void Add_PublicRoute_AddsNoTransform()
    {
        var context = Context(new RouteConfig { RouteId = "r", ClusterId = "support" });

        ServiceTokenExchangeTransform.Add(context);

        Assert.Empty(context.RequestTransforms);
    }

    [Fact]
    public void Add_UiCluster_AddsNoTransform()
    {
        var context = Context(new RouteConfig
        {
            RouteId = "r",
            ClusterId = "ui",
            AuthorizationPolicy = ServiceTokenExchangeTransform.AuthenticatedPolicy,
        });

        ServiceTokenExchangeTransform.Add(context);

        Assert.Empty(context.RequestTransforms);
    }

    private static TransformBuilderContext Context(RouteConfig route) => new()
    {
        Services = new ServiceCollection().BuildServiceProvider(),
        Route = route,
    };
}
