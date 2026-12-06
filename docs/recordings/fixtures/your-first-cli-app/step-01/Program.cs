using System.Text.Json;
using System.Text.Json.Serialization;

using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;

var app = ConsoleAppBuilder.Create()
    .WithName("todo")
    .ConfigureCommands(commands => commands
        .AddAsyncCommand<ListCommand>("list", "List all tasks"))
    .Build();

return await app.RunAsync(args);

/// <summary>A persisted task.</summary>
public sealed record TodoItem(int Id, string Title, bool IsDone = false);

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
