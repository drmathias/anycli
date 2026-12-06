// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using AnyCli.SpectreConsole;
using AnyCli.Tests.Fixtures;

using Spectre.Console;

namespace AnyCli.Tests;

public class SpectreConsoleHelpTests
{
    [Test]
    public async Task HelpRenderer_WritesToAnsiConsole()
    {
        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureHelp(help => help.UseRenderer<AnsiHelpRenderer>())
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["--help"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output.Contains("help", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Error).IsEmpty();
    }

    private sealed class AnsiHelpRenderer : IHelpRenderer
    {
        public ValueTask WriteRootHelpAsync(
            RootHelpContext context,
            CancellationToken cancellationToken)
        {
            context.GetAnsiConsole(WritingTo.Output).Markup("help");
            return ValueTask.CompletedTask;
        }

        public ValueTask WriteCommandHelpAsync(
            CommandHelpContext context,
            CancellationToken cancellationToken)
        {
            context.GetAnsiConsole(WritingTo.Output).Markup("help");
            return ValueTask.CompletedTask;
        }
    }
}
