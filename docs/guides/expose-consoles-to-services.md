---
title: Expose CLI consoles to DI services with AsyncLocal
description: Share the active IConsole and Spectre.Console IAnsiConsole instances with deep DI services in a .NET CLI app using an interceptor and AsyncLocal.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Expose consoles to services

Commands receive an `IConsole`, and the Spectre.Console adapter adds `GetAnsiConsole(WritingTo)`. Services resolved deeper in the dependency graph often need the same consoles but do not receive a command context. Use an async-local accessor to expose the active consoles without passing them through every method.

Prefer passing `IConsole` or `IAnsiConsole` explicitly when a method already has access. Use this pattern when this is infeasible, such as when providing an implementation of an abstract type you do not own.

## Define the accessor

The accessor stores a small snapshot instead of the full interceptor context.

```csharp
using AnyCli.Console;
using AnyCli.SpectreConsole;
using Spectre.Console;

public sealed class CommandConsole(
    IConsole console,
    IAnsiConsole output,
    IAnsiConsole error)
{
    public IConsole Console { get; } = console;

    public IAnsiConsole GetAnsiConsole(WritingTo destination) =>
        destination switch
        {
            WritingTo.Output => output,
            WritingTo.Error => error,
            _ => throw new ArgumentOutOfRangeException(nameof(destination)),
        };
}

public interface ICommandConsoleAccessor
{
    CommandConsole? Current { get; }

    IDisposable Push(CommandConsole console);
}

public sealed class CommandConsoleAccessor : ICommandConsoleAccessor
{
    private readonly AsyncLocal<CommandConsole?> _current = new();

    public CommandConsole? Current => _current.Value;

    public IDisposable Push(CommandConsole console)
    {
        ArgumentNullException.ThrowIfNull(console);

        var previous = _current.Value;
        _current.Value = console;
        return new Scope(this, previous);
    }

    private sealed class Scope(
        CommandConsoleAccessor owner,
        CommandConsole? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;
            owner._current.Value = previous;
        }
    }
}
```

`Push` returns a scope that restores the previous value. This avoids leaking the console beyond the command that set it and supports nested command execution.

## Add the interceptor

The console does not depend on global options, so a non-generic interceptor is enough:

```csharp
using AnyCli.Interceptors;
using AnyCli.SpectreConsole;

public sealed class CommandConsoleInterceptor(
    ICommandConsoleAccessor accessor) : ICommandInterceptor
{
    public async Task<int> InterceptAsync(
        CommandInterceptorContext context,
        Func<CancellationToken, Task<int>> next,
        CancellationToken cancellationToken)
    {
        var output = context.GetAnsiConsole(WritingTo.Output);
        var error = context.GetAnsiConsole(WritingTo.Error);
        using var scope = accessor.Push(new CommandConsole(
            context.Console,
            output,
            error));
        return await next.Invoke(cancellationToken);
    }
}
```

The interceptor sets the console before calling `next`, so later interceptors and the command can resolve services that read `Current`.

## Register the services

Register the accessor as a singleton. Each consumer must receive the same instance for `AsyncLocal` to flow correctly.

```csharp
using Microsoft.Extensions.DependencyInjection;

services.AddSingleton<ICommandConsoleAccessor, CommandConsoleAccessor>();
services.AddTransient<CommandConsoleInterceptor>();

var app = ConsoleAppBuilder.Create()
    .UseServiceProvider(provider)
    .AddGlobalOptions<TodoGlobalOptions>()
    .ConfigureCommands<TodoExitCode>(commands => commands
        .AddAsyncCommand<AddCommand, AddParameters>("add", "Add a task"))
    .AddInterceptor<CommandConsoleInterceptor>()
    .Build();
```

Register `CommandConsoleInterceptor` first so later interceptors can use the accessor during their own `InterceptAsync` calls.

## Use the console from a service

Resolve the accessor and read `Current` when the service performs work:

```csharp
using Spectre.Console;

public sealed class TaskReporter(
    ICommandConsoleAccessor consoleAccessor)
{
    public void WriteAdded(string title)
    {
        var console = consoleAccessor.Current
            ?? throw new InvalidOperationException(
                "The command console is only available during command execution.");

        console.GetAnsiConsole(WritingTo.Output).MarkupLineInterpolated(
            $"[green]Added[/] {Markup.Escape(title)}");
    }
}
```

Use `console.Console` for raw console access and `console.GetAnsiConsole(WritingTo.Output)` or `console.GetAnsiConsole(WritingTo.Error)` for Spectre output.

## Lifetime and ordering

- Register the accessor as a singleton. A transient accessor gives each consumer its own `AsyncLocal` and the context will not be visible.
- Read `Current` when the console is needed, not in a service constructor. Interceptors are constructed before any interceptor runs.
- The console is available during interceptor and command execution. It is not available during parsing, help or version handling, or typed parameter binding.
- The scope restores the previous console after the command finishes, including when the command throws or an interceptor short-circuits.
- If a service only needs the console for the duration of one call, passing `IConsole` or `IAnsiConsole` directly is still the simplest option.

## Related

- [Write an interceptor](write-an-interceptor.md)
- [Dependency injection](../getting-started/dependency-injection.md)
- [Spectre.Console adapter reference](../reference/spectre-console-adapter.md)
- [Order of execution](../explanation/order-of-execution.md)
