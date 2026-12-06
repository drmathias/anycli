using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Interceptors;
using AnyCli.Parameters.Arguments;

var app = ConsoleAppBuilder.Create()
    .WithName("tasks")
    .ConfigureCommands(commands => commands
        .AddCommand<AddCommand, AddParameters>("add", "Add a task"))
    .AddInterceptor<AuditInterceptor>()
    .Build();

return await app.RunAsync(args);

public sealed partial record AddParameters
{
    [Argument(0)]
    public required string Title { get; init; }
}

public sealed class AddCommand : ICommand<AddParameters>
{
    public int Execute(CommandContext context, AddParameters parameters)
    {
        context.Console.Output.WriteLine($"Added: {parameters.Title}");
        return 0;
    }
}

public sealed class AuditInterceptor : ICommandInterceptor
{
    public async Task<int> InterceptAsync(
        CommandInterceptorContext context,
        Func<CancellationToken, Task<int>> next,
        CancellationToken cancellationToken)
    {
        context.Console.Output.WriteLine($"Before: {context.Name}");
        var exitCode = await next(cancellationToken);
        context.Console.Output.WriteLine($"After: {context.Name} ({exitCode})");
        return exitCode;
    }
}
