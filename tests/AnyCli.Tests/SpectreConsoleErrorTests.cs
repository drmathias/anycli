// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using AnyCli.SpectreConsole;
using AnyCli.SpectreConsole.Testing;
using AnyCli.Tests.Fixtures;

namespace AnyCli.Tests;

public class SpectreConsoleErrorTests
{
    [Test]
    public async Task UnrecognizedCommand_UsesSpectreErrorWriter()
    {
        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureCommands(_ => { })
            .ConfigureErrorHandling(errors => errors
                .UseSpectreErrorWriter())
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["nope"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Output).IsEmpty();
        await Assert.That(result.Error).Contains("Unknown command");
        await Assert.That(result.Error).Contains("nope");
    }

    [Test]
    public async Task SuggestionValue_UsesSuggestionValueStyle()
    {
        using var harness = new SpectreCliTestHarness
        {
            FailOnInputRead = true,
        };

        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureSpectreConsole(harness.SpectreOptions)
            .ConfigureErrorHandling(errors => errors
                .UseSpectreErrorWriter())
            .ConfigureCommands(commands => commands.AddCommand<NoOpCommand>("remote"))
            .Build();

        var exitCode = await harness.RunAsync(app, ["remot"]);

        await Assert.That(exitCode).IsEqualTo(2);
        await Assert.That(harness.ErrorText).Contains("Did you mean");
        await Assert.That(harness.ErrorText).Contains("remote");
        await Assert.That(harness.ErrorText).Contains("\u001b[32m");
    }

    private sealed class NoOpCommand : NoParametersCommand
    {
        public override int Execute(CommandContext context) => 0;
    }
}
