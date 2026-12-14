// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

#:sdk Cake.Sdk@6.3.0

var target = Argument("target", "Default");
var configuration = Argument("configuration", "Release");
var versionArgument = Argument("package-version", string.Empty).Trim();

if (string.IsNullOrWhiteSpace(versionArgument))
    throw new CakeException("A version is required. Pass it with --package-version=<semver>, for example: dotnet cake.cs -- --package-version=1.2.3");

if (!SemVersion.TryParse(versionArgument, out var version))
    throw new CakeException($"Invalid version '{versionArgument}'. Specify a semantic version such as 1.2.3 or 1.2.3-beta.1.");

var versionText = version.ToString();
var solution = "./AnyCli.slnx";
var packagesDirectory = "./artifacts/packages";
var benchmarkResultsDirectory = "./benchmarks/results/latest";
var packageProjects = new[]
{
    "./src/AnyCli/AnyCli.csproj",
    "./src/AnyCli.Testing/AnyCli.Testing.csproj",
    "./src/AnyCli.SpectreConsole/AnyCli.SpectreConsole.csproj",
    "./src/AnyCli.SpectreConsole.Testing/AnyCli.SpectreConsole.Testing.csproj",
};
var benchmarkDocFiles = new[]
{
    "README.md",
    "docs/comparison/benchmarks.md",
    "docs/index.md",
    "docs/comparison/other-cli-frameworks.md",
};

//////////////////////////////////////////////////////////////////////
// TASKS
//////////////////////////////////////////////////////////////////////

Task("Clean")
    .Does(() =>
{
    if (DirectoryExists("./artifacts")) CleanDirectory("./artifacts");
});

Task("Restore")
    .IsDependentOn("Clean")
    .Does(() => DotNetRestore(solution, new DotNetRestoreSettings()));

Task("Build")
    .IsDependentOn("Restore")
    .Does(() => DotNetBuild(solution, new DotNetBuildSettings
    {
        Configuration = configuration,
        NoRestore = true,
        MSBuildSettings = CreateVersionedMsBuildSettings(versionText),
    }));

Task("Test")
    .IsDependentOn("Build")
    .Does(() => DotNetTest(solution, new DotNetTestSettings
    {
        Configuration = configuration,
        NoBuild = true,
        NoRestore = true,
    }));

Task("Pack")
    .IsDependentOn("Build")
    .Does(() =>
{
    foreach (var project in packageProjects)
    {
        DotNetPack(project, new DotNetPackSettings
        {
            Configuration = configuration,
            OutputDirectory = packagesDirectory,
            NoBuild = true,
            NoRestore = true,
            MSBuildSettings = CreateVersionedMsBuildSettings(versionText),
        });
    }
});

Task("PrepareRelease")
    .IsDependentOn("Test")
    .Does(() =>
{
    EnsureCleanWorktree();

    var benchmarkExitCode = StartProcess("bash", new ProcessSettings
    {
        Arguments = "./benchmarks/run.sh",
    });
    if (benchmarkExitCode != 0)
    {
        throw new CakeException($"Benchmark run failed with exit code {benchmarkExitCode}.");
    }

    RunGit(
        "add",
        "README.md",
        "docs/comparison/benchmarks.md",
        "docs/index.md",
        "docs/comparison/other-cli-frameworks.md");

    var hasBenchmarkChanges = StartProcess("git", new ProcessSettings
    {
        Arguments = $"diff --cached --quiet -- {string.Join(' ', benchmarkDocFiles)}",
    }) != 0;

    if (hasBenchmarkChanges)
    {
        var commitMessage = $"chore: update benchmark results for v{versionText}";
        var commitExitCode = StartProcess("git", new ProcessSettings
        {
            Arguments = new ProcessArgumentBuilder()
                .Append("commit")
                .Append("-m")
                .AppendQuoted(commitMessage),
        });
        if (commitExitCode != 0)
        {
            throw new CakeException($"Git commit failed with exit code {commitExitCode}.");
        }
    }
    else
    {
        Console.WriteLine("Benchmark results did not change any documentation files.");
    }

    Console.WriteLine("Run this command to complete the release:");
    Console.WriteLine($"dotnet cake.cs -- --target=Release --package-version={versionText}");
});

