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
#if NET11_0_OR_GREATER
public closed class CommandError
#else
public abstract class CommandError
#endif
{
    private CommandError()
    {
    }

    /// <summary>
    /// No command was specified.
    /// </summary>
    public sealed class NoCommandSpecified : CommandError;

    // TODO(v3): remove AvailableCommands and make ValidCandidates the positional parameter
    /// <summary>
    /// A command was not recognized.
    /// </summary>
    /// <param name="attemptedCommandPath">The command path that was attempted.</param>
    /// <param name="availableCommands">The commands available at the current level.</param>
    public sealed class UnknownCommand(
        string attemptedCommandPath,
        IReadOnlyList<string> availableCommands) : CommandError, ICommandErrorTypo, ICommandErrorCandidateSource
    {
        /// <summary>
        /// Gets the command path that was attempted.
        /// </summary>
        public string AttemptedCommandPath { get; } = attemptedCommandPath;

        /// <summary>
        /// Gets the commands available at the current level.
        /// </summary>
        [Obsolete("Use ValidCandidates instead.")]
        public IReadOnlyList<string> AvailableCommands { get; } = availableCommands;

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
        public IReadOnlyList<string> ValidCandidates { get; } = availableCommands;
    }

    // TODO(v3): remove AvailableCommands and make ValidCandidates the positional parameter
    /// <summary>
    /// A command was recognized but requires a subcommand.
    /// </summary>
    /// <param name="commandPath">The command path that requires a subcommand.</param>
    /// <param name="availableCommands">The commands available at the current level.</param>
    public sealed class MissingSubcommand(
        string commandPath,
        IReadOnlyList<string> availableCommands) : CommandError, ICommandErrorCandidateSource
    {
        /// <summary>
        /// Gets the command path that requires a subcommand.
        /// </summary>
        public string CommandPath { get; } = commandPath;

        /// <summary>
        /// Gets the commands available at the current level.
        /// </summary>
        [Obsolete("Use ValidCandidates instead.")]
        public IReadOnlyList<string> AvailableCommands { get; } = availableCommands;

        /// <inheritdoc/>
        public IReadOnlyList<string> ValidCandidates { get; } = availableCommands;
    }

    /// <summary>
    /// An option name was not recognized.
    /// </summary>
    /// <param name="optionName">The unrecognized option name.</param>
    public sealed class UnknownOption(string optionName) : CommandError,
        ICommandErrorTypo,
        ICommandErrorCandidateSource
    {
        /// <summary>
        /// Gets the unrecognized option name.
        /// </summary>
        public string OptionName { get; } = optionName;

        // TODO(v3): promote ValidCandidates to the primary constructor
        /// <summary>
        /// Gets the option names that would have been accepted.
        /// </summary>
        public IReadOnlyList<string> ValidCandidates { get; init; } = [];

        /// <inheritdoc/>
        public string Typo => OptionName;
    }

    /// <summary>
    /// An option token was malformed.
    /// </summary>
    /// <param name="token">The malformed option token.</param>
    public sealed class MalformedOption(string token) : CommandError,
        ICommandErrorTypo,
        ICommandErrorCandidateSource
    {
        /// <summary>
        /// Gets the malformed option token.
        /// </summary>
        public string Token { get; } = token;

        // TODO(v3): promote ValidCandidates to the primary constructor
        /// <inheritdoc/>
        public IReadOnlyList<string> ValidCandidates { get; init; } = [];

        /// <inheritdoc/>
        public string Typo => Token;
    }

    /// <summary>
    /// A value-taking option was used in a short-option cluster.
    /// </summary>
    /// <param name="optionName">The option name.</param>
    public sealed class OptionRequiresSeparateValue(string optionName) : CommandError
    {
        /// <summary>
        /// Gets the option name.
        /// </summary>
        public string OptionName { get; } = optionName;
    }

    /// <summary>
    /// An option that requires a value was supplied without one.
    /// </summary>
    /// <param name="optionName">The option name.</param>
    public sealed class MissingOptionValue(string optionName) : CommandError
    {
        /// <summary>
        /// Gets the option name.
        /// </summary>
        public string OptionName { get; } = optionName;
    }

    /// <summary>
    /// A scalar option was specified more than once.
    /// </summary>
    /// <param name="optionName">The option name.</param>
    public sealed class RepeatedOption(string optionName) : CommandError
    {
        /// <summary>
        /// Gets the option name.
        /// </summary>
        public string OptionName { get; } = optionName;
    }

    /// <summary>
    /// A required option was not supplied.
    /// </summary>
    /// <param name="optionName">The option name.</param>
    /// <param name="isGlobal">Whether the option is a global option.</param>
    public sealed class MissingRequiredOption(
        string optionName,
        bool isGlobal) : CommandError
    {
        /// <summary>
        /// Gets the option name.
        /// </summary>
        public string OptionName { get; } = optionName;

        /// <summary>
        /// Gets a value indicating whether the option is a global option.
        /// </summary>
        public bool IsGlobal { get; } = isGlobal;
    }

    /// <summary>
    /// A required positional argument was not supplied.
    /// </summary>
    /// <param name="argumentName">The argument name.</param>
    public sealed class MissingRequiredArgument(string argumentName) : CommandError
    {
        /// <summary>
        /// Gets the argument name.
        /// </summary>
        public string ArgumentName { get; } = argumentName;
    }

    /// <summary>
    /// A positional value could not be assigned to any argument.
    /// </summary>
    /// <param name="value">The unexpected value.</param>
    public sealed class UnexpectedArgument(string value) : CommandError
    {
        /// <summary>
        /// Gets the unexpected value.
        /// </summary>
        public string Value { get; } = value;
    }

    /// <summary>
    /// A variadic argument received fewer values than its minimum.
    /// </summary>
    /// <param name="argumentName">The argument name.</param>
    /// <param name="minimum">The minimum number of values.</param>
    /// <param name="actual">The number of values received.</param>
    public sealed class TooFewVariadicValues(
        string argumentName,
        int minimum,
        int actual) : CommandError
    {
        /// <summary>
        /// Gets the argument name.
        /// </summary>
        public string ArgumentName { get; } = argumentName;

        /// <summary>
        /// Gets the minimum number of values.
        /// </summary>
        public int Minimum { get; } = minimum;

        /// <summary>
        /// Gets the number of values received.
        /// </summary>
        public int Actual { get; } = actual;
    }

    /// <summary>
    /// A variadic argument received more values than its maximum.
    /// </summary>
    /// <param name="argumentName">The argument name.</param>
    /// <param name="maximum">The maximum number of values.</param>
    /// <param name="actual">The number of values received.</param>
    public sealed class TooManyVariadicValues(
        string argumentName,
        int maximum,
        int actual) : CommandError
    {
        /// <summary>
        /// Gets the argument name.
        /// </summary>
        public string ArgumentName { get; } = argumentName;

        /// <summary>
        /// Gets the maximum number of values.
        /// </summary>
        public int Maximum { get; } = maximum;

        /// <summary>
        /// Gets the number of values received.
        /// </summary>
        public int Actual { get; } = actual;
    }

    /// <summary>
    /// A parameter value could not be converted to its declared type.
    /// </summary>
    /// <param name="parameterName">The parameter name.</param>
    /// <param name="value">The invalid value.</param>
    /// <param name="targetType">The expected type.</param>
    /// <param name="source">The source of the value.</param>
    public sealed class InvalidParameterValue(
        string parameterName,
        string value,
        Type targetType,
        ParameterSource source = ParameterSource.Unknown) : CommandError
    {
        /// <summary>
        /// Gets the parameter name.
        /// </summary>
        public string ParameterName { get; } = parameterName;

        /// <summary>
        /// Gets the invalid value.
        /// </summary>
        public string Value { get; } = value;

        /// <summary>
        /// Gets the expected type.
        /// </summary>
        public Type TargetType { get; } = targetType;

        /// <summary>
        /// Gets the source of the value.
        /// </summary>
        public ParameterSource Source { get; } = source;
    }
}
