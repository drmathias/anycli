---
title: Typed enum exit codes in a .NET CLI app
description: Replace raw integer exit codes with strongly typed enums across commands and command-line errors in a .NET CLI application.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Typed exit codes

Scripts and automation rely on predictable process exit codes. At the moment `todo` uses integer exit codes, which is straightforward but becomes difficult to maintain as more commands and statuses are added. In this step, you'll replace them with a shared enum and add a `done` command that marks a task as complete.

## Add the exit code type

Add this enum to the project:

```csharp
public enum TodoExitCode
{
    Success = 0,
    TaskNotFound = 1,
    CommandLineError = 2,
}
```

The enum values are the process exit codes returned by the application.

## Update ListCommand

Change `ListCommand` to use `NoParametersAsyncCommand<TodoExitCode>` and return the enum:

```csharp
public sealed class ListCommand : NoParametersAsyncCommand<TodoExitCode>
{
    public override async Task<TodoExitCode> ExecuteAsync(
        CommandContext context,
        CancellationToken cancellationToken)
    {
        var tasks = await new TodoStore(TodoStore.DataPath).LoadAsync(cancellationToken);

        if (tasks.Count == 0)
        {
            context.Console.Output.WriteLine("No tasks yet.");
            return TodoExitCode.Success;
        }

        foreach (var task in tasks)
        {
            var status = task.IsDone ? "done" : "pending";
            context.Console.Output.WriteLine($"{task.Id}: [{status}] {task.Title}");
        }

        return TodoExitCode.Success;
    }
}
```

## Update AddCommand

Change `AddCommand` to implement `IAsyncCommand<AddParameters, TodoExitCode>` and return `TodoExitCode.Success`:

```csharp
public sealed class AddCommand : IAsyncCommand<AddParameters, TodoExitCode>
{
    public async Task<TodoExitCode> ExecuteAsync(
        CommandContext context,
        AddParameters parameters,
        CancellationToken cancellationToken)
    {
        var store = new TodoStore(TodoStore.DataPath);
        var tasks = (await store.LoadAsync(cancellationToken)).ToList();
        var id = tasks.Count == 0 ? 1 : tasks.Max(task => task.Id) + 1;

        tasks.Add(new TodoItem(id, parameters.Title, parameters.Priority));
        await store.SaveAsync(tasks, cancellationToken);

        context.Console.Output.WriteLine($"Added task {id}: {parameters.Title}");
        return TodoExitCode.Success;
    }
}
```

## Add the done command

Add the parameter type and command for marking a task as complete:

```csharp
public sealed partial record DoneParameters
{
    [Argument(0)]
    public int Id { get; init; }
}

public sealed class DoneCommand : IAsyncCommand<DoneParameters, TodoExitCode>
{
    public async Task<TodoExitCode> ExecuteAsync(
        CommandContext context,
        DoneParameters parameters,
        CancellationToken cancellationToken)
    {
        var store = new TodoStore(TodoStore.DataPath);
        var tasks = (await store.LoadAsync(cancellationToken)).ToList();
        var index = tasks.FindIndex(task => task.Id == parameters.Id);

        if (index < 0)
        {
            context.Console.Error.WriteLine($"Task {parameters.Id} was not found.");
            context.Console.Error.WriteLine("Run 'todo list' to see task IDs.");
            return TodoExitCode.TaskNotFound;
        }

        tasks[index] = tasks[index] with { IsDone = true };
        await store.SaveAsync(tasks, cancellationToken);

        context.Console.Output.WriteLine(
            $"Completed task {parameters.Id}: {tasks[index].Title}");
        return TodoExitCode.Success;
    }
}
```

## Register the commands

Update the app registration to use `ConfigureCommands<TodoExitCode>` and set the command-line error exit code to `CommandLineError`:

```csharp
var app = ConsoleAppBuilder.Create()
    .WithName("todo")
    .ConfigureErrorHandling(errors => errors
        .UseExitCode(TodoExitCode.CommandLineError))
    .ConfigureCommands<TodoExitCode>(commands => commands
        .AddAsyncCommand<ListCommand>("list", "List all tasks")
        .AddAsyncCommand<AddCommand, AddParameters>("add", "Add a task")
        .AddAsyncCommand<DoneCommand, DoneParameters>("done", "Mark a task as done"))
    .Build();
```

`ConfigureCommands<TodoExitCode>` requires every registered command to return that enum. `UseExitCode` maps command-line errors to `CommandLineError`, keeping them distinct from application failures.

## Run the app

Successful commands return `TodoExitCode.Success`, which is exit code `0`:

```bash
dotnet run -- list
dotnet run -- add "Write docs" --priority high
dotnet run -- done 1
```

Marking a task that does not exist returns `TodoExitCode.TaskNotFound`, which is exit code `1`:

```bash
dotnet run -- done 99
```

You now have a persisted todo CLI with typed exit codes, help, and structured error handling with typo suggestions.

## See it in action

<video autoplay loop muted playsinline width="775" height="235" poster="../images/recordings/your-first-cli-app/03-typed-exit-codes.webp" aria-label="Terminal recording showing typed exit codes for done and missing tasks">
  <source src="../images/recordings/your-first-cli-app/03-typed-exit-codes.webm" type="video/webm">
  <source src="../images/recordings/your-first-cli-app/03-typed-exit-codes.mp4" type="video/mp4">
</video>

## Next

- [Dependency injection](dependency-injection.md)
