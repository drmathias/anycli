using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Help;
using AnyCli.Interceptors;
using AnyCli.Parameters.Arguments;
using AnyCli.Parameters.Options;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Serilog;
using Serilog.Core;
using Serilog.Events;

var levelSwitch = new LoggingLevelSwitch(LogEventLevel.Information);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.ControlledBy(levelSwitch)
    .WriteTo.File(
        "todo.log",
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}")
    .CreateLogger();

var services = new ServiceCollection();
services.AddLogging(logging => logging.AddSerilog(Log.Logger));
services.AddSingleton(levelSwitch);
services.AddSingleton<ITodoStore>(new JsonTodoStore(JsonTodoStore.DataPath));
services.AddTransient<ListCommand>();
services.AddTransient<AddCommand>();
services.AddTransient<DoneCommand>();
services.AddTransient<DataPathCommand>();
services.AddTransient<DataResetCommand>();
services.AddTransient<LogLevelInterceptor>();
services.AddTransient<LoggingInterceptor>();

using var provider = services.BuildServiceProvider();

var app = ConsoleAppBuilder.Create()
    .UseServiceProvider(provider)
    .WithName("todo")
    .AddGlobalOptions<TodoGlobalOptions>()
    .ConfigureErrorHandling(errors => errors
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

try
{
    return await app.RunAsync(args);
}
finally
{
    await Log.CloseAndFlushAsync();
}

public enum TodoPriority
{
    Low,
    Normal,
    High,
}

public enum TodoExitCode
{
    Success = 0,
    TaskNotFound = 1,
    CommandLineError = 2,
}

[GlobalOptions]
public abstract partial record TodoGlobalOptions
{
    [Option("--log-level", "-l")]
    [HelpDescription("Minimum log level")]
    public LogLevel LogLevel { get; init; } = LogLevel.Information;
}

/// <summary>A persisted task.</summary>
public sealed record TodoItem(
    int Id,
    string Title,
    TodoPriority Priority,
    bool IsDone = false);

[JsonSerializable(typeof(List<TodoItem>))]
[JsonSerializable(typeof(IReadOnlyList<TodoItem>))]
internal partial class TodoJsonContext : JsonSerializerContext;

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

    public async Task<IReadOnlyList<TodoItem>> LoadAsync(
        CancellationToken cancellationToken)
    {
        if (!File.Exists(path)) return [];

        var json = await File.ReadAllTextAsync(path, cancellationToken);
        return JsonSerializer.Deserialize(json, TodoJsonContext.Default.ListTodoItem) ?? [];
    }

    public async Task SaveAsync(
        IReadOnlyList<TodoItem> tasks,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null)
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(
            tasks,
            TodoJsonContext.Default.IReadOnlyListTodoItem);
        await File.WriteAllTextAsync(path, json, cancellationToken);
    }
}

public sealed partial record ListParameters : TodoGlobalOptions;

public sealed class ListCommand(ITodoStore store) : IAsyncCommand<ListParameters, TodoExitCode>
{
    public async Task<TodoExitCode> ExecuteAsync(
        CommandContext context,
        ListParameters parameters,
        CancellationToken cancellationToken)
    {
        var tasks = await store.LoadAsync(cancellationToken);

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

public sealed partial record AddParameters : TodoGlobalOptions
{
    [Argument(0)]
    public required string Title { get; init; }

    [Option("--priority", "-p")]
    public TodoPriority Priority { get; init; } = TodoPriority.Normal;
}

public sealed class AddCommand(ITodoStore store) : IAsyncCommand<AddParameters, TodoExitCode>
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

        context.Console.Output.WriteLine($"Added task {id}: {parameters.Title}");
        return TodoExitCode.Success;
    }
}

public sealed partial record DoneParameters : TodoGlobalOptions
{
    [Argument(0)]
    public int Id { get; init; }
}

public sealed class DoneCommand(ITodoStore store) : IAsyncCommand<DoneParameters, TodoExitCode>
{
    public async Task<TodoExitCode> ExecuteAsync(
        CommandContext context,
        DoneParameters parameters,
        CancellationToken cancellationToken)
    {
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

public sealed partial record DataPathParameters : TodoGlobalOptions;

public sealed partial record DataResetParameters : TodoGlobalOptions;

public sealed class DataPathCommand
    : IAsyncCommand<DataPathParameters, TodoExitCode>
{
    public Task<TodoExitCode> ExecuteAsync(
        CommandContext context,
        DataPathParameters parameters,
        CancellationToken cancellationToken)
    {
        context.Console.Output.WriteLine(JsonTodoStore.DataPath);
        return Task.FromResult(TodoExitCode.Success);
    }
}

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

        if (tasks.Count == 0)
        {
            context.Console.Output.WriteLine("No tasks to clear.");
            return TodoExitCode.Success;
        }

        var noun = tasks.Count == 1 ? "task" : "tasks";
        context.Console.Output.WriteLine($"Cleared {tasks.Count} {noun}.");
        return TodoExitCode.Success;
    }
}

public sealed class LogLevelInterceptor(
    LoggingLevelSwitch levelSwitch) : ICommandInterceptor<TodoGlobalOptions>
{
    public Task<int> InterceptAsync(
        CommandInterceptorContext<TodoGlobalOptions> context,
        Func<CancellationToken, Task<int>> next,
        CancellationToken cancellationToken)
    {
        levelSwitch.MinimumLevel = ToSerilogLevel(context.GlobalOptions.LogLevel);
        return next.Invoke(cancellationToken);
    }

    private static LogEventLevel ToSerilogLevel(LogLevel level) =>
        level switch
        {
            LogLevel.Trace => LogEventLevel.Verbose,
            LogLevel.Debug => LogEventLevel.Debug,
            LogLevel.Information => LogEventLevel.Information,
            LogLevel.Warning => LogEventLevel.Warning,
            LogLevel.Error => LogEventLevel.Error,
            LogLevel.Critical => LogEventLevel.Fatal,
            LogLevel.None => LogEventLevel.Fatal,
            _ => LogEventLevel.Information,
        };
}

public sealed class LoggingInterceptor(
    ILogger<LoggingInterceptor> logger) : ICommandInterceptorWithExitCode<TodoExitCode>
{
    public async Task<TodoExitCode> InterceptAsync(
        CommandInterceptorContext context,
        Func<CancellationToken, Task<TodoExitCode>> next,
        CancellationToken cancellationToken)
    {
        logger.LogDebug("Received command '{Command}'", context.RawCommand);

        var stopwatch = Stopwatch.StartNew();
        var exitCode = await next.Invoke(cancellationToken);
        stopwatch.Stop();

        logger.LogInformation(
            "Command '{Command}' took {ElapsedMilliseconds}ms (exit code: {ExitCode})",
            context.RawCommand,
            (int)stopwatch.Elapsed.TotalMilliseconds,
            (int)exitCode);

        return exitCode;
    }
}
