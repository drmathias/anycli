using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Parameters.Arguments;
using AnyCli.Parameters.Options;

var app = ConsoleAppBuilder.Create()
    .WithName("tasks")
    .ConfigureCommands(commands => commands
        .AddCommand<AddCommand, AddParameters>("add", "Add a task")
        .AddCommand<RenameCommand, RenameParameters>("rename", "Rename a task"))
    .Build();

return await app.RunAsync(args);

public sealed partial record AddParameters
{
    [Argument(0)]
    public required string Title { get; init; }

    [Option("--tag", "-t")]
    public string[] Tags { get; init; } = [];
}

public sealed class AddCommand : ICommand<AddParameters>
{
    public int Execute(CommandContext context, AddParameters parameters)
    {
        var tags = parameters.Tags.Length == 0
            ? "<none>"
            : string.Join(", ", parameters.Tags);
        context.Console.Output.WriteLine($"Task: {parameters.Title}");
        context.Console.Output.WriteLine($"Tags: {tags}");
        return 0;
    }
}

public sealed partial record RenameParameters
{
    [Option("--name")]
    public string Name { get; init; } = "";
}

public sealed class RenameCommand : ICommand<RenameParameters>
{
    public int Execute(CommandContext context, RenameParameters parameters)
    {
        context.Console.Output.WriteLine($"Renamed to: {parameters.Name}");
        return 0;
    }
}
