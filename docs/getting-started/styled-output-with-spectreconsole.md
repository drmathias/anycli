---
title: Styled output with Spectre.Console and AOT
description: Render Spectre.Console tables, markup, styled help, and colored errors in a Native AOT-compatible .NET CLI app using AnyCli.SpectreConsole.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Styled output with Spectre.Console

Currently `todo` prints all output as plain text. In this step, you'll render the task list as a Spectre.Console table and use Spectre styling for help and command-line errors.

## Add the package

Add the AnyCLI Spectre.Console adapter:

```bash
dotnet add package AnyCli.SpectreConsole
```

## Add the usings

Add these usings to `Program.cs`:

```csharp
using AnyCli.SpectreConsole;
using Spectre.Console;
```

## Render the task list as a table

Replace `ListCommand` with this version:

```csharp
public sealed class ListCommand(ITodoStore store)
    : IAsyncCommand<ListParameters, TodoExitCode>
{
    public async Task<TodoExitCode> ExecuteAsync(
        CommandContext context,
        ListParameters parameters,
        CancellationToken cancellationToken)
    {
        var tasks = await store.LoadAsync(cancellationToken);
        var output = context.GetAnsiConsole(WritingTo.Output);

        if (tasks.Count == 0)
        {
            output.MarkupLine("[yellow]No tasks yet.[/]");
            output.MarkupLine("[grey]Add one with: todo add \"Write docs\"[/]");
            return TodoExitCode.Success;
        }

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("ID")
            .AddColumn("Status")
            .AddColumn("Priority")
            .AddColumn("Title");

        foreach (var task in tasks)
        {
            table.AddRow(
                $"[grey]{task.Id}[/]",
                task.IsDone ? "[green]Done[/]" : "[yellow]Pending[/]",
                task.Priority switch
                {
                    TodoPriority.High => "[red]High[/]",
                    TodoPriority.Low => "[grey]Low[/]",
                    _ => "Normal",
                },
                Markup.Escape(task.Title));
        }

        output.Write(table);

        var done = tasks.Count(task => task.IsDone);
        var pending = tasks.Count - done;

        output.MarkupLineInterpolated(
            $"[grey]{tasks.Count} tasks · {done} done · {pending} pending[/]");
        return TodoExitCode.Success;
    }
}
```

`context.GetAnsiConsole(WritingTo.Output)` returns a Spectre console that writes to standard output. IDs are grey, statuses and priorities use their own colors, and the summary line sits below the table. `Markup.Escape` keeps task titles from being interpreted as Spectre markup.

## Update the add output

Replace `AddCommand` with this version:

```csharp
public sealed class AddCommand(ITodoStore store)
    : IAsyncCommand<AddParameters, TodoExitCode>
{
    public async Task<TodoExitCode> ExecuteAsync(
        CommandContext context,
        AddParameters parameters,
        CancellationToken cancellationToken)
    {
        var tasks = (await store.LoadAsync(cancellationToken)).ToList();
        var id = tasks.Count == 0 ? 1 : tasks.Max(task => task.Id) + 1;

        tasks.Add(new TodoItem(id, parameters.Title, parameters.Priority));
        await store.SaveAsync(tasks, cancellationToken);

        context.GetAnsiConsole(WritingTo.Output).MarkupLineInterpolated(
            $"[green]Added task [bold]{id}[/]: {Markup.Escape(parameters.Title)} ({parameters.Priority.ToString().ToLowerInvariant()})[/]");
        return TodoExitCode.Success;
    }
}
```

Successful changes are fully green, task IDs are bold, and only secondary hints use grey.

## Style the remaining commands

Update `DoneCommand` so success and error output use separate Spectre consoles:

