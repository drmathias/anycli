---
title: How to test a .NET CLI application end-to-end
description: Test C# CLI commands, argument parsing, stdout, stderr, interactive stdin prompts, and exit codes in-process with CliTestHarness and any .NET test framework.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Test a CLI application

It is preferable to test the whole `ConsoleApp`, not just the command class. That exercises parsing, dependency injection, help and error handling, and the process exit code.

`AnyCli.Testing` is test-framework agnostic and works with xUnit, NUnit, MSTest, or TUnit. The examples below use TUnit; replace the attributes and assertions with your test framework's equivalents if needed.

Using Spectre.Console? See [Test a CLI application that uses the Spectre.Console adapter](test-an-anycli-spectreconsole-application.md).

## Add test packages

Add the core testing package to the test project:

```bash
dotnet add package AnyCli.Testing
```

## Create a testable app

AnyCLI provides a testing harness that can be used to test your app end-to-end. The harness tests any `ConsoleApp`. A minimal app is enough to demonstrate it:

```csharp
var app = ConsoleAppBuilder.Create()
    .WithName("hello")
    .ConfigureCommands(commands => commands
        .AddCommand<GreetCommand>("greet"))
    .Build();

public sealed class GreetCommand : NoParametersCommand
{
    public override int Execute(CommandContext context)
    {
        context.Console.Output.WriteLine("Hello!");
        return 0;
    }
}
```

For larger apps, keep composition in a reusable factory so tests can vary dependencies without changing the app structure.

## Run with the harness

`CliTestHarness` implements `IConsole` and captures output and error while the app runs:

```csharp
using AnyCli.Testing;

using var harness = new CliTestHarness();

var exitCode = await harness.RunAsync(app, ["greet"]);

await Assert.That(exitCode).IsEqualTo(0);
await Assert.That(harness.OutputText).Contains("Hello!");
```

`RunAsync` starts the app on a background task so synchronous work, such as prompts, can block while the test coordinates input.

## Test exit codes and errors

```csharp
[Test]
public async Task UnknownCommand_ReturnsCommandLineError()
{
    using var harness = new CliTestHarness();

    var exitCode = await harness.RunAsync(app, ["unknown"]);

    await Assert.That(exitCode).IsEqualTo(2);
    await Assert.That(harness.OutputText).IsEmpty();
    await Assert.That(harness.ErrorText).Contains("unknown");
}
```

## Test input

For commands that read `context.Console.Input`, wait for the prompt, then push a line:

```csharp
public sealed class ReadNameCommand : NoParametersCommand
{
    public override int Execute(CommandContext context)
    {
        context.Console.Output.Write("Name:");
        var name = context.Console.Input.ReadLine();
        context.Console.Output.WriteLine($"Hello {name}");
        return 0;
    }
}
```

```csharp
[Test]
public async Task ReadName_WritesGreeting()
{
    using var harness = new CliTestHarness();

    var app = ConsoleAppBuilder.Create()
        .WithName("hello")
        .ConfigureCommands(commands => commands.AddCommand<ReadNameCommand>("read"))
        .Build();

    var runTask = harness.RunAsync(app, ["read"]);
    await harness.WaitForOutputAsync("Name:");

    harness.Input.PushLine("Susan");

    var exitCode = await runTask;

    await Assert.That(exitCode).IsEqualTo(0);
    await Assert.That(harness.OutputText).Contains("Hello Susan");
}
```

## Assert that input is not read

To verify a non-interactive command path does not touch input, enable `FailOnInputRead` and assert the read count:

```csharp
using var harness = new CliTestHarness
{
    FailOnInputRead = true,
};

var exitCode = await harness.RunAsync(app, ["list"]);

await Assert.That(exitCode).IsEqualTo(0);
await Assert.That(harness.InputReadCount).IsEqualTo(0);
```

If the command attempts to read input, the read throws immediately instead of blocking.

## Set a timeout for waits

Waits can hang indefinitely if expected output never appears. Pass a cancellation token with a timeout:

```csharp
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));

await harness.WaitForOutputAsync("Name:", timeout.Token);
```

The same applies to `WaitForErrorAsync`. If the timeout expires, the wait throws `OperationCanceledException` and fails the test.

## Test behavior

- Create a fresh app and harness for each test.
- Assert exit codes as well as output.
- Prefer assertions on visible text.
- Use `WaitForOutputAsync` or `WaitForErrorAsync` before sending input when the response depends on runtime output.
- Use timeout cancellation tokens for waits so tests fail instead of hanging.
- Test interceptors through the application so their ordering and short-circuit behavior are exercised.

## Related

- [Dependency injection](../getting-started/dependency-injection.md)
- [Test a CLI application that uses the Spectre.Console adapter](test-an-anycli-spectreconsole-application.md)
