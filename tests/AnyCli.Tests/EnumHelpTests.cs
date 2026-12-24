// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using AnyCli.Tests.Fixtures;

namespace AnyCli.Tests;

public class EnumHelpTests
{
    [Test]
    public async Task DefaultHelp_ListsAllowedValuesForEnumParameters()
    {
        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureLocalization(LocalizationOptions.FromCulture("en"))
            .ConfigureCommands(commands =>
                commands.AddCommand<EnumHelpCommand, EnumHelpParameters>("serve"))
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["serve", "--help"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Error).IsEmpty();
        await Assert.That(GetLine(result.Output, "<format>")).Contains(
            "Output format [allowed values: plain-text, json-lines]");
        await Assert.That(GetLine(result.Output, "--http2-mode")).Contains(
            "Option for handling HTTP/2 requests [default: refuse] [allowed values: allow, refuse]");
        await Assert.That(GetLine(result.Output, "--log-level")).Contains(
            "Configure the log level [default: info] [allowed values: trace, debug, info, warn, error]");
        await Assert.That(GetLine(result.Output, "--extra-level")).Contains(
            "Extra log level [default: warn] [allowed values: trace, debug, info, warn, error]");
        await Assert.That(GetLine(result.Output, "--levels")).Contains(
            "Log levels [default: info, warn] [allowed values: trace, debug, info, warn, error]");
    }

