// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// The source of a command parameter value.
/// </summary>
public enum ParameterSource
{
    /// <summary>
    /// The source is not known.
    /// </summary>
    Unknown,

    /// <summary>
    /// The value came from a positional argument.
    /// </summary>
    Argument,

    /// <summary>
    /// The value came from a command option.
    /// </summary>
    Option,

    /// <summary>
    /// The value came from a global option.
    /// </summary>
    GlobalOption,
}

/// <summary>
/// Represents an error caused by invalid command-line input.
/// </summary>
public abstract record CommandError
{
    /// <summary>
    /// Initializes a copy of the command error.
    /// </summary>
    [Obsolete($"{nameof(CommandError)} is intended to be a closed hierarchy. This will be enforced in a V3 release and therefore it is discouraged to inherit this, to avoid breaking changes. Instead of extending the error pipeline, handle errors directly in commands.")]
    protected CommandError()
    {
    }

    /// <summary>
    /// Initializes a copy of the command error.
    /// </summary>
    /// <param name="original">The original command error.</param>
    [Obsolete($"{nameof(CommandError)} is intended to be a closed hierarchy. This will be enforced in a V3 release and therefore it is discouraged to inherit this, to avoid breaking changes. Instead of extending the error pipeline, handle errors directly in commands.")]
    protected CommandError(CommandError original)
    {
    }
}

/// <summary>
/// No command was specified.
/// </summary>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record NoCommandSpecifiedError : CommandError;
#pragma warning restore CS0618 // Type or member is obsolete

// TODO(v3): remove AvailableCommands and make ValidCandidates the positional parameter
/// <summary>
/// A command was not recognized.
/// </summary>
/// <param name="AttemptedCommandPath">The command path that was attempted.</param>
/// <param name="AvailableCommands">The commands available at the current level.</param>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record UnknownCommandError(
    string AttemptedCommandPath,
    [property: Obsolete("Use ValidCandidates instead.")]
    IReadOnlyList<string> AvailableCommands) : CommandError, ICommandErrorTypo, ICommandErrorCandidateSource
{
    /// <inheritdoc/>
    public string Typo
    {
        get
        {
            var index = AttemptedCommandPath.LastIndexOf(' ');
            return index < 0 ? AttemptedCommandPath : AttemptedCommandPath[(index + 1)..];
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> ValidCandidates { get; } = AvailableCommands;
}
#pragma warning restore CS0618 // Type or member is obsolete

// TODO(v3): remove AvailableCommands and make ValidCandidates the positional parameter
/// <summary>
/// A command was recognized but requires a subcommand.
/// </summary>
/// <param name="CommandPath">The command path that requires a subcommand.</param>
/// <param name="AvailableCommands">The commands available at the current level.</param>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record MissingSubcommandError(
    string CommandPath,
    [property: Obsolete("Use ValidCandidates instead.")]
    IReadOnlyList<string> AvailableCommands) : CommandError, ICommandErrorCandidateSource
{
    /// <inheritdoc/>
    public IReadOnlyList<string> ValidCandidates { get; } = AvailableCommands;
}
#pragma warning restore CS0618 // Type or member is obsolete

/// <summary>
/// An option name was not recognized.
/// </summary>
/// <param name="OptionName">The unrecognized option name.</param>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record UnknownOptionError(string OptionName) : CommandError,
    ICommandErrorTypo,
    ICommandErrorCandidateSource
{
    // TODO(v3): promote ValidCandidates to the primary constructor
    /// <summary>
    /// Gets the option names that would have been accepted.
    /// </summary>
    public IReadOnlyList<string> ValidCandidates { get; init; } = [];

    /// <inheritdoc/>
    public string Typo => OptionName;
}
#pragma warning restore CS0618 // Type or member is obsolete

/// <summary>
/// An option token was malformed.
/// </summary>
/// <param name="Token">The malformed option token.</param>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record MalformedOptionError(string Token) : CommandError,
    ICommandErrorTypo,
    ICommandErrorCandidateSource
{
    // TODO(v3): promote ValidCandidates to the primary constructor
    /// <inheritdoc/>
    public IReadOnlyList<string> ValidCandidates { get; init; } = [];

    /// <inheritdoc/>
    public string Typo => Token;
}
#pragma warning restore CS0618 // Type or member is obsolete

/// <summary>
/// A value-taking option was used in a short-option cluster.
/// </summary>
/// <param name="OptionName">The option name.</param>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record OptionRequiresSeparateValueError(string OptionName) : CommandError;
#pragma warning restore CS0618 // Type or member is obsolete

/// <summary>
/// An option that requires a value was supplied without one.
/// </summary>
/// <param name="OptionName">The option name.</param>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record MissingOptionValueError(string OptionName) : CommandError;
#pragma warning restore CS0618 // Type or member is obsolete

/// <summary>
/// A scalar option was specified more than once.
/// </summary>
/// <param name="OptionName">The option name.</param>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record RepeatedOptionError(string OptionName) : CommandError;
#pragma warning restore CS0618 // Type or member is obsolete

/// <summary>
/// A required option was not supplied.
/// </summary>
/// <param name="OptionName">The option name.</param>
/// <param name="IsGlobal">Whether the option is a global option.</param>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record MissingRequiredOptionError(
    string OptionName,
    bool IsGlobal) : CommandError;
#pragma warning restore CS0618 // Type or member is obsolete

/// <summary>
/// A required positional argument was not supplied.
/// </summary>
/// <param name="ArgumentName">The argument name.</param>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record MissingRequiredArgumentError(string ArgumentName) : CommandError;
#pragma warning restore CS0618 // Type or member is obsolete

/// <summary>
/// A positional value could not be assigned to any argument.
/// </summary>
/// <param name="Value">The unexpected value.</param>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record UnexpectedArgumentError(string Value) : CommandError;
#pragma warning restore CS0618 // Type or member is obsolete

/// <summary>
/// A variadic argument received fewer values than its minimum.
/// </summary>
/// <param name="ArgumentName">The argument name.</param>
/// <param name="Minimum">The minimum number of values.</param>
/// <param name="Actual">The actual number of supplied values.</param>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record TooFewVariadicValuesError(
    string ArgumentName,
    int Minimum,
    int Actual) : CommandError;
#pragma warning restore CS0618 // Type or member is obsolete

/// <summary>
/// A variadic argument received more values than its maximum.
/// </summary>
/// <param name="ArgumentName">The argument name.</param>
/// <param name="Maximum">The maximum number of values.</param>
/// <param name="Actual">The actual number of supplied values.</param>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record TooManyVariadicValuesError(
    string ArgumentName,
    int Maximum,
    int Actual) : CommandError;
#pragma warning restore CS0618 // Type or member is obsolete

/// <summary>
/// A parameter value could not be converted to its declared type.
/// </summary>
/// <param name="ParameterName">The parameter name.</param>
/// <param name="Value">The invalid value.</param>
/// <param name="TargetType">The expected type.</param>
/// <param name="Source">The source of the value.</param>
#pragma warning disable CS0618 // Type or member is obsolete
public sealed record InvalidParameterValueError(
    string ParameterName,
    string Value,
    Type TargetType,
    ParameterSource Source = ParameterSource.Unknown) : CommandError;
#pragma warning restore CS0618 // Type or member is obsolete