```csharp
public sealed class DoneCommand(ITodoStore store)
    : IAsyncCommand<DoneParameters, TodoExitCode>
{
    public async Task<TodoExitCode> ExecuteAsync(
        CommandContext context,
        DoneParameters parameters,
        CancellationToken cancellationToken)
    {
        var tasks = (await store.LoadAsync(cancellationToken)).ToList();
        var index = tasks.FindIndex(task => task.Id == parameters.Id);
        var output = context.GetAnsiConsole(WritingTo.Output);
        var error = context.GetAnsiConsole(WritingTo.Error);

        if (index < 0)
        {
            error.MarkupLineInterpolated(
                $"[red]Task {parameters.Id} was not found.[/]");
            error.MarkupLine("[grey]Run 'todo list' to see task IDs.[/]");
            return TodoExitCode.TaskNotFound;
        }

        tasks[index] = tasks[index] with { IsDone = true };
        await store.SaveAsync(tasks, cancellationToken);

        output.MarkupLineInterpolated(
            $"[green]Completed task [bold]{parameters.Id}[/]: {Markup.Escape(tasks[index].Title)}[/]");
        return TodoExitCode.Success;
    }
}
```

Update `DataResetCommand` to use the styled output console:

```csharp
public sealed class DataResetCommand(ITodoStore store)
    : IAsyncCommand<DataResetParameters, TodoExitCode>
{
    public async Task<TodoExitCode> ExecuteAsync(
        CommandContext context,
        DataResetParameters parameters,
        CancellationToken cancellationToken)
    {
        var tasks = await store.LoadAsync(cancellationToken);
        await store.SaveAsync([], cancellationToken);
        var output = context.GetAnsiConsole(WritingTo.Output);

        if (tasks.Count == 0)
        {
            output.MarkupLine("[yellow]No tasks to clear.[/]");
            return TodoExitCode.Success;
        }

        var noun = tasks.Count == 1 ? "task" : "tasks";
        output.MarkupLineInterpolated(
            $"[green]Cleared [bold]{tasks.Count}[/] {noun}.[/]");
        return TodoExitCode.Success;
    }
}
```

`DataPathCommand` stays plain because a filesystem path should be printed literally.

## Use Spectre help and errors

Configure the default Spectre help renderer and the Spectre error writer together:

```csharp
var app = ConsoleAppBuilder.Create()
    .UseServiceProvider(provider)
    .WithName("todo")
    .AddGlobalOptions<TodoGlobalOptions>()
    .ConfigureHelp(help => help
        .UseSpectreHelpRenderer())
    .ConfigureErrorHandling(errors => errors
        .UseSpectreErrorWriter()
        .UseExitCode(TodoExitCode.CommandLineError))
    .ConfigureCommands<TodoExitCode>(commands => commands
        .AddAsyncCommand<ListCommand, ListParameters>("list", "List all tasks")
        .AddAsyncCommand<AddCommand, AddParameters>("add", "Add a task")
        .AddAsyncCommand<DoneCommand, DoneParameters>("done", "Mark a task as done")
        .AddGroup("data", "Manage task data", data => data
            .AddAsyncCommand<DataPathCommand, DataPathParameters>(
                "path", "Show the task data path")
            .AddAsyncCommand<DataResetCommand, DataResetParameters>(
                "reset", "Clear all tasks")))
    .AddInterceptor<LogLevelInterceptor>()
    .AddInterceptor<LoggingInterceptor>()
    .Build();
```

AnyCLI's own command-line errors, such as an unknown option, are now written through the Spectre error writer.

## Run the app

Add a couple of tasks if you have not already done so:

```bash
dotnet run -- add "Write docs" --priority high
dotnet run -- add "Review PR" --priority normal
```

List the tasks:

```bash
dotnet run -- list
```

![todo task list rendered as a Spectre.Console table](../images/todo-list-table.webp)

Command-line errors are styled too:

```bash
dotnet run -- add "Write docs" --unknown
```

![todo command-line error rendered with Spectre.Console styling](../images/todo-error.webp)

## Learn more

- [Spectre.Console adapter reference](../reference/spectre-console-adapter.md)
- [Test a CLI application that uses the Spectre.Console adapter](../guides/test-an-anycli-spectreconsole-application.md)

## See it in action

<video autoplay loop muted playsinline width="775" height="235" poster="../images/recordings/your-first-cli-app/08-styled-output.webp" aria-label="Terminal recording showing styled table and error output">
  <source src="../images/recordings/your-first-cli-app/08-styled-output.webm" type="video/webm">
  <source src="../images/recordings/your-first-cli-app/08-styled-output.mp4" type="video/mp4">
</video>

## Next

- [Localize the app](localize-the-app.md)