    [Test]
    public async Task DefaultHelp_ListsAllAllowedValuesForLargeEnums()
    {
        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureLocalization(LocalizationOptions.FromCulture("en"))
            .ConfigureCommands(commands =>
                commands.AddCommand<LargeEnumHelpCommand, LargeEnumHelpParameters>("large"))
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["large", "--help"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(GetLine(result.Output, "--mode")).Contains(
            "[allowed values: one, two, three, four, five, six, seven, eight, nine, ten, eleven, twelve]");
    }

    [Test]
    public async Task DefaultHelp_DoesNotListAllowedValuesForNonEnumParameters()
    {
        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureLocalization(LocalizationOptions.FromCulture("en"))
            .ConfigureCommands(commands =>
                commands.AddCommand<EnumHelpCommand, EnumHelpParameters>("serve"))
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["serve", "--help"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        var countLine = GetLine(result.Output, "--count");
        var nameLine = GetLine(result.Output, "--name");

        await Assert.That(countLine).Contains("Number of items [default: 3]");
        await Assert.That(countLine).DoesNotContain("allowed values");
        await Assert.That(nameLine).Contains("Server name [default: default]");
        await Assert.That(nameLine).DoesNotContain("allowed values");
    }

    [Test]
    public async Task DefaultHelp_DistinguishesExhaustiveFromNonExhaustiveHintValues()
    {
        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureLocalization(LocalizationOptions.FromCulture("en"))
            .ConfigureCommands(commands =>
                commands.AddCommand<CustomHintValuesCommand, CustomHintValuesParameters>("custom"))
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["custom", "--help"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(GetLine(result.Output, "<format>")).Contains(
            "Output format [hint values: plain, json]");
        await Assert.That(GetLine(result.Output, "--mode")).Contains(
            "Output mode [allowed values: fast, slow]");
    }

    [Test]
    public async Task DefaultHelp_HintValuesAttributeOverridesParameterHintValues()
    {
        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureLocalization(LocalizationOptions.FromCulture("en"))
            .ConfigureCommands(commands =>
                commands.AddCommand<AttributeHintValuesCommand, AttributeHintValuesParameters>("attr"))
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["attr", "--help"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(GetLine(result.Output, "<target>")).Contains(
            "Target [hint values: one, two]");
        await Assert.That(GetLine(result.Output, "--format")).Contains(
            "Output format [hint values: compact, pretty]");
        await Assert.That(GetLine(result.Output, "--color")).Contains(
            "Color [allowed values: red, green, blue]");
    }

    [Test]
    public async Task HelpMetadata_ExposesHintValues()
    {
        var app = ConsoleAppBuilder.Create()
            .ConfigureCommands(commands =>
                commands.AddCommand<EnumHelpCommand, EnumHelpParameters>("serve"))
            .ConfigureHelp(help => help.UseRenderer<HintValuesHelpRenderer>())
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["serve", "--help"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).IsEqualTo(
            "format:plain-text,json-lines:True|http2-mode:allow,refuse:True|count::False");
    }

    private static string GetLine(string output, string value) =>
        output.Split('\n').Single(line => line.TrimStart().StartsWith(value, StringComparison.Ordinal));

    private sealed class EnumHelpCommand : ICommand<EnumHelpParameters>
    {
        public int Execute(CommandContext context, EnumHelpParameters parameters) => 0;
    }

    private sealed class LargeEnumHelpCommand : ICommand<LargeEnumHelpParameters>
    {
        public int Execute(CommandContext context, LargeEnumHelpParameters parameters) => 0;
    }

    private sealed class CustomHintValuesCommand : ICommand<CustomHintValuesParameters>
    {
        public int Execute(CommandContext context, CustomHintValuesParameters parameters) => 0;
    }

    private sealed class AttributeHintValuesCommand : ICommand<AttributeHintValuesParameters>
    {
        public int Execute(CommandContext context, AttributeHintValuesParameters parameters) => 0;
    }

    private sealed class HintValuesHelpRenderer : IHelpRenderer
    {
        public ValueTask WriteRootHelpAsync(
            RootHelpContext context,
            CancellationToken cancellationToken) => default;

        public ValueTask WriteCommandHelpAsync(
            CommandHelpContext context,
            CancellationToken cancellationToken)
        {
            var argument = context.Command.Arguments[0];
            var enumOption = context.Command.Options.Single(option => option.Names[0] == "--http2-mode");
            var countOption = context.Command.Options.Single(option => option.Names[0] == "--count");
            context.Console.Output.Write(
                $"{argument.Name}:{string.Join(",", argument.HintValues.Values)}:{argument.HintValues.IsExhaustive}|" +
                $"{enumOption.Names[0].TrimStart('-')}:{string.Join(",", enumOption.HintValues.Values)}:{enumOption.HintValues.IsExhaustive}|" +
                $"{countOption.Names[0].TrimStart('-')}:{string.Join(",", countOption.HintValues.Values)}:{countOption.HintValues.IsExhaustive}");
            return ValueTask.CompletedTask;
        }
    }
}

public sealed partial class EnumHelpParameters
{
    [Argument(0)]
    [HelpDescription("Output format")]
    public OutputFormat Format { get; set; }

    [Option("http2-mode")]
    [HelpDescription("Option for handling HTTP/2 requests")]
    public Http2Mode Mode { get; set; } = Http2Mode.Refuse;

    [Option("log-level")]
    [HelpDescription("Configure the log level")]
    public LogLevel Level { get; set; } = LogLevel.Info;

    [Option("extra-level")]
    [HelpDescription("Extra log level")]
    public LogLevel? ExtraLevel { get; set; } = LogLevel.Warn;

    [Option("levels")]
    [HelpDescription("Log levels")]
    public LogLevel[] Levels { get; set; } = [LogLevel.Info, LogLevel.Warn];

    [Option("count")]
    [HelpDescription("Number of items")]
    public int Count { get; set; } = 3;

    [Option("name")]
    [HelpDescription("Server name")]
    public string Name { get; set; } = "default";
}

public enum OutputFormat
{
    PlainText,
    JSONLines,
}

public enum Http2Mode
{
    Allow,
    Refuse,
}

public enum LogLevel
{
    Trace,
    Debug,
    Info,
    Warn,
    Error,
}

public sealed partial class LargeEnumHelpParameters
{
    [Option("mode")]
    public LargeMode Mode { get; set; } = LargeMode.Six;
}

public enum LargeMode
{
    One,
    Two,
    Three,
    Four,
    Five,
    Six,
    Seven,
    Eight,
    Nine,
    Ten,
    Eleven,
    Twelve,
}

public sealed partial class AttributeHintValuesParameters
{
    [Argument(0)]
    [HelpDescription("Target")]
    [HintValues("one", "two")]
    public string Target { get; set; } = "";

    [Option("format")]
    [HelpDescription("Output format")]
    [HintValues("compact", "pretty")]
    public OutputFormat Format { get; set; }

    [Option("color")]
    [HelpDescription("Color")]
    [HintValues("red", "green", "blue", IsExhaustive = true)]
    public string Color { get; set; } = "";
}

public sealed partial class CustomHintValuesParameters
{
    [Argument(0)]
    [HelpDescription("Output format")]
    [HintValues("plain", "json")]
    public string Format { get; set; } = "";

    [Option("mode")]
    [HelpDescription("Output mode")]
    [HintValues("fast", "slow", IsExhaustive = true)]
    public string Mode { get; set; } = "";
}
