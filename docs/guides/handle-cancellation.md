---
title: Handle Ctrl+C, SIGTERM, and cancellation
description: Wire CancelKeyPress and PosixSignalRegistration to a CancellationToken, stop commands and spinners cleanly, and enforce timeouts.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Handle cancellation

Async commands and interceptors receive a `CancellationToken`. Use it to stop work when the user presses `Ctrl+C`, sends `SIGTERM` on Unix, or when another part of the application requests cancellation.

## See it in action

<video autoplay loop muted playsinline width="775" height="235" poster="../images/recordings/guides/handle-cancellation.webp" aria-label="Terminal recording showing a Spectre.Console spinner and cancellation">
  <source src="../images/recordings/guides/handle-cancellation.webm" type="video/webm">
  <source src="../images/recordings/guides/handle-cancellation.mp4" type="video/mp4">
</video>

## Wire Ctrl+C to a token

Create a `CancellationTokenSource`, cancel it from `Console.CancelKeyPress`, and pass its token to `RunAsync`:

```csharp
using var cancellationTokenSource = new CancellationTokenSource();

Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellationTokenSource.Cancel();
};

try
{
    return await app.RunAsync(args, cancellationTokenSource.Token);
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Operation canceled");
    return 130;
}
finally
{
    await Log.CloseAndFlushAsync();
}
```

Setting `eventArgs.Cancel = true` prevents the runtime from terminating immediately, so commands can clean up before the process exits. Exit code `130` is the conventional shell code for `Ctrl+C`. `Console.CancelKeyPress` works for interactive `Ctrl+C` on both Windows and Unix-like systems.

`RunAsync` checks the token before dispatch and passes it through interceptors to the command. A canceled token therefore prevents a command from starting and interrupts one that is already running.

## Handle SIGTERM (Unix)

`Console.CancelKeyPress` does not fire when a process receives `SIGTERM`. On Unix-like systems, `SIGTERM` is sent by `kill`, `systemd`, `docker stop`, and most process supervisors to request a graceful shutdown.

Register a `PosixSignalRegistration` for `SIGTERM`, set `context.Cancel = true` to prevent immediate termination, and cancel the same token passed to `RunAsync`:

```csharp
using System.Runtime.InteropServices;

using var cancellationTokenSource = new CancellationTokenSource();
var exitCode = 130;

Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    exitCode = 130;
    cancellationTokenSource.Cancel();
};

using var sigterm = PosixSignalRegistration.Create(
    PosixSignal.SIGTERM,
    context =>
    {
        context.Cancel = true;
        exitCode = 143;
        cancellationTokenSource.Cancel();
    });

try
{
    return await app.RunAsync(args, cancellationTokenSource.Token);
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Operation canceled");
    return exitCode;
}
finally
{
    await Log.CloseAndFlushAsync();
}
```

Exit code `143` is the conventional shell code for `128 + 15` (`SIGTERM`), while `130` remains the code for `Ctrl+C`. Setting `context.Cancel = true` makes termination cooperative: the process exits after `RunAsync` returns. If a command ignores the token, `SIGTERM` will not terminate it immediately, so pass the token through to cancellable operations as shown below.

`PosixSignalRegistration` handles `SIGTERM` on Unix-like systems; on Windows, `SIGTERM` is not sent by process supervisors, and `Console.CancelKeyPress` remains the standard cancellation path.

## Observe cancellation in commands

Pass the token to cancellable operations and check it between units of work:

```csharp
public sealed class ImportCommand
    : IAsyncCommand<ImportParameters, TodoExitCode>
{
    public async Task<TodoExitCode> ExecuteAsync(
        CommandContext context,
        ImportParameters parameters,
        CancellationToken cancellationToken)
    {
        await foreach (var line in File.ReadLinesAsync(
            parameters.Source,
            cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await ImportLineAsync(line, cancellationToken);
        }

        return TodoExitCode.Success;
    }

    private static Task ImportLineAsync(
        string line,
        CancellationToken cancellationToken) =>
        Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken);
}
```

If the app uses the Spectre.Console adapter, run cancellable work inside a status spinner:

```csharp
var console = context.GetAnsiConsole(WritingTo.Output);

await console.Status().StartAsync(
    "Waiting for cancellation...",
    async status =>
    {
        status.Spinner(Spinner.Known.Dots);
        await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
    });
```

This requires the `AnyCli.SpectreConsole` package and the `AnyCli.SpectreConsole` and `Spectre.Console` namespaces. The spinner stops when the work completes or the token is canceled.

Cancellation is cooperative: a command keeps running until it observes the token. Use `ThrowIfCancellationRequested` for synchronous checks and pass the token to async APIs such as file, network, and input operations:

```csharp
var input = await context.Console.Input.ReadLineAsync(cancellationToken);
```

Do not catch `OperationCanceledException` and return success. Let it propagate unless you need to perform cleanup first; in that case, rethrow it after cleanup.

## Cancel from interceptors

Interceptors receive the same token and can pass it to the next stage:

```csharp
using AnyCli.Interceptors;

public sealed class TimeoutInterceptor
    : ICommandInterceptor
{
    public async Task<int> InterceptAsync(
        CommandInterceptorContext context,
        Func<CancellationToken, Task<int>> next,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource
            .CreateLinkedTokenSource(cancellationToken);

        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        return await next.Invoke(timeout.Token);
    }
}
```

A linked token source lets an interceptor add its own cancellation condition, such as a timeout, without discarding cancellation from `Ctrl+C`.

## Related

- [Write an interceptor](write-an-interceptor.md)
- [Typed exit codes](../getting-started/typed-exit-codes.md)
- [Logging with interceptors](../getting-started/logging-with-interceptors.md)
