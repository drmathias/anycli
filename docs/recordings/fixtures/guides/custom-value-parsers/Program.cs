using System.Globalization;

using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Parameters.Arguments;
using AnyCli.Parameters.Options;
using AnyCli.Parameters.Parsing;

var app = ConsoleAppBuilder.Create()
    .WithName("content")
    .ConfigureCommands(commands => commands
        .AddCommand<CreateCommand, CreateParameters>("create", "Create content")
        .AddCommand<InspectCommand, InspectParameters>("inspect", "Inspect a ticket"))
    .Build();

return await app.RunAsync(args);

public readonly record struct Slug(string Value) : IParsable<Slug>
{
    public static Slug Parse(string value, IFormatProvider? provider) =>
        TryParse(value, provider, out var result)
            ? result
            : throw new FormatException($"Invalid slug '{value}'.");

    public static bool TryParse(
        string? value,
        IFormatProvider? provider,
        out Slug result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = default;
            return false;
        }

        result = new Slug(value.Trim().ToLowerInvariant().Replace(' ', '-'));
        return true;
    }
}

public sealed partial record CreateParameters
{
    [Argument(0)]
    public required Slug Slug { get; init; }
}

public sealed class CreateCommand : ICommand<CreateParameters>
{
    public int Execute(CommandContext context, CreateParameters parameters)
    {
        context.Console.Output.WriteLine($"Created slug: {parameters.Slug.Value}");
        return 0;
    }
}

public readonly record struct TicketId(int Value);

public sealed class TicketIdParser : IParameterParser<TicketId>
{
    public bool TryParse(
        string value,
        IFormatProvider? provider,
        out TicketId result)
    {
        if (int.TryParse(value, NumberStyles.None, provider, out var id) && id > 0)
        {
            result = new TicketId(id);
            return true;
        }

        result = default;
        return false;
    }
}

public sealed partial record InspectParameters
{
    [Option("--ticket", Parser = typeof(TicketIdParser))]
    public TicketId Ticket { get; init; }
}

public sealed class InspectCommand : ICommand<InspectParameters>
{
    public int Execute(CommandContext context, InspectParameters parameters)
    {
        context.Console.Output.WriteLine($"Ticket: {parameters.Ticket.Value}");
        return 0;
    }
}
