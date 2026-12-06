using System.Globalization;

using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Localization;

var language = Environment.GetEnvironmentVariable("TODO_LANG");
var culture = string.IsNullOrWhiteSpace(language)
    ? CultureInfo.CurrentUICulture
    : CultureInfo.GetCultureInfo(language);

var app = ConsoleAppBuilder.Create()
    .WithName("tasks")
    .ConfigureLocalization(LocalizationOptions.FromCulture(culture))
    .ConfigureCommands(commands => commands
        .AddCommand<ListCommand>("list", "List all tasks"))
    .Build();

return await app.RunAsync(args);

public sealed class ListCommand : NoParametersCommand
{
    public override int Execute(CommandContext context)
    {
        context.Console.Output.WriteLine("No tasks yet.");
        return 0;
    }
}
