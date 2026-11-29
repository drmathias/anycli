// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Commands.Registration;

internal interface IGlobalOptionsDefinition
{
    CommandContext CreateContext(
        IReadOnlyList<string> commandPath,
        IConsole console,
        object globalOptions,
        ApplicationInfo application);

    CommandInterceptorContext CreateInterceptorContext(
        CommandContext context,
        string rawCommand,
        IReadOnlyDictionary<string, ParsedValue> parsedArguments,
        IReadOnlyDictionary<string, ParsedValue> parsedOptions);
}

internal sealed class GlobalOptionsDefinition<TGlobalOptions> : IGlobalOptionsDefinition
    where TGlobalOptions : class, IGlobalOptions<TGlobalOptions>
{
    public CommandContext CreateContext(
        IReadOnlyList<string> commandPath,
        IConsole console,
        object globalOptions,
        ApplicationInfo application) =>
        new CommandContext<TGlobalOptions>(
            commandPath,
            console,
            (TGlobalOptions)globalOptions,
            application);

    public CommandInterceptorContext CreateInterceptorContext(
        CommandContext context,
        string rawCommand,
        IReadOnlyDictionary<string, ParsedValue> parsedArguments,
        IReadOnlyDictionary<string, ParsedValue> parsedOptions) =>
        new CommandInterceptorContext<TGlobalOptions>(
            (CommandContext<TGlobalOptions>)context,
            rawCommand,
            parsedArguments,
            parsedOptions);
}