Task("Release")
    .IsDependentOn("Test")
    .IsDependentOn("Pack")
    .Does(() =>
{
    EnsureCleanWorktree();
    EnsureChangelogEntry(version, versionText);

    var packages = GetFiles($"{packagesDirectory}/*.nupkg")
        .Concat(GetFiles($"{packagesDirectory}/*.snupkg"))
        .ToArray();
    if (packages.Length == 0)
    {
        throw new CakeException($"No NuGet packages were found in {packagesDirectory}.");
    }

    var benchmarkResults = GetFiles($"{benchmarkResultsDirectory}/*").ToArray();
    if (benchmarkResults.Length == 0)
    {
        throw new CakeException(
            $"No benchmark results were found in {benchmarkResultsDirectory}. " +
            "Run PrepareRelease first.");
    }

    var branch = GetGitOutput("rev-parse", "--abbrev-ref", "HEAD").Trim();
    if (string.Equals(branch, "HEAD", StringComparison.Ordinal))
    {
        throw new CakeException("Release cannot run from a detached HEAD.");
    }

    var commit = GetGitOutput("rev-parse", "HEAD").Trim();
    var pushExitCode = StartProcess("git", new ProcessSettings
    {
        Arguments = new ProcessArgumentBuilder()
            .Append("push")
            .Append("origin")
            .AppendQuoted(branch),
    });
    if (pushExitCode != 0)
    {
        throw new CakeException($"Git push failed with exit code {pushExitCode}.");
    }

    var tag = $"v{versionText}";
    var arguments = new ProcessArgumentBuilder()
        .Append("release")
        .Append("create")
        .AppendQuoted(tag);

    foreach (var package in packages) arguments.AppendQuoted(package.FullPath);
    foreach (var result in benchmarkResults) arguments.AppendQuoted(result.FullPath);

    arguments
        .Append("--target")
        .AppendQuoted(commit)
        .Append("--title")
        .AppendQuoted(tag)
        .Append("--generate-notes");

    var repository = GetGitHubRepository();
    if (!string.IsNullOrWhiteSpace(repository)) arguments.Append("--repo").AppendQuoted(repository);

    var settings = new ProcessSettings { Arguments = arguments };
    var githubToken = GetConfigurationValue("GH_TOKEN") ?? GetConfigurationValue("GITHUB_TOKEN");
    if (!string.IsNullOrWhiteSpace(githubToken))
    {
        settings.EnvironmentVariables = new Dictionary<string, string>
        {
            ["GH_TOKEN"] = githubToken,
        };
    }

    var exitCode = StartProcess("gh", settings);
    if (exitCode != 0) throw new CakeException($"gh release create failed with exit code {exitCode}.");
});

Task("Publish")
    .IsDependentOn("Release");

Task("Default")
    .IsDependentOn("Test")
    .IsDependentOn("Pack");

//////////////////////////////////////////////////////////////////////
// HELPERS
//////////////////////////////////////////////////////////////////////

static void EnsureCleanWorktree()
{
    var status = GetGitOutput("status", "--porcelain");
    if (!string.IsNullOrWhiteSpace(status))
    {
        throw new CakeException(
            "The working tree must be clean before this target. Commit or stash changes first.");
    }
}

