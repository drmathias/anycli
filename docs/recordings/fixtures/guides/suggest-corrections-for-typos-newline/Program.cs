using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Errors;
using AnyCli.Parameters.Options;
using AnyCli.SpectreConsole;

var app = ConsoleAppBuilder.Create()
    .WithName("todo")
    .ConfigureErrorHandling(errors => errors
        .UseMessageProvider<NewLineSuggestionMessageProvider>()
        .UseSpectreErrorWriter())
    .ConfigureCommands(commands => commands
        .AddGroup("remote", "Manage remotes", remote => remote
            .AddCommand<AddRemoteCommand>("add", "Add a remote"))
        .AddCommand<ListCommand, ListParameters>("list", "List tasks"))
    .Build();

return await app.RunAsync(args);

public sealed class NewLineSuggestionMessageProvider : LocalizedCommandErrorMessageProvider
{
    protected override string SuggestionSeparator => Environment.NewLine;
}

public sealed partial record ListParameters
{
    [Option("--verbose", "-v")]
    public bool Verbose { get; init; }
}

public sealed class ListCommand : ICommand<ListParameters>
{
    public int Execute(CommandContext context, ListParameters parameters)
    {
        context.Console.Output.WriteLine("Listed tasks.");
        return 0;
    }
}

public sealed class AddRemoteCommand : NoParametersCommand
{
    public override int Execute(CommandContext context)
    {
        context.Console.Output.WriteLine("Added remote.");
        return 0;
    }
}
