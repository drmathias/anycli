// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using AnyCli.SpectreConsole;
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
}
