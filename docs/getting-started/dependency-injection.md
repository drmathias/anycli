---
title: Dependency injection in a .NET CLI app
description: Wire up Microsoft.Extensions.DependencyInjection or any IServiceProvider in a .NET CLI app with automatic per-command scoped lifetimes.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Dependency injection

As a CLI app grows, it becomes important to decouple components in your code, to aid maintenance and testing of the application. `todo` currently creates a `TodoStore` inside each command, which couples commands to JSON persistence and makes them harder to test in isolation. In this step, you'll introduce `ITodoStore`, inject it into the commands, and compose the application with Microsoft.Extensions.DependencyInjection.

AnyCLI only requires an `IServiceProvider`, so the same approach works with other DI containers.

## Add the package

Add Microsoft.Extensions.DependencyInjection:

```bash
dotnet add package Microsoft.Extensions.DependencyInjection
```

## Extract the store interface

Introduce `ITodoStore` and rename `TodoStore` to `JsonTodoStore`:

```csharp
public interface ITodoStore
{
    Task<IReadOnlyList<TodoItem>> LoadAsync(CancellationToken cancellationToken);

    Task SaveAsync(
        IReadOnlyList<TodoItem> tasks,
        CancellationToken cancellationToken);
}

public sealed class JsonTodoStore(string path) : ITodoStore
{
    public static string DataPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TodoCli",
        "todo.json");

    // Existing LoadAsync and SaveAsync methods.
}
```

The existing `LoadAsync` and `SaveAsync` methods already match the interface.

## Inject the store into the commands

Change the command constructors to accept `ITodoStore`:

```csharp
public sealed class ListCommand(ITodoStore store) : NoParametersAsyncCommand<TodoExitCode>
{
    // Existing command body.
}

public sealed class AddCommand(ITodoStore store) : IAsyncCommand<AddParameters, TodoExitCode>
{
    // Existing command body.
}

public sealed class DoneCommand(ITodoStore store) : IAsyncCommand<DoneParameters, TodoExitCode>
{
    // Existing command body.
}
```

Remove the `new JsonTodoStore(JsonTodoStore.DataPath)` lines from the command bodies and use the injected `store` instead:

```csharp
var tasks = (await store.LoadAsync(cancellationToken)).ToList();
await store.SaveAsync(tasks, cancellationToken);
```

`ListCommand` should call `store.LoadAsync` without converting the result to a list.

## Configure the container

Register the store and the commands, then pass the provider to `UseServiceProvider`:

```csharp
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddSingleton<ITodoStore>(new JsonTodoStore(JsonTodoStore.DataPath));
services.AddTransient<ListCommand>();
services.AddTransient<AddCommand>();
services.AddTransient<DoneCommand>();

using var provider = services.BuildServiceProvider();

var app = ConsoleAppBuilder.Create()
    .UseServiceProvider(provider)
    .WithName("todo")
    .ConfigureErrorHandling(errors => errors
        .UseExitCode(TodoExitCode.CommandLineError))
    .ConfigureCommands<TodoExitCode>(commands => commands
        .AddAsyncCommand<ListCommand>("list", "List all tasks")
        .AddAsyncCommand<AddCommand, AddParameters>("add", "Add a task")
        .AddAsyncCommand<DoneCommand, DoneParameters>("done", "Mark a task as done"))
    .Build();
```

The JSON store is a singleton because it is stateless and holds no per-run data. Commands are transient because AnyCLI resolves a fresh command instance for each run.

Registration is only required for commands, interceptors, providers, handlers, and writers that need constructor dependencies. Types with a public parameterless constructor can be created without registration.

## Lifetimes

When the configured provider exposes `IServiceScopeFactory`, AnyCLI creates one dependency injection scope for each `RunAsync` call. Commands, parameter binders, interceptors, help renderers, and error handlers are all resolved from that scope.

This means:

- `AddSingleton` services live for the lifetime of the provider.
- `AddScoped` services are shared within one command run and are disposed when that run completes, including when the command returns an error.
- `AddTransient` services are created for each resolution.
- Each run gets a fresh scope, so scoped state does not leak between commands.
- Async scoped services are disposed asynchronously.

Use scoped services for per-command state such as a unit of work, a transaction, a request context, or a per-run cache. EF Core's `DbContext` is the common example:

```csharp
using Microsoft.EntityFrameworkCore;

services.AddDbContext<TodoDbContext>(options =>
    options.UseSqlite("Data Source=todo.db"));
services.AddScoped<TodoUnitOfWork>();
services.AddTransient<AddCommand>();
```

`AddDbContext` registers `DbContext` as scoped by default. Do not register it as a singleton or transient. If you pass a custom `IServiceProvider` that does not expose `IServiceScopeFactory`, AnyCLI uses the provider directly and does not create scopes. In that case, use singleton or transient services, or create a scope inside the command with your container's API.

When validating the application in tests or during development, enable scope validation so incorrect root-scope resolution fails immediately:

```csharp
using var provider = services.BuildServiceProvider(new ServiceProviderOptions
{
    ValidateScopes = true,
});
```

## Run the app

Behavior is unchanged:

```bash
dotnet run -- add "Write docs" --priority high
dotnet run -- list
```

## Test with a fake store

The app now depends on `ITodoStore`, so tests can replace JSON persistence with an in-memory implementation or a mock.

## Learn more

- [Test a CLI application](../guides/test-an-anycli-application.md)

## See it in action

<video autoplay loop muted playsinline width="775" height="235" poster="../images/recordings/your-first-cli-app/04-dependency-injection.webp" aria-label="Terminal recording showing the todo app running with dependency injection">
  <source src="../images/recordings/your-first-cli-app/04-dependency-injection.webm" type="video/webm">
  <source src="../images/recordings/your-first-cli-app/04-dependency-injection.mp4" type="video/mp4">
</video>

## Next

- [Logging with interceptors](logging-with-interceptors.md)
