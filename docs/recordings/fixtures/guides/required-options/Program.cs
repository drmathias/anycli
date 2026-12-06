using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Parameters.Options;

var app = ConsoleAppBuilder.Create()
    .WithName("deploy")
    .ConfigureCommands(commands => commands
        .AddCommand<DeployCommand, DeployParameters>("deploy", "Deploy the app"))
    .Build();

return await app.RunAsync(args);

public sealed partial record DeployParameters
{
    [RequiredOption("--environment", "-e")]
    public required string Environment { get; init; }
}

public sealed class DeployCommand : ICommand<DeployParameters>
{
    public int Execute(CommandContext context, DeployParameters parameters)
    {
        context.Console.Output.WriteLine($"Deploying to {parameters.Environment}");
        return 0;
    }
}