static void EnsureChangelogEntry(SemVersion version, string versionText)
{
    if (version.IsPreRelease)
    {
        return;
    }

    var changelogPath = "./docs/changelog.md";
    if (!FileExists(changelogPath))
    {
        throw new CakeException(
            $"A changelog is required for stable releases. Add an entry for '{versionText}' to '{changelogPath}'.");
    }

    var changelog = System.IO.File.ReadAllText(changelogPath);
    if (!changelog.Contains($"## v{versionText}", StringComparison.Ordinal))
    {
        throw new CakeException(
            $"The changelog at '{changelogPath}' does not contain an entry for '{versionText}'. Add a '## {versionText}' section.");
    }
}

static void RunGit(params string[] arguments)
{
    var builder = new ProcessArgumentBuilder();
    foreach (var argument in arguments) builder.Append(argument);

    var exitCode = StartProcess("git", new ProcessSettings { Arguments = builder });
    if (exitCode != 0) throw new CakeException($"Git command failed with exit code {exitCode}.");
}

static string GetGitOutput(params string[] arguments)
{
    var builder = new ProcessArgumentBuilder();
    foreach (var argument in arguments) builder.Append(argument);

    var exitCode = StartProcess(
        "git",
        new ProcessSettings
        {
            Arguments = builder,
            RedirectStandardOutput = true,
        },
        out var output);

    if (exitCode != 0) throw new CakeException($"Git command failed with exit code {exitCode}.");

    return string.Join(Environment.NewLine, output);
}

static DotNetMSBuildSettings CreateVersionedMsBuildSettings(string versionText)
{
    var settings = new DotNetMSBuildSettings()
        .WithProperty("Version", versionText)
        .WithProperty("ContinuousIntegrationBuild", "true");

    var repositoryUrl = GetConfigurationValue("REPOSITORY_URL");
    if (!string.IsNullOrWhiteSpace(repositoryUrl)) settings.WithProperty("RepositoryUrl", repositoryUrl);

    var packageProjectUrl = GetConfigurationValue("PACKAGE_PROJECT_URL");
    if (!string.IsNullOrWhiteSpace(packageProjectUrl)) settings.WithProperty("PackageProjectUrl", packageProjectUrl);

    return settings;
}

static string? GetGitHubRepository()
{
    var repository = GetConfigurationValue("GITHUB_REPOSITORY");
    if (!string.IsNullOrWhiteSpace(repository)) return repository;

    var repositoryUrl = GetConfigurationValue("REPOSITORY_URL");
    if (string.IsNullOrWhiteSpace(repositoryUrl)) return null;

    var value = repositoryUrl.Trim().TrimEnd('/');
    if (value.EndsWith(".git", StringComparison.OrdinalIgnoreCase)) value = value[..^4];

    var lastSlash = value.LastIndexOf('/');
    var previousSlash = lastSlash > 0 ? value.LastIndexOf('/', lastSlash - 1) : -1;
    return previousSlash >= 0 ? value[(previousSlash + 1)..] : null;
}

static string? GetConfigurationValue(string name)
{
    var environmentValue = Environment.GetEnvironmentVariable(name);
    if (!string.IsNullOrWhiteSpace(environmentValue)) return environmentValue;

    const string envFile = "./.env";
    if (!FileExists(envFile)) return null;

    foreach (var rawLine in System.IO.File.ReadAllLines(envFile))
    {
        var line = rawLine.Trim();
        if (line.Length == 0 || line[0] == '#') continue;

        var separatorIndex = line.IndexOf('=');
        if (separatorIndex <= 0) continue;

        var key = line[..separatorIndex].Trim();
        if (key.StartsWith("export ", StringComparison.Ordinal)) key = key["export ".Length..].Trim();

        if (!string.Equals(key, name, StringComparison.Ordinal)) continue;

        var value = line[(separatorIndex + 1)..].Trim();
        if (value.Length >= 2 &&
            ((value[0] == '"' && value[^1] == '"') ||
             (value[0] == '\'' && value[^1] == '\''))) value = value[1..^1];

        return value;
    }

    return null;
}

//////////////////////////////////////////////////////////////////////
// EXECUTION
//////////////////////////////////////////////////////////////////////

RunTarget(target);
