using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.SpectreConsole;

using Spectre.Console;

using var cancellationTokenSource = new CancellationTokenSource();

Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellationTokenSource.Cancel();
};

var app = ConsoleAppBuilder.Create()
    .WithName("worker")
    .ConfigureCommands(commands => commands
        .AddAsyncCommand<WaitCommand>("wait", "Wait until canceled"))
    .Build();

try
{
    return await app.RunAsync(args, cancellationTokenSource.Token);
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Operation cancelled");
    return 130;
}

public sealed class WaitCommand : NoParametersAsyncCommand
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        CancellationToken cancellationToken)
    {
        var console = context.GetAnsiConsole(WritingTo.Output);

        await console.Status().StartAsync(
            "Waiting for cancellation...",
            async status =>
            {
                status.Spinner(Spinner.Known.Dots);
                await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
            });

        return 0;
    }
}
