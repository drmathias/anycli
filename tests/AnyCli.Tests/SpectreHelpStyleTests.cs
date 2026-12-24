// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using AnyCli.SpectreConsole;
using AnyCli.SpectreConsole.Testing;
using AnyCli.Tests.Fixtures;

using Spectre.Console;

namespace AnyCli.Tests;

public class SpectreHelpStyleTests
{
    [Test]
    public async Task HelpRenderer_UsesConfiguredDefaultAndHintValueStyles()
    {
        using var harness = new SpectreCliTestHarness
        {
            FailOnInputRead = true,
        };

        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureLocalization(LocalizationOptions.FromCulture("en"))
            .ConfigureSpectreConsole(harness.SpectreOptions)
            .ConfigureHelp(help => help.UseSpectreHelpRenderer(new SpectreHelpOptions
            {
                DescriptionStyle = new Style(foreground: Color.Red),
                DefaultLabelStyle = new Style(foreground: Color.Yellow),
                DefaultValueStyle = new Style(foreground: Color.Green),
                DefaultValueSeparatorStyle = new Style(foreground: Color.Grey),
                HintLabelStyle = new Style(foreground: Color.Blue),
                HintValuesStyle = new Style(foreground: Color.Magenta),
                HintValuesSeparatorStyle = new Style(foreground: Color.Aqua),
            }))
            .ConfigureCommands(commands =>
                commands.AddCommand<StyledHelpCommand, StyledHelpParameters>("run"))
            .Build();

        var exitCode = await harness.RunAsync(app, ["run", "--help"]);
        var output = harness.OutputText;

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(output).Contains("\u001b[91mOutput mode");
        await Assert.That(output).Contains("\u001b[93m[default: ");
        await Assert.That(output).Contains("\u001b[32mtext\u001b[0m");
        await Assert.That(output).Contains("\u001b[93m]\u001b[0m");
        await Assert.That(output).Contains("\u001b[94m[allowed values: ");
        await Assert.That(output).Contains("\u001b[95mtext\u001b[0m\u001b[96m, \u001b[0m\u001b[95mjson\u001b[0m");
        await Assert.That(output).Contains("\u001b[32mtext\u001b[0m\u001b[90m, \u001b[0m\u001b[32mjson\u001b[0m");
    }

    [Test]
    public async Task HelpRenderer_ValueSeparatorsDefaultToLabelStyles()
    {
        using var harness = new SpectreCliTestHarness
        {
            FailOnInputRead = true,
        };

        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureLocalization(LocalizationOptions.FromCulture("en"))
            .ConfigureSpectreConsole(harness.SpectreOptions)
            .ConfigureHelp(help => help.UseSpectreHelpRenderer(new SpectreHelpOptions
            {
                DefaultLabelStyle = new Style(foreground: Color.Yellow),
                DefaultValueStyle = new Style(foreground: Color.Green),
                HintLabelStyle = new Style(foreground: Color.Blue),
                HintValuesStyle = new Style(foreground: Color.Magenta),
            }))
            .ConfigureCommands(commands =>
                commands.AddCommand<StyledHelpCommand, StyledHelpParameters>("run"))
            .Build();

        var exitCode = await harness.RunAsync(app, ["run", "--help"]);
        var output = harness.OutputText;

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(output).Contains("\u001b[95mtext\u001b[0m\u001b[94m, \u001b[0m\u001b[95mjson\u001b[0m");
        await Assert.That(output).Contains("\u001b[32mtext\u001b[0m\u001b[93m, \u001b[0m\u001b[32mjson\u001b[0m");
    }

    private sealed class StyledHelpCommand : ICommand<StyledHelpParameters>
    {
        public int Execute(CommandContext context, StyledHelpParameters parameters) => 0;
    }
}

public sealed partial class StyledHelpParameters
{
    [Option("mode")]
    [HelpDescription("Output mode")]
    public StyledOutputMode Mode { get; set; } = StyledOutputMode.Text;

    [Option("levels")]
    [HelpDescription("Output levels")]
    public StyledOutputMode[] Levels { get; set; } = [StyledOutputMode.Text, StyledOutputMode.Json];
}

public enum StyledOutputMode
{
    Text,
    Json,
}
