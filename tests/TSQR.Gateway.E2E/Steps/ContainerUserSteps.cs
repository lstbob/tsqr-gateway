using Reqnroll;

namespace TSQR.Gateway.E2E.Steps;

[Binding]
public sealed class ContainerUserSteps
{
    private const string RuntimeFromPrefix = "FROM mcr.microsoft.com/dotnet/aspnet";
    private const string RuntimeFromSuffix = "AS runtime";

    private List<string> dockerfile = [];
    private List<string> runtime = [];

    [Given("the Dockerfile of the gateway")]
    public void GivenTheDockerfileOfTheGateway() => dockerfile = ReadDockerfile();

    [When("I read its runtime stage")]
    public void WhenIReadItsRuntimeStage() => runtime = RuntimeStage(dockerfile);

    [Then("the stage selects the user {string} before the entrypoint")]
    public void ThenTheStageSelectsTheUserBeforeTheEntrypoint(string user)
    {
        var instruction = $"USER {user}";
        var userIndex = runtime.IndexOf(instruction);
        var entrypointIndex = runtime.FindIndex(line => Keyword(line) == "ENTRYPOINT");

        Assert.True(userIndex >= 0, $"The runtime stage has no line \"{instruction}\".");
        Assert.True(entrypointIndex >= 0, "The runtime stage has no ENTRYPOINT line.");
        Assert.True(userIndex < entrypointIndex, $"\"{instruction}\" is not before the ENTRYPOINT.");
    }

    [Then("no stage selects the user root")]
    public void ThenNoStageSelectsTheUserRoot() =>
        Assert.All(UserValues(dockerfile), value => Assert.False(IsRoot(value)));

    private static List<string> ReadDockerfile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var path = Path.Combine(directory.FullName, "Dockerfile");
            if (File.Exists(path) && File.Exists(Path.Combine(directory.FullName, "TSQR.Gateway.slnx")))
            {
                return File.ReadAllLines(path).Select(line => line.Trim()).ToList();
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("The Dockerfile was not found above the test output folder.");
    }

    private static List<string> RuntimeStage(List<string> lines)
    {
        var index = lines.FindIndex(line =>
            line.StartsWith(RuntimeFromPrefix, StringComparison.Ordinal)
            && line.EndsWith(RuntimeFromSuffix, StringComparison.Ordinal));

        Assert.True(index >= 0, "The Dockerfile has no runtime stage.");
        return lines.Skip(index + 1).ToList();
    }

    private static List<string> UserValues(List<string> lines) =>
        lines
            .Where(line => Keyword(line) == "USER")
            .Select(line => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[1])
            .ToList();

    private static bool IsRoot(string value)
    {
        var user = value.Split(':')[0];
        return user is "root" or "0";
    }

    private static string Keyword(string line)
    {
        var first = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return first?.ToUpperInvariant() ?? string.Empty;
    }
}
