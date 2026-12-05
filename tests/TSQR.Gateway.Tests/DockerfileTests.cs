namespace TSQR.Gateway.Tests;

public class DockerfileTests
{
    private const string RuntimeFromPrefix = "FROM mcr.microsoft.com/dotnet/aspnet";
    private const string RuntimeFromSuffix = "AS runtime";
    private const string AppUserInstruction = "USER $APP_UID";

    [Fact]
    public void RuntimeStage_SelectsBuiltInAppUser()
    {
        var lines = ReadDockerfile();
        var runtime = RuntimeStage(lines);

        Assert.Contains(AppUserInstruction, runtime);
        Assert.True(
            runtime.IndexOf(AppUserInstruction) < runtime.FindIndex(line => Keyword(line) == "ENTRYPOINT"),
            "The app user is not selected before the ENTRYPOINT in the runtime stage.");
        Assert.All(UserValues(lines), value => Assert.False(IsRoot(value)));
    }

    [Fact]
    public void RuntimeStage_SetsNonRootUser()
    {
        var runtime = RuntimeStage(ReadDockerfile());

        Assert.Equal(1, runtime.Count(line => line == AppUserInstruction));
    }

    [Fact]
    public void UserInstruction_IsBeforeEntrypoint()
    {
        var runtime = RuntimeStage(ReadDockerfile());

        var userIndex = runtime.IndexOf(AppUserInstruction);
        var entrypointIndex = runtime.FindIndex(line => Keyword(line) == "ENTRYPOINT");

        Assert.True(userIndex >= 0, "The runtime stage has no USER $APP_UID line.");
        Assert.True(entrypointIndex >= 0, "The runtime stage has no ENTRYPOINT line.");
        Assert.True(userIndex < entrypointIndex);
    }

    [Fact]
    public void BuildStage_HasNoUserInstruction()
    {
        var buildStage = BuildStage(ReadDockerfile());

        Assert.DoesNotContain(buildStage, line => Keyword(line) == "USER");
    }

    [Fact]
    public void UserInstruction_IsNotRoot()
    {
        var values = UserValues(ReadDockerfile());

        Assert.NotEmpty(values);
        Assert.All(values, value => Assert.False(IsRoot(value)));
    }

    private static List<string> ReadDockerfile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var dockerfile = Path.Combine(directory.FullName, "Dockerfile");
            if (File.Exists(dockerfile) && File.Exists(Path.Combine(directory.FullName, "TSQR.Gateway.slnx")))
            {
                return File.ReadAllLines(dockerfile).Select(line => line.Trim()).ToList();
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("The Dockerfile was not found above the test output folder.");
    }

    private static int RuntimeFromIndex(List<string> lines)
    {
        var index = lines.FindIndex(line =>
            line.StartsWith(RuntimeFromPrefix, StringComparison.Ordinal)
            && line.EndsWith(RuntimeFromSuffix, StringComparison.Ordinal));

        Assert.True(index >= 0, "The Dockerfile has no runtime stage.");
        return index;
    }

    private static List<string> RuntimeStage(List<string> lines) =>
        lines.Skip(RuntimeFromIndex(lines) + 1).ToList();

    private static List<string> BuildStage(List<string> lines) =>
        lines.Take(RuntimeFromIndex(lines)).ToList();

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
