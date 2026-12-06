// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using AnyCli.SpectreConsole;
using AnyCli.SpectreConsole.Testing;

using Spectre.Console;

namespace AnyCli.Tests;

public class SpectreCliTestHarnessTests
{
    [Test]
    public async Task NonInteractiveCommand_CapturesSpectreOutputAndError()
    {
        using var harness = new SpectreCliTestHarness
        {
            FailOnInputRead = true,
        };

        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureSpectreConsole(harness.SpectreOptions)
            .ConfigureCommands(commands => commands.AddCommand<SpectreOutputCommand>("write"))
            .Build();

        var exitCode = await harness.RunAsync(app, ["write"]);

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(harness.OutputText).Contains("\u001b[");
        await Assert.That(harness.OutputText).Contains("output");
        await Assert.That(harness.ErrorText).Contains("\u001b[");
        await Assert.That(harness.ErrorText).Contains("error");
        await Assert.That(harness.InputReadCount).IsEqualTo(0);
    }

    [Test]
    public async Task InteractiveCommand_CanUsePreloadedInput()
    {
        using var harness = new SpectreCliTestHarness();
        harness.AnsiInput.PushTextWithEnter("y");

        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureSpectreConsole(harness.SpectreOptions)
            .ConfigureCommands(commands => commands.AddCommand<ConfirmCommand>("confirm"))
            .Build();

        var exitCode = await harness.RunAsync(app, ["confirm"]);

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(harness.OutputText).Contains("Continue?");
        await Assert.That(harness.OutputText).Contains("confirmed");
    }

    [Test]
    public async Task InteractiveCommand_CanWaitForOutputBeforeSendingInput()
    {
        using var harness = new SpectreCliTestHarness();

        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureSpectreConsole(harness.SpectreOptions)
            .ConfigureCommands(commands => commands.AddCommand<DelayedConfirmCommand>("confirm"))
            .Build();

        var runTask = harness.RunAsync(app, ["confirm"]);

        await harness.WaitForOutputAsync("Found 3 files");
        await harness.WaitForOutputAsync("Delete these 3 files?");
        harness.AnsiInput.PushTextWithEnter("y");

        var exitCode = await runTask;

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(harness.OutputText).Contains("deleted");
    }

    [Test]
    public async Task InteractiveCommand_WaitsCanBeCancelled()
    {
        using var harness = new SpectreCliTestHarness();

        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureSpectreConsole(harness.SpectreOptions)
            .ConfigureCommands(commands => commands.AddCommand<ConfirmCommand>("confirm"))
            .Build();

        var runTask = harness.RunAsync(app, ["confirm"]);

        await harness.WaitForOutputAsync("Continue?");

        using var cancellation = new CancellationTokenSource();
        var outputWait = harness.WaitForOutputAsync("never", cancellation.Token);
        var errorWait = harness.WaitForErrorAsync("never", cancellation.Token);
        cancellation.Cancel();

        await Assert.That(await WasCancelledAsync(outputWait)).IsTrue();
        await Assert.That(await WasCancelledAsync(errorWait)).IsTrue();

        harness.AnsiInput.PushTextWithEnter("y");

        var exitCode = await runTask;

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(harness.OutputText).Contains("confirmed");
    }

    [Test]
    public async Task FailOnInputRead_ThrowsWhenSpectrePromptReads()
    {
        using var harness = new SpectreCliTestHarness
        {
            FailOnInputRead = true,
        };

        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureSpectreConsole(harness.SpectreOptions)
            .ConfigureCommands(commands => commands.AddCommand<ConfirmCommand>("confirm"))
            .Build();

        var failed = false;
        try
        {
            await harness.RunAsync(app, ["confirm"]);
        }
        catch (InvalidOperationException)
        {
            failed = true;
        }

        await Assert.That(failed).IsTrue();
        await Assert.That(harness.InputReadCount).IsEqualTo(1);
    }

    private static async Task<bool> WasCancelledAsync(Task task)
    {
        try
        {
            await task;
            return false;
        }
        catch (OperationCanceledException)
        {
            return true;
        }
    }

    private sealed class SpectreOutputCommand : NoParametersCommand
    {
        public override int Execute(CommandContext context)
        {
            context.GetAnsiConsole(WritingTo.Output).MarkupLine("[green]output[/]");
            context.GetAnsiConsole(WritingTo.Error).MarkupLine("[red]error[/]");
            return 0;
        }
    }

    private sealed class ConfirmCommand : NoParametersCommand
    {
        public override int Execute(CommandContext context)
        {
            var confirmed = context.GetAnsiConsole(WritingTo.Output).Confirm("Continue?", false);
            context.Console.Output.Write(confirmed ? "confirmed" : "declined");
            return 0;
        }
    }

    private sealed class DelayedConfirmCommand : NoParametersCommand
    {
        public override int Execute(CommandContext context)
        {
            context.Console.Output.WriteLine("Found 3 files");
            var confirmed = context.GetAnsiConsole(WritingTo.Output).Confirm("Delete these 3 files?", false);
            context.Console.Output.WriteLine(confirmed ? "deleted" : "cancelled");
            return 0;
        }
    }
}
