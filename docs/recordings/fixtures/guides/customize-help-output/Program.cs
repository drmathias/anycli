using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Help;

var app = ConsoleAppBuilder.Create()
    .WithName("hello")
    .ConfigureHelp(help => help
        .UseRenderer<CustomHelpRenderer>())
    .ConfigureCommands(commands => commands
        .AddCommand<GreetCommand>("greet", "Greet the user"))
    .Build();

return await app.RunAsync(args);

public sealed class GreetCommand : NoParametersCommand
{
    public override int Execute(CommandContext context)
    {
        context.Console.Output.WriteLine("Hello!");
        return 0;
    }
}

public sealed class CustomHelpRenderer : IHelpRenderer
{
    public ValueTask WriteRootHelpAsync(
        RootHelpContext context,
        CancellationToken cancellationToken)
    {
        context.Console.Output.WriteLine($"{context.Application.AppName} commands:");
        foreach (var command in context.Application.Commands)
        {
            context.Console.Output.WriteLine($"  {command.Name}  {command.Description.Text}");
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask WriteCommandHelpAsync(
        CommandHelpContext context,
        CancellationToken cancellationToken)
    {
        context.Console.Output.WriteLine($"Command: {context.Command.Name}");
        context.Console.Output.WriteLine($"  {context.Command.Description.Text}");
        return ValueTask.CompletedTask;
    }
}
