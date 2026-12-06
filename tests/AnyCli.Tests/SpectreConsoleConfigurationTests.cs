// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using AnyCli.SpectreConsole;
using AnyCli.SpectreConsole.Testing;
using AnyCli.Tests.Fixtures;

using Spectre.Console;

namespace AnyCli.Tests;

public class SpectreConsoleConfigurationTests
{
    [Test]
    public async Task ConfigureSpectreConsole_AppliesOptionsAfterCommandConfiguration()
    {
        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureCommands(commands => commands.AddCommand<MarkupCommand>("markup"))
            .ConfigureSpectreConsole(new DeterministicSpectreConsoleOptions())
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["markup"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains("\u001b[");
        await Assert.That(result.Output).Contains("ok");
    }

    [Test]
    public async Task Create_CanForceAnsi()
    {
        using var output = new StringWriter();
        var console = SpectreConsoleAdapter.Create(
            new TextConsole(new StringReader(string.Empty), output, new StringWriter()).Output,
            new DeterministicSpectreConsoleOptions());

        console.Markup("[green]ok[/]");

        await Assert.That(output.ToString()).IsEqualTo("\u001b[32mok\u001b[0m");
    }

    private sealed class MarkupCommand : NoParametersCommand
    {
        public override int Execute(CommandContext context)
        {
            context.GetAnsiConsole(WritingTo.Output).Markup("[green]ok[/]");
            return 0;
        }
    }
}
