using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Errors;

var app = ConsoleAppBuilder.Create()
    .WithName("demo")
    .ConfigureErrorHandling(errors => errors
        .UseMessageProvider<CustomErrorMessageProvider>()
        .UseWriter<CustomErrorWriter>()
        .UseExitCode(64))
    .ConfigureCommands(commands => commands
        .AddCommand<RunCommand>("run", "Run the app"))
    .Build();

return await app.RunAsync(args);

public sealed class RunCommand : NoParametersCommand
{
    public override int Execute(CommandContext context)
    {
        context.Console.Output.WriteLine("Running.");
        return 0;
    }
}

public sealed class CustomErrorMessageProvider : ICommandErrorMessageProvider
{
    public string GetMessage(CommandErrorContext context) =>
        context.Error switch
        {
            CommandError.UnknownOption error => $"Unknown option: {error.OptionName}",
            _ => "Invalid command-line input.",
        };
}

public sealed class CustomErrorWriter : ICommandErrorWriter
{
    public ValueTask WriteAsync(
        CommandErrorContext context,
        string message,
        CancellationToken cancellationToken)
    {
        context.Console.Error.WriteLine($"error: {message}");
        return ValueTask.CompletedTask;
    }
}
