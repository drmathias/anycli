using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Parameters.Arguments;
using AnyCli.Parameters.Options;

var app = ConsoleAppBuilder.Create()
    .WithName("tasks")
    .ConfigureCommands(commands => commands
        .AddCommand<ShowCommand, ShowParameters>("show", "Show task options"))
    .Build();

return await app.RunAsync(args);

public sealed partial record ShowParameters
{
    [OptionalArgument(0)]
    public string? Name { get; init; }

    [Option("--status")]
    public string Status { get; init; } = "open";

    [Option("--count")]
    public int Count { get; init; } = 10;
}

public sealed class ShowCommand : ICommand<ShowParameters>
{
    public int Execute(CommandContext context, ShowParameters parameters)
    {
        context.Console.Output.WriteLine($"Name: {parameters.Name ?? "<none>"}");
        context.Console.Output.WriteLine($"Status: {parameters.Status}");
        context.Console.Output.WriteLine($"Count: {parameters.Count}");
        return 0;
    }
}
