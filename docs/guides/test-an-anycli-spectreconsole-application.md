---
title: How to test a Spectre.Console CLI app in .NET
description: Test Spectre.Console markup, tables, error streams, and interactive prompts end-to-end with deterministic ANSI output using SpectreCliTestHarness.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Test a CLI application that uses the Spectre.Console adapter

This guide covers the Spectre.Console-specific testing additions. See [Test a CLI application](test-an-anycli-application.md) for the shared harness concepts.

The examples use TUnit. Replace the attributes and assertions with your test framework's equivalents if needed.

## Add test packages

Add the Spectre.Console testing package to the test project:

```bash
dotnet add package AnyCli.SpectreConsole.Testing
```

The package includes the shared `AnyCli.Testing` harness and depends on `AnyCli.SpectreConsole`.

## Create the test app

Configure Spectre.Console using the harness options:

```csharp
using AnyCli.SpectreConsole;
using AnyCli.SpectreConsole.Testing;

using Spectre.Console;

using var harness = new SpectreCliTestHarness();

var app = ConsoleAppBuilder.Create()
    .WithName("hello")
    .ConfigureSpectreConsole(harness.SpectreOptions)
    .ConfigureCommands(commands => commands
        .AddCommand<OutputCommand>("write")
        .AddCommand<ConfirmCommand>("confirm"))
    .Build();
```

`SpectreCliTestHarness` inherits `CliTestHarness`, so `RunAsync`, `Input.PushLine`, `WaitForOutputAsync`, `WaitForErrorAsync`, `OutputText`, and `ErrorText` work the same way.

The examples use these test commands:

```csharp
public sealed class OutputCommand : NoParametersCommand
{
    public override int Execute(CommandContext context)
    {
        var output = context.GetAnsiConsole(WritingTo.Output);
        var error = context.GetAnsiConsole(WritingTo.Error);

        output.MarkupLine("output");
        error.MarkupLine("error");
        return 0;
    }
}

public sealed class ConfirmCommand : NoParametersCommand
{
    public override int Execute(CommandContext context)
    {
        var confirmed = context.GetAnsiConsole(WritingTo.Output).Confirm("Continue?", false);
        context.Console.Output.Write(confirmed ? "confirmed" : "declined");
        return 0;
    }
}
```

## Test Spectre output

Spectre output and error are captured separately:

```csharp
using var harness = new SpectreCliTestHarness();

var app = ConsoleAppBuilder.Create()
    .WithName("hello")
    .ConfigureSpectreConsole(harness.SpectreOptions)
    .ConfigureCommands(commands => commands.AddCommand<OutputCommand>("write"))
    .Build();

var exitCode = await harness.RunAsync(app, ["write"]);

await Assert.That(exitCode).IsEqualTo(0);
await Assert.That(harness.OutputText).Contains("output");
await Assert.That(harness.ErrorText).Contains("error");
```

`harness.SpectreOptions` forces deterministic ANSI output and enables interactive mode.

## Test interactive prompts

Spectre input is separate from `context.Console.Input`. Push it through `harness.AnsiInput`:

```csharp
[Test]
public async Task Confirm_WritesResult()
{
    using var harness = new SpectreCliTestHarness();

    var app = ConsoleAppBuilder.Create()
        .WithName("hello")
        .ConfigureSpectreConsole(harness.SpectreOptions)
        .ConfigureCommands(commands => commands.AddCommand<ConfirmCommand>("confirm"))
        .Build();

    var runTask = harness.RunAsync(app, ["confirm"]);

    await harness.WaitForOutputAsync("Continue?");
    harness.AnsiInput.PushTextWithEnter("y");

    var exitCode = await runTask;

    await Assert.That(exitCode).IsEqualTo(0);
    await Assert.That(harness.OutputText).Contains("confirmed");
}
```

`Confirm` and other line-based prompts read a line, so use `PushTextWithEnter`.

For key-based prompts, use `PushKey` or `PushCharacter`:

```csharp
harness.AnsiInput.PushKey(ConsoleKey.Enter);
```

## Set a timeout for waits

Waits can hang indefinitely if the expected output never appears. Pass a cancellation token with a timeout:

```csharp
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));

await harness.WaitForOutputAsync("Continue?", timeout.Token);
```

The same applies to `WaitForErrorAsync`. If the timeout expires, the wait throws `OperationCanceledException` and fails the test.

## Assert that input is not read

`SpectreCliTestHarness.FailOnInputRead` covers both standard input and Spectre prompt input:

```csharp
using var harness = new SpectreCliTestHarness
{
    FailOnInputRead = true,
};

var exitCode = await harness.RunAsync(app, ["write"]);

await Assert.That(exitCode).IsEqualTo(0);
await Assert.That(harness.InputReadCount).IsEqualTo(0);
```

If the command reads either input stream, the read throws immediately.

## Input streams

There are two separate input paths:

- `context.Console.Input`: use `harness.Input.PushLine`.
- Spectre.Console prompts: use `harness.AnsiInput.PushTextWithEnter`, `PushKey`, or `PushCharacter`.

Do not use `harness.Input.PushLine` for Spectre prompts; it will not feed the Spectre console input.

## Test behavior

- Use `SpectreCliTestHarness` instead of `CliTestHarness` for apps using Spectre.Console.
- Pass `harness.SpectreOptions` to `ConfigureSpectreConsole` for deterministic interactive tests.
- Prefer assertions on visible text over exact ANSI sequences.
- Use `WaitForOutputAsync` before pushing input when the response depends on runtime output.
- Use timeout cancellation tokens for waits so tests fail instead of hanging.

## Related

- [Test a CLI application](test-an-anycli-application.md)
- [Spectre.Console adapter reference](../reference/spectre-console-adapter.md)
- [Styled output with Spectre.Console](../getting-started/styled-output-with-spectreconsole.md)
