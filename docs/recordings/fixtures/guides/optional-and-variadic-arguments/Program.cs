using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Parameters.Arguments;

var app = ConsoleAppBuilder.Create()
    .WithName("demo")
    .ConfigureCommands(commands => commands
        .AddCommand<CopyCommand, CopyParameters>("copy", "Copy a file")
        .AddCommand<TagCommand, TagParameters>("tag", "Tag a task"))
    .Build();

return await app.RunAsync(args);

public sealed partial record CopyParameters
{
    [Argument(0)]
    public required string Source { get; init; }

    [OptionalArgument(1)]
    public string? Destination { get; init; }
}

public sealed class CopyCommand : ICommand<CopyParameters>
{
    public int Execute(CommandContext context, CopyParameters parameters)
    {
        var destination = parameters.Destination ?? "<none>";
        context.Console.Output.WriteLine($"Source: {parameters.Source}");
        context.Console.Output.WriteLine($"Destination: {destination}");
        return 0;
    }
}

public sealed partial record TagParameters
{
    [VariadicArgument(0, MinimumCount = 1)]
    public required string[] Tags { get; init; }
}

public sealed class TagCommand : ICommand<TagParameters>
{
    public int Execute(CommandContext context, TagParameters parameters)
    {
        context.Console.Output.WriteLine($"Tags: {string.Join(", ", parameters.Tags)}");
        return 0;
    }
}
