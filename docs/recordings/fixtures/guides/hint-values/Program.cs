using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Help;
using AnyCli.Parameters.Arguments;
using AnyCli.Parameters.Options;

var app = ConsoleAppBuilder.Create()
    .WithName("report")
    .ConfigureCommands(commands => commands
        .AddCommand<RenderCommand, RenderParameters>("render", "Render a report"))
    .Build();

return await app.RunAsync(args);

public sealed partial record RenderParameters
{
    [Argument(0)]
    [HelpDescription("Target environment")]
    [HintValues("dev", "staging", "prod")]
    public string Environment { get; init; } = "dev";

    [Option("--format")]
    [HelpDescription("Format")]
    public OutputFormat Format { get; init; } = OutputFormat.PlainText;

    [Option("--color")]
    [HelpDescription("Output color")]
    [HintValues("auto", "always", "never", IsExhaustive = true)]
    public string Color { get; init; } = "auto";
}

public enum OutputFormat
{
    PlainText,
    JsonLines,
}

public sealed class RenderCommand : ICommand<RenderParameters>
{
    public int Execute(CommandContext context, RenderParameters parameters)
    {
        context.Console.Output.WriteLine($"Environment: {parameters.Environment}");
        context.Console.Output.WriteLine($"Format: {parameters.Format}");
        context.Console.Output.WriteLine($"Color: {parameters.Color}");
        return 0;
    }
}
