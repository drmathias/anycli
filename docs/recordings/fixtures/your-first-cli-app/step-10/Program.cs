using System.Diagnostics;
using System.Globalization;
using System.Resources;
using System.Text.Json;
using System.Text.Json.Serialization;

using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Help;
using AnyCli.Interceptors;
using AnyCli.Localization;
using AnyCli.Parameters.Arguments;
using AnyCli.Parameters.Options;
using AnyCli.SpectreConsole;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Serilog;
using Serilog.Core;
using Serilog.Events;

using Spectre.Console;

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

var language = Environment.GetEnvironmentVariable("TODO_LANG");
var culture = string.IsNullOrWhiteSpace(language)
    ? CultureInfo.CurrentUICulture
    : CultureInfo.GetCultureInfo(language);

var localization = LocalizationOptions.FromCulture(culture);
TodoText.Configure(localization);

var app = ConsoleAppBuilder.Create()
    .UseServiceProvider(provider)
    .WithName("todo")
    .WithVersion("1.0.0")
    .AddGlobalOptions<TodoGlobalOptions>()
    .ConfigureLocalization(localization)
    .ConfigureHelp(help => help
        .UseLocalizedTextResources(
            new ResourceManager(
                "TodoCli.HelpDescriptions",
                typeof(JsonTodoStore).Assembly))
        .UseSpectreHelpRenderer())
    .ConfigureErrorHandling(errors => errors
        .UseSpectreErrorWriter()
        .UseExitCode(TodoExitCode.CommandLineError))
    .ConfigureCommands<TodoExitCode>(commands => commands
        .AddAsyncCommand<ListCommand, ListParameters>(
            "list", HelpText.FromResource("ListDescription"))
        .AddAsyncCommand<AddCommand, AddParameters>(
            "add", HelpText.FromResource("AddDescription"))
        .AddAsyncCommand<DoneCommand, DoneParameters>(
            "done", HelpText.FromResource("DoneDescription"))
        .AddGroup("data", HelpText.FromResource("DataDescription"), data => data
            .AddAsyncCommand<DataPathCommand, DataPathParameters>(
                "path", HelpText.FromResource("DataPathDescription"))
            .AddAsyncCommand<DataResetCommand, DataResetParameters>(
                "reset", HelpText.FromResource("DataResetDescription"))))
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
    [HelpDescription("Minimum log level", ResourceKey = "LogLevelDescription")]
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
            output.MarkupLineInterpolated(
                $"[yellow]{TodoText.Get("NoTasksYet")}[/]");
            output.MarkupLineInterpolated(
                $"[grey]{TodoText.Get("AddFirstTaskHint")}[/]");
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
            $"[grey]{TodoText.Format("TasksSummary", tasks.Count, done, pending)}[/]");
        return TodoExitCode.Success;
    }
}

public sealed partial record AddParameters : TodoGlobalOptions
{
    [Argument(0)]
    [HelpDescription("Task title", ResourceKey = "TitleDescription")]
    public required string Title { get; init; }

    [Option("--priority", "-p")]
    [HelpDescription("Task priority", ResourceKey = "PriorityDescription")]
    public TodoPriority Priority { get; init; } = TodoPriority.Normal;
}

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

        var message = TodoText.Format(
            "TaskAdded",
            id,
            Markup.Escape(parameters.Title),
            parameters.Priority.ToString().ToLowerInvariant());

        context.GetAnsiConsole(WritingTo.Output)
            .MarkupLineInterpolated($"[green]{message}[/]");
        return TodoExitCode.Success;
    }
}

public sealed partial record DoneParameters : TodoGlobalOptions
{
    [Argument(0)]
    public int Id { get; init; }
}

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
                $"[red]{TodoText.Format("TaskNotFound", parameters.Id)}[/]");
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

public static class TodoText
{
    private static readonly ResourceManager Resources = new(
        "TodoCli.HelpDescriptions",
        typeof(TodoItem).Assembly);

    private static LocalizationOptions _localization = LocalizationOptions.Default;

    public static void Configure(LocalizationOptions localization) =>
        _localization = localization;

    public static string Get(string key) =>
        Resources.GetString(key, _localization.GetUICulture()) ?? key;

    public static string Format(string key, params object?[] args) =>
        string.Format(_localization.GetFormatCulture(), Get(key), args);
}
