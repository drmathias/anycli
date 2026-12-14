// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Commands.Registration;

internal delegate ValueTask<object?> CommandParameterBinder(
    IServiceProvider? services,
    ParsedCommandParameters parameters,
    CommandOptionValues globalOptionValues,
    CancellationToken cancellationToken);

internal delegate ValueTask<int> CommandExecutor(
    IServiceProvider? services,
    CommandContext context,
    object? parameters,
    CancellationToken cancellationToken);

internal sealed class CommandRegistration(
    CommandParameterBinder? bindParameters,
    CommandExecutor execute,
    IReadOnlyList<ArgumentDefinition> arguments,
    IReadOnlyList<OptionDefinition> options)
{
    public CommandParameterBinder? BindParameters { get; } = bindParameters;

    public CommandExecutor Execute { get; } = execute;

    public IReadOnlyList<ArgumentDefinition> Arguments { get; } = arguments;

    public IReadOnlyList<OptionDefinition> Options { get; } = options;

    public OptionLookup OptionLookup { get; set; } = OptionLookup.Empty;

    public Type? ParametersType { get; init; }
}
