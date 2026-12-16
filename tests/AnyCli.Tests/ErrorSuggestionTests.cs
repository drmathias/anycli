// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using AnyCli.Tests.Fixtures;
using AnyCli.Tests.Helpers;

namespace AnyCli.Tests;

public class ErrorSuggestionTests
{
    [Test]
    public async Task Suggestions_AreEnabledByDefault()
    {
        var app = CreateApp();

        var result = await TestAppHarness.RunAsync(app, ["remot"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Unknown command 'remot'. Did you mean 'remote'?{Environment.NewLine}");
    }

    [Test]
    public async Task ZeroMaxSuggestions_DisablesSuggestions()
    {
        var app = CreateApp(errors => errors.ConfigureSuggestions(
            new SuggestionOptions { MaxSuggestions = 0 }));

        var result = await TestAppHarness.RunAsync(app, ["remot"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Unknown command 'remot'.{Environment.NewLine}");
    }

    [Test]
    public async Task UnknownCommand_SuggestsClosestCommand()
    {
        var app = CreateApp();

        var result = await TestAppHarness.RunAsync(app, ["remot"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Unknown command 'remot'. Did you mean 'remote'?{Environment.NewLine}");
    }

    [Test]
    public async Task UnknownNestedCommand_SuggestsFullPath()
    {
        var app = CreateApp();

        var result = await TestAppHarness.RunAsync(app, ["remote", "ad"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Unknown command 'remote ad'. Did you mean 'remote add'?{Environment.NewLine}");
    }

    [Test]
    public async Task UnknownOption_SuggestsClosestOption()
    {
        var app = CreateApp();

        var result = await TestAppHarness.RunAsync(app, ["run", "--verbsoe"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Unknown option '--verbsoe'. Did you mean '--verbose'?{Environment.NewLine}");
    }

    [Test]
    public async Task MalformedOption_SuggestsClosestOption()
    {
        var app = CreateApp();

        var result = await TestAppHarness.RunAsync(app, ["run", "-verbose=1"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Invalid option '-verbose'. Did you mean '--verbose'?{Environment.NewLine}");
    }

    [Test]
    public async Task MalformedOption_DoesNotSuggestWithoutCloseMatch()
    {
        var app = CreateApp();

        var result = await TestAppHarness.RunAsync(app, ["run", "-ab=1"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Invalid option '-ab'.{Environment.NewLine}");
    }

    [Test]
    public async Task UnknownGlobalOption_SuggestsClosestOption()
    {
        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .AddGlobalOptions<TestGlobalOptions>()
            .ConfigureCommands(commands => commands
                .AddCommand<SuggestGlobalCommand, SuggestGlobalParameters>("run"))
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["--log-levl", "run"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Unknown option '--log-levl'. Did you mean '--log-level'?{Environment.NewLine}");
    }

    [Test]
    public async Task UnknownFrameworkOption_SuggestsHelp()
    {
        var app = CreateApp();

        var result = await TestAppHarness.RunAsync(app, ["--helo"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Unknown option '--helo'. Did you mean '--help'?{Environment.NewLine}");
    }

    [Test]
    public async Task UnknownFrameworkOption_SuggestsVersionWhenConfigured()
    {
        var app = CreateApp(version: "1.2.3");

        var result = await TestAppHarness.RunAsync(app, ["--versoin"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Unknown option '--versoin'. Did you mean '--version'?{Environment.NewLine}");
    }

    [Test]
    public async Task UnknownFrameworkOption_DoesNotSuggestVersionWhenNotConfigured()
    {
        var app = CreateApp();

        var result = await TestAppHarness.RunAsync(app, ["--versoin"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Unknown option '--versoin'.{Environment.NewLine}");
    }

    [Test]
    public async Task MultipleSuggestions_UseOneOfMessage()
    {
        var app = CreateApp(errors => errors.ConfigureSuggestions(
            new SuggestionOptions { MaxSuggestions = 2 }));

        var result = await TestAppHarness.RunAsync(app, ["run", "--forma"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Unknown option '--forma'. Did you mean one of: '--format', '--form'?{Environment.NewLine}");
    }

    [Test]
    public async Task CustomMatcher_IsUsed()
    {
        var app = CreateApp(errors => errors.UseSuggestionMatcher(new FixedMatcher()));

        var result = await TestAppHarness.RunAsync(app, ["run", "--nope"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Unknown option '--nope'. Did you mean '--verbose'?{Environment.NewLine}");
    }

    [Test]
    public async Task SuggestionMatcher_IsResolvedFromServiceProvider()
    {
        var serviceProvider = new StubServiceProvider();
        serviceProvider.Add(() => new InjectedMatcher("--injected"));

        var app = CreateApp(
            errors => errors.UseSuggestionMatcher<InjectedMatcher>(),
            serviceProvider: serviceProvider);

        var result = await TestAppHarness.RunAsync(app, ["run", "--nope"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Unknown option '--nope'. Did you mean '--injected'?{Environment.NewLine}");
    }

    [Test]
    public async Task CommandErrors_ExposeCandidates()
    {
        string[] available = ["remote", "run"];

        var unknown = new CommandError.UnknownCommand("remot", available);
        var missing = new CommandError.MissingSubcommand("remote", available);

        await Assert.That(unknown.ValidCandidates.Count).IsEqualTo(2);
        await Assert.That(unknown.ValidCandidates[0]).IsEqualTo("remote");
        await Assert.That(unknown.ValidCandidates[1]).IsEqualTo("run");
        await Assert.That(missing.ValidCandidates.Count).IsEqualTo(2);
        await Assert.That(missing.ValidCandidates[0]).IsEqualTo("remote");
        await Assert.That(missing.ValidCandidates[1]).IsEqualTo("run");
    }

    [Test]
    public async Task CustomHandler_ReceivesSuggestionOnContext()
    {
        var app = CreateApp(errors => errors
            .UseHandler(_ => new SuggestionHandler()));

        var result = await TestAppHarness.RunAsync(app, ["remot"]);

        await Assert.That(result.Error).IsEqualTo(
            $"suggestion:remote{Environment.NewLine}");
    }

    [Test]
    public async Task CustomHandler_ReceivesNoSuggestionWhenDisabled()
    {
        var app = CreateApp(errors => errors
            .ConfigureSuggestions(new SuggestionOptions { MaxSuggestions = 0 })
            .UseHandler(_ => new SuggestionHandler()));

        var result = await TestAppHarness.RunAsync(app, ["remot"]);

        await Assert.That(result.Error).IsEqualTo(
            $"suggestion:none{Environment.NewLine}");
    }

    [Test]
    public async Task SegmentedWriter_ReceivesSuggestionValuePart()
    {
        var writer = new CapturingSegmentedWriter();
        var app = CreateApp(errors => errors
            .UseWriter(writer));

        var result = await TestAppHarness.RunAsync(app, ["remot"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(writer.Text).IsNull();
        await Assert.That(writer.Message).IsNotNull();

        var message = writer.Message!;
        var suggestion = message.Parts.Single(
            part => part.Kind == CommandErrorMessagePartKind.SuggestionValue);

        await Assert.That(suggestion.Text).IsEqualTo("remote");
        await Assert.That(message.Parts.Any(part =>
            part.Kind == CommandErrorMessagePartKind.SuggestionLabel &&
            part.Text.Contains("Did you mean"))).IsTrue();
        await Assert.That(message.Text).IsEqualTo(
            "Unknown command 'remot'. Did you mean 'remote'?");
    }

    [Test]
    public async Task SuggestionSeparator_CanPlaceSuggestionOnNewLine()
    {
        var app = CreateApp(errors => errors
            .UseMessageProvider<NewLineSuggestionMessageProvider>());

        var result = await TestAppHarness.RunAsync(app, ["remot"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).IsEqualTo(
            $"Unknown command 'remot'.{Environment.NewLine}" +
            $"Did you mean 'remote'?{Environment.NewLine}");
    }

    [Test]
    public async Task Suggestions_AreLocalized()
    {
        var app = CreateApp(
            localization: LocalizationOptions.FromCulture("fr"));

        var result = await TestAppHarness.RunAsync(app, ["remot"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Error).Contains("Vouliez-vous dire 'remote'?");
    }

    private static ConsoleApp CreateApp(
        Action<CommandErrorHandlingBuilder>? configureErrors = null,
        string? version = null,
        LocalizationOptions? localization = null,
        IServiceProvider? serviceProvider = null)
    {
        var builder = ConsoleAppBuilder.Create()
            .WithName("anycli");

        if (serviceProvider is not null) builder = builder.UseServiceProvider(serviceProvider);
        if (version is not null) builder = builder.WithVersion(version);
        if (localization is not null) builder = builder.ConfigureLocalization(localization);
        if (configureErrors is not null) builder = builder.ConfigureErrorHandling(configureErrors);

        return builder
            .ConfigureCommands(commands => commands
                .AddCommand<NoOpCommand>("ping")
                .AddGroup("remote", "Manage remotes", group => group
                    .AddCommand<NoOpCommand>("add"))
                .AddCommand<SuggestOptionCommand, SuggestOptionParameters>("run"))
            .Build();
    }

    private sealed class NoOpCommand : NoParametersCommand
    {
        public override int Execute(CommandContext context) => 0;
    }

    private sealed class SuggestOptionCommand : ICommand<SuggestOptionParameters>
    {
        public int Execute(CommandContext context, SuggestOptionParameters parameters) => 0;
    }

    private sealed class SuggestGlobalCommand : ICommand<SuggestGlobalParameters>
    {
        public int Execute(CommandContext context, SuggestGlobalParameters parameters) => 0;
    }

    private sealed class FixedMatcher : ISuggestionMatcher
    {
        public IReadOnlyList<string> Match(
            string typo,
            IReadOnlyList<string> candidates) => ["--verbose"];
    }

    private sealed class InjectedMatcher(string suggestion) : ISuggestionMatcher
    {
        public IReadOnlyList<string> Match(
            string typo,
            IReadOnlyList<string> candidates) => [suggestion];
    }

    private sealed class NewLineSuggestionMessageProvider : LocalizedCommandErrorMessageProvider
    {
        protected override string SuggestionSeparator => Environment.NewLine;
    }

    private sealed class CapturingSegmentedWriter : ICommandErrorWriter, ISegmentedCommandErrorWriter
    {
        public string? Text { get; private set; }

        public CommandErrorMessage? Message { get; private set; }

        public ValueTask WriteAsync(
            CommandErrorContext context,
            string message,
            CancellationToken cancellationToken)
        {
            Text = message;
            return ValueTask.CompletedTask;
        }

        public ValueTask WriteAsync(
            CommandErrorContext context,
            CommandErrorMessage message,
            CancellationToken cancellationToken)
        {
            Message = message;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class SuggestionHandler : ICommandErrorHandler
    {
        public ValueTask HandleAsync(
            CommandErrorContext context,
            CancellationToken cancellationToken)
        {
            var value = context.Suggestion?.Values.FirstOrDefault() ?? "none";
            context.Console.Error.WriteLine($"suggestion:{value}");
            return ValueTask.CompletedTask;
        }
    }
}

public sealed partial class SuggestOptionParameters
{
    [Option("--verbose", "-v")]
    public bool Verbose { get; set; }

    [Option("--format")]
    public string Format { get; set; } = "";

    [Option("--form")]
    public string Form { get; set; } = "";
}

public sealed partial class SuggestGlobalParameters : TestGlobalOptions;
