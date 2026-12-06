using System.Text.Json;
using System.Text.Json.Serialization;

using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Parameters.Arguments;
using AnyCli.Parameters.Options;

var app = ConsoleAppBuilder.Create()
    .WithName("todo")
    .ConfigureCommands(commands => commands
        .AddAsyncCommand<ListCommand>("list", "List all tasks")
        .AddAsyncCommand<AddCommand, AddParameters>("add", "Add a task"))
    .Build();

return await app.RunAsync(args);

public enum TodoPriority
{
    Low,
    Normal,
    High,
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

/// <summary>Reads tasks from a JSON file.</summary>
public sealed class TodoStore(string path)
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

public sealed class ListCommand : NoParametersAsyncCommand
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        CancellationToken cancellationToken)
    {
        var tasks = await new TodoStore(TodoStore.DataPath).LoadAsync(cancellationToken);

        if (tasks.Count == 0)
        {
            context.Console.Output.WriteLine("No tasks yet.");
            return 0;
        }

        foreach (var task in tasks)
        {
            var status = task.IsDone ? "done" : "pending";
            context.Console.Output.WriteLine($"{task.Id}: [{status}] {task.Title}");
        }

        return 0;
    }
}

public sealed partial record AddParameters
{
    [Argument(0)]
    public required string Title { get; init; }

    [Option("--priority", "-p")]
    public TodoPriority Priority { get; init; } = TodoPriority.Normal;
}

public sealed class AddCommand : IAsyncCommand<AddParameters>
{
    public async Task<int> ExecuteAsync(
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
        return 0;
    }
}
