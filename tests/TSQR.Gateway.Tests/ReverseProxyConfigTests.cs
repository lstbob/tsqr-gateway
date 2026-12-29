using Microsoft.Extensions.Configuration;

namespace TSQR.Gateway.Tests;

public class ReverseProxyConfigTests
{
    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Docker.json")]
    public void Routes_ReferenceExistingClustersAndKnownPolicies(string fileName)
    {
        var configuration = Load(fileName);
        var routes = configuration.GetSection("ReverseProxy:Routes").GetChildren().ToList();
        var clusters = configuration.GetSection("ReverseProxy:Clusters").GetChildren()
            .Select(cluster => cluster.Key)
            .ToHashSet(StringComparer.Ordinal);
        var allowedPolicies = new HashSet<string>(StringComparer.Ordinal)
        {
            "Authenticated",
            "Anonymous",
        };

        Assert.NotEmpty(routes);
        Assert.NotEmpty(clusters);

        foreach (var route in routes)
        {
            var clusterId = route["ClusterId"];
            Assert.False(
                string.IsNullOrWhiteSpace(clusterId),
                $"Route '{route.Key}' has no ClusterId.");
            Assert.Contains(clusterId!, clusters);
            Assert.True(route.GetSection("Match").Exists(), $"Route '{route.Key}' has no Match section.");

            var policy = route["AuthorizationPolicy"];
            Assert.NotNull(policy);
            Assert.Contains(policy, allowedPolicies);
        }
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Docker.json")]
    public void JwksRoute_IsPublicAndTargetsAutheo(string fileName)
    {
        var configuration = Load(fileName);
        var route = configuration.GetSection("ReverseProxy:Routes").GetChildren()
            .SingleOrDefault(candidate => candidate.Key == "autheo-jwks");

        Assert.NotNull(route);
        Assert.Equal("autheo", route["ClusterId"]);
        Assert.Equal("/.well-known/jwks.json", route["Match:Path"]);
        Assert.Equal("Anonymous", route["AuthorizationPolicy"]);
    }

    [Theory]
    [InlineData("appsettings.json", "support-tickets-submit")]
    [InlineData("appsettings.Docker.json", "support-tickets-submit")]
    [InlineData("appsettings.json", "support-tickets-read")]
    [InlineData("appsettings.Docker.json", "support-tickets-read")]
    [InlineData("appsettings.json", "support-tickets-get")]
    [InlineData("appsettings.Docker.json", "support-tickets-get")]
    [InlineData("appsettings.json", "support-ticket-comments")]
    [InlineData("appsettings.Docker.json", "support-ticket-comments")]
    public void TicketRoute_RequiresAuthentication(string fileName, string routeId)
    {
        var configuration = Load(fileName);
        var route = configuration.GetSection("ReverseProxy:Routes").GetChildren()
            .SingleOrDefault(candidate => candidate.Key == routeId);

        Assert.NotNull(route);
        Assert.Equal("support", route["ClusterId"]);
        Assert.Equal("Authenticated", route["AuthorizationPolicy"]);
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Docker.json")]
    public void The_comment_route_targets_the_support_service_for_reading_and_adding_comments(string fileName)
    {
        var route = FindRoute(Load(fileName), "support-ticket-comments");

        Assert.NotNull(route);
        Assert.Equal("support", route["ClusterId"]);
        Assert.Equal("/api/tickets/{id}/comments", route["Match:Path"]);
        Assert.Equal("GET,POST", JoinedMethods(route));
        Assert.Null(route["Metadata:TokenExchange"]);
        Assert.False(route.GetSection("Transforms").Exists());
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Docker.json")]
    public void The_comment_route_is_not_public(string fileName)
    {
        var route = FindRoute(Load(fileName), "support-ticket-comments");

        Assert.NotNull(route);
        Assert.Equal("Authenticated", route["AuthorizationPolicy"]);
    }

    [Fact]
    public void Both_configuration_files_hold_the_same_comment_route()
    {
        var fromJson = FindRoute(Load("appsettings.json"), "support-ticket-comments");
        var fromDocker = FindRoute(Load("appsettings.Docker.json"), "support-ticket-comments");

        Assert.NotNull(fromJson);
        Assert.NotNull(fromDocker);
        Assert.Equal(fromJson["ClusterId"], fromDocker["ClusterId"]);
        Assert.Equal(fromJson["AuthorizationPolicy"], fromDocker["AuthorizationPolicy"]);
        Assert.Equal(fromJson["Match:Path"], fromDocker["Match:Path"]);
        Assert.Equal(JoinedMethods(fromJson), JoinedMethods(fromDocker));
    }

    [Theory]
    [InlineData("appsettings.json", "support-tickets-read", "/api/tickets", "GET", "Authenticated")]
    [InlineData("appsettings.json", "support-tickets-get", "/api/tickets/{id}", "GET", "Authenticated")]
    [InlineData("appsettings.json", "support-tickets-submit", "/api/tickets", "POST", "Authenticated")]
    [InlineData("appsettings.json", "support-admin", "/api/tickets/{**catch-all}", "PATCH", "Authenticated")]
    [InlineData("appsettings.json", "support-incidents", "/api/incidents/{**catch-all}", "", "Authenticated")]
    [InlineData("appsettings.Docker.json", "support-tickets-read", "/api/tickets", "GET", "Authenticated")]
    [InlineData("appsettings.Docker.json", "support-tickets-get", "/api/tickets/{id}", "GET", "Authenticated")]
    [InlineData("appsettings.Docker.json", "support-tickets-submit", "/api/tickets", "POST", "Authenticated")]
    [InlineData("appsettings.Docker.json", "support-admin", "/api/tickets/{**catch-all}", "PATCH", "Authenticated")]
    [InlineData("appsettings.Docker.json", "support-incidents", "/api/incidents/{**catch-all}", "", "Authenticated")]
    public void The_other_support_routes_keep_their_paths_methods_and_policies(
        string fileName, string routeId, string path, string methods, string policy)
    {
        var route = FindRoute(Load(fileName), routeId);

        Assert.NotNull(route);
        Assert.Equal("support", route["ClusterId"]);
        Assert.Equal(path, route["Match:Path"]);
        Assert.Equal(methods, JoinedMethods(route));
        Assert.Equal(policy, route["AuthorizationPolicy"]);
    }

    [Theory]
    [InlineData("appsettings.json", "support-public")]
    [InlineData("appsettings.Docker.json", "support-public")]
    [InlineData("appsettings.json", "support-uptime")]
    [InlineData("appsettings.Docker.json", "support-uptime")]
    [InlineData("appsettings.json", "support-team")]
    [InlineData("appsettings.Docker.json", "support-team")]
    [InlineData("appsettings.json", "support-content")]
    [InlineData("appsettings.Docker.json", "support-content")]
    [InlineData("appsettings.json", "support-contact")]
    [InlineData("appsettings.Docker.json", "support-contact")]
    [InlineData("appsettings.json", "support-health")]
    [InlineData("appsettings.Docker.json", "support-health")]
    public void The_public_support_routes_keep_the_anonymous_policy(string fileName, string routeId)
    {
        var route = FindRoute(Load(fileName), routeId);

        Assert.NotNull(route);
        Assert.Equal("Anonymous", route["AuthorizationPolicy"]);
    }

    [Theory]
    [InlineData("appsettings.json", "support-uptime")]
    [InlineData("appsettings.Docker.json", "support-uptime")]
    [InlineData("appsettings.json", "support-contact")]
    [InlineData("appsettings.Docker.json", "support-contact")]
    public void PublicSupportRoute_ExchangesTheTokenOfASignedInCaller(string fileName, string routeId)
    {
        var configuration = Load(fileName);
        var route = configuration.GetSection("ReverseProxy:Routes").GetChildren()
            .SingleOrDefault(candidate => candidate.Key == routeId);

        Assert.NotNull(route);
        Assert.Equal("Anonymous", route["AuthorizationPolicy"]);
        Assert.Equal("Optional", route["Metadata:TokenExchange"]);
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Docker.json")]
    public void QuickRegisterRoute_RequiresAuthentication(string fileName)
    {
        var configuration = Load(fileName);
        var route = configuration.GetSection("ReverseProxy:Routes").GetChildren()
            .SingleOrDefault(candidate => candidate.Key == "communities-quick-register");

        Assert.NotNull(route);
        Assert.Equal("communities", route["ClusterId"]);
        Assert.Equal("Authenticated", route["AuthorizationPolicy"]);
    }

    [Fact]
    public void JwtAudience_IsGateway()
    {
        var configuration = Load("appsettings.json");

        Assert.Equal(
            TSQR.Gateway.Api.Security.ServiceAudiences.Gateway,
            configuration["Jwt:Audience"]);
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Docker.json")]
    public void SoupKitchenRoutes_StripExternalPrefix(string fileName)
    {
        var configuration = Load(fileName);
        var routes = configuration.GetSection("ReverseProxy:Routes").GetChildren()
            .Where(route => route["ClusterId"] == "soup-kitchen")
            .ToList();

        Assert.NotEmpty(routes);

        foreach (var route in routes)
        {
            var path = route["Match:Path"];
            Assert.NotNull(path);
            Assert.StartsWith("/api/soup-kitchen", path);

            var transforms = route.GetSection("Transforms").GetChildren().ToList();
            Assert.Equal(2, transforms.Count);
            Assert.Equal("/api/soup-kitchen", transforms[0]["PathRemovePrefix"]);
            Assert.Equal("/api", transforms[1]["PathPrefix"]);
        }
    }

    [Theory]
    [InlineData("appsettings.json", "/api/soup-kitchen/dashboard/stats")]
    [InlineData("appsettings.json", "/api/soup-kitchen/events")]
    [InlineData("appsettings.json", "/api/soup-kitchen/events/1")]
    [InlineData("appsettings.json", "/api/soup-kitchen/meals")]
    [InlineData("appsettings.json", "/api/soup-kitchen/guests")]
    [InlineData("appsettings.json", "/api/soup-kitchen/donations")]
    [InlineData("appsettings.json", "/api/soup-kitchen/volunteers")]
    [InlineData("appsettings.Docker.json", "/api/soup-kitchen/dashboard/stats")]
    [InlineData("appsettings.Docker.json", "/api/soup-kitchen/events")]
    [InlineData("appsettings.Docker.json", "/api/soup-kitchen/events/1")]
    [InlineData("appsettings.Docker.json", "/api/soup-kitchen/meals")]
    [InlineData("appsettings.Docker.json", "/api/soup-kitchen/guests")]
    [InlineData("appsettings.Docker.json", "/api/soup-kitchen/donations")]
    [InlineData("appsettings.Docker.json", "/api/soup-kitchen/volunteers")]
    public void SoupKitchenReads_AreNotPublic(string fileName, string path)
    {
        var configuration = Load(fileName);
        var routes = configuration.GetSection("ReverseProxy:Routes").GetChildren().ToList();

        var publicRoute = routes.SingleOrDefault(route =>
            string.Equals(route["Match:Path"], path, StringComparison.Ordinal) &&
            !string.Equals(route["AuthorizationPolicy"], "Authenticated", StringComparison.Ordinal));

        Assert.Null(publicRoute);

        var catchAll = Assert.Single(routes, route => route.Key == "soup-kitchen-api");
        Assert.Equal("Authenticated", catchAll["AuthorizationPolicy"]);
        Assert.Equal("/api/soup-kitchen/{**catch-all}", catchAll["Match:Path"]);
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Docker.json")]
    public void LearningRoutes_StripExternalPrefix(string fileName)
    {
        var configuration = Load(fileName);
        var routes = configuration.GetSection("ReverseProxy:Routes").GetChildren()
            .Where(route => route["ClusterId"] == "learning")
            .ToList();

        Assert.NotEmpty(routes);

        foreach (var route in routes)
        {
            var path = route["Match:Path"];
            Assert.NotNull(path);
            Assert.StartsWith("/api/learning", path);

            var transforms = route.GetSection("Transforms").GetChildren().ToList();
            Assert.Equal(2, transforms.Count);
            Assert.Equal("/api/learning", transforms[0]["PathRemovePrefix"]);
            Assert.Equal("/api", transforms[1]["PathPrefix"]);
        }
    }

    [Theory]
    [InlineData("appsettings.json", "/api/learning/decks")]
    [InlineData("appsettings.json", "/api/learning/decks/1")]
    [InlineData("appsettings.json", "/api/learning/practice/queue")]
    [InlineData("appsettings.json", "/api/learning/stats")]
    [InlineData("appsettings.Docker.json", "/api/learning/decks")]
    [InlineData("appsettings.Docker.json", "/api/learning/decks/1")]
    [InlineData("appsettings.Docker.json", "/api/learning/practice/queue")]
    [InlineData("appsettings.Docker.json", "/api/learning/stats")]
    public void LearningReads_AreNotPublic(string fileName, string path)
    {
        var configuration = Load(fileName);
        var routes = configuration.GetSection("ReverseProxy:Routes").GetChildren().ToList();

        var publicRoute = routes.SingleOrDefault(route =>
            string.Equals(route["Match:Path"], path, StringComparison.Ordinal) &&
            !string.Equals(route["AuthorizationPolicy"], "Authenticated", StringComparison.Ordinal));

        Assert.Null(publicRoute);

        var catchAll = Assert.Single(routes, route => route.Key == "learning-api");
        Assert.Equal("Authenticated", catchAll["AuthorizationPolicy"]);
        Assert.Equal("/api/learning/{**catch-all}", catchAll["Match:Path"]);
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Docker.json")]
    public void Clusters_HaveDestinations(string fileName)
    {
        var configuration = Load(fileName);
        var clusters = configuration.GetSection("ReverseProxy:Clusters").GetChildren().ToList();

        Assert.NotEmpty(clusters);

        foreach (var cluster in clusters)
        {
            var destinations = cluster.GetSection("Destinations").GetChildren().ToList();
            Assert.NotEmpty(destinations);
            foreach (var destination in destinations)
            {
                Assert.False(
                    string.IsNullOrWhiteSpace(destination["Address"]),
                    $"Destination '{cluster.Key}/{destination.Key}' has no Address.");
            }
        }
    }

    private static readonly string[] PublicRoutes =
    [
        "identity POST /api/auth/register",
        "autheo POST /api/auth/login",
        "autheo POST /api/auth/refresh",
        "autheo GET /api/auth/health",
        "autheo POST /api/auth/forgot-password",
        "autheo POST /api/auth/reset-password",
        "autheo GET /.well-known/jwks.json",
        "support GET /api/apps",
        "support GET /api/uptime/{**catch-all}",
        "support GET /api/team",
        "support GET /api/content/{**catch-all}",
        "support POST /api/contact",
        "support GET /api/support/health",
        "identity GET /api/health",
        "identity GET /api/profile/avatar/{userId}",
        "communities GET /api/communities/countries",
        "communities GET /api/communities/cities",
        "communities GET /api/communities/neighbourhoods",
        "communities GET /api/communities/dashboard/stats",
        "communities GET /api/communities",
        "communities GET /api/communities/{id}",
        "ui ANY /{**catch-all}",
    ];

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Docker.json")]
    public void Every_route_declares_a_policy(string fileName)
    {
        var routes = Load(fileName).GetSection("ReverseProxy:Routes").GetChildren().ToList();

        Assert.NotEmpty(routes);
        var undeclared = routes
            .Where(route => route["AuthorizationPolicy"] is not ("Authenticated" or "Anonymous"))
            .Select(route => route.Key)
            .ToList();
        Assert.Empty(undeclared);
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Docker.json")]
    public void Only_the_listed_public_routes_are_anonymous(string fileName)
    {
        var configuration = Load(fileName);

        var mismatches = CompareWithPublicList(configuration);

        Assert.Empty(mismatches);
    }

    [Fact]
    public void A_policy_that_drifts_from_the_list_is_detected()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ReverseProxy:Routes:support-team:AuthorizationPolicy"] = "Authenticated",
            })
            .Build();

        var mismatches = CompareWithPublicList(configuration);

        Assert.Contains("support-team", mismatches);
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Docker.json")]
    public void The_registration_goes_to_the_registration_path_of_identity(string fileName)
    {
        var route = Load(fileName).GetSection("ReverseProxy:Routes:identity-auth-register");

        Assert.Equal("identity", route["ClusterId"]);
        Assert.Equal("/api/users/register", Assert.Single(route.GetSection("Transforms").GetChildren())["PathSet"]);
    }

    [Fact]
    public void Both_config_files_have_the_same_route_policies()
    {
        static Dictionary<string, string?> Policies(string file) =>
            Load(file).GetSection("ReverseProxy:Routes").GetChildren()
                .ToDictionary(route => route.Key, route => route["AuthorizationPolicy"]);

        Assert.Equal(Policies("appsettings.json"), Policies("appsettings.Docker.json"));
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Docker.json")]
    public void RateLimiting_and_ForwardedHeaders_sections_are_valid(string fileName)
    {
        var configuration = Load(fileName);

        Assert.True(configuration.GetValue<int>("RateLimiting:PermitLimit") > 0);
        Assert.True(configuration.GetValue<int>("RateLimiting:WindowSeconds") > 0);
        var networks = configuration.GetSection("ForwardedHeaders:TrustedNetworks").Get<string[]>();
        Assert.NotNull(networks);
        Assert.NotEmpty(networks);
        foreach (var network in networks)
            Assert.True(System.Net.IPNetwork.TryParse(network, out _), $"'{network}' is not a CIDR network.");
    }

    private static List<string> CompareWithPublicList(IConfiguration configuration)
    {
        var mismatches = new List<string>();
        var listed = new HashSet<string>(PublicRoutes, StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var route in configuration.GetSection("ReverseProxy:Routes").GetChildren())
        {
            var methods = route.GetSection("Match:Methods").GetChildren().Select(method => method.Value).ToList();
            var method = methods.Count == 0 ? "ANY" : string.Join(",", methods);
            var key = $"{route["ClusterId"]} {method} {route["Match:Path"]}";
            var anonymous = route["AuthorizationPolicy"] == "Anonymous";
            var isListed = listed.Contains(key);
            if (isListed)
                seen.Add(key);
            if (anonymous != isListed)
                mismatches.Add(route.Key);
        }

        mismatches.AddRange(listed.Except(seen).Select(key => $"missing:{key}"));
        return mismatches;
    }

    private static IConfigurationSection? FindRoute(IConfiguration configuration, string routeId) =>
        configuration.GetSection("ReverseProxy:Routes").GetChildren()
            .SingleOrDefault(candidate => candidate.Key == routeId);

    private static string JoinedMethods(IConfiguration route) =>
        string.Join(",", route.GetSection("Match:Methods").GetChildren().Select(method => method.Value));

    private static IConfiguration Load(string fileName) =>
        new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile(fileName, optional: false)
            .Build();
}
