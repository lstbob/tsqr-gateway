using Reqnroll;
using TSQR.Gateway.E2E.Support;

namespace TSQR.Gateway.E2E.Steps;

[Binding]
public sealed class GatewaySteps(ScenarioState state)
{
    [Given("I present the access token {string}")]
    public void GivenIPresentTheAccessToken(string token) => state.AccessToken = token;

    [Given("my requests carry the header {string} with value {string}")]
    public void GivenMyRequestsCarryTheHeader(string name, string value) =>
        Assert.True(state.Api.DefaultRequestHeaders.TryAddWithoutValidation(name, value), $"The header \"{name}\" was not accepted.");
}
