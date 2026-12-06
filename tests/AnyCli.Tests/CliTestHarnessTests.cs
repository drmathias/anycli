// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using AnyCli.Testing;

namespace AnyCli.Tests;

public class CliTestHarnessTests
{
    [Test]
    public async Task InteractiveCommand_CanWaitForOutputBeforeSendingLine()
    {
        using var harness = new CliTestHarness();

        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureCommands(commands => commands.AddCommand<ReadLineCommand>("read"))
            .Build();

        var runTask = harness.RunAsync(app, ["read"]);

        await harness.WaitForOutputAsync("Name:");
        harness.Input.PushLine("Susan");

        var exitCode = await runTask;

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(harness.OutputText).Contains("Hello Susan");
        await Assert.That(harness.ErrorText).IsEmpty();
    }

    [Test]
    public async Task InteractiveCommand_WaitsCanBeCancelled()
    {
        using var harness = new CliTestHarness();

        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureCommands(commands => commands.AddCommand<ReadLineCommand>("read"))
            .Build();

        var runTask = harness.RunAsync(app, ["read"]);

        await harness.WaitForOutputAsync("Name:");

        using var cancellation = new CancellationTokenSource();
        var outputWait = harness.WaitForOutputAsync("never", cancellation.Token);
        var errorWait = harness.WaitForErrorAsync("never", cancellation.Token);
        cancellation.Cancel();

        await Assert.That(await WasCancelledAsync(outputWait)).IsTrue();
        await Assert.That(await WasCancelledAsync(errorWait)).IsTrue();

        harness.Input.PushLine("Susan");

        var exitCode = await runTask;

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(harness.OutputText).Contains("Hello Susan");
    }

    [Test]
    public async Task NonInteractiveCommand_CapturesOutputAndError()
    {
        using var harness = new CliTestHarness
        {
            FailOnInputRead = true,
        };

        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureCommands(commands => commands.AddCommand<WriteOutputCommand>("write"))
            .Build();

        var exitCode = await harness.RunAsync(app, ["write"]);

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(harness.OutputText).Contains("output");
        await Assert.That(harness.ErrorText).Contains("error");
        await Assert.That(harness.InputReadCount).IsEqualTo(0);
    }

    [Test]
    public async Task FailOnInputRead_ThrowsWhenLineInputIsRead()
    {
        using var harness = new CliTestHarness
        {
            FailOnInputRead = true,
        };

        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .ConfigureCommands(commands => commands.AddCommand<ReadLineCommand>("read"))
            .Build();

        var failed = false;
        try
        {
            await harness.RunAsync(app, ["read"]);
        }
        catch (InvalidOperationException)
        {
            failed = true;
        }

        await Assert.That(failed).IsTrue();
        await Assert.That(harness.InputReadCount).IsEqualTo(1);
    }

    private sealed class ReadLineCommand : NoParametersCommand
    {
        public override int Execute(CommandContext context)
        {
            context.Console.Output.Write("Name:");
            var name = context.Console.Input.ReadLine();
            context.Console.Output.WriteLine($"Hello {name}");
            return 0;
        }
    }

    private sealed class WriteOutputCommand : NoParametersCommand
    {
        public override int Execute(CommandContext context)
        {
            context.Console.Output.WriteLine("output");
            context.Console.Error.WriteLine("error");
            return 0;
        }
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
}

