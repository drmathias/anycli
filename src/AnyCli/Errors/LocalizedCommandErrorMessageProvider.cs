// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Resources;

namespace AnyCli.Errors;

/// <summary>
/// Provides resource-based, localized messages for command-line errors.
/// </summary>
/// <remarks>
/// Derive from this class and override individual methods to customise or localise messages.
/// </remarks>
public class LocalizedCommandErrorMessageProvider :
    ICommandErrorMessageProvider,
    ISegmentedCommandErrorMessageProvider
{
    private const string ResourceBaseName = "AnyCli.Errors.CommandErrorMessages";

    private static readonly ResourceManager Resources = new(
        ResourceBaseName,
        typeof(LocalizedCommandErrorMessageProvider).Assembly);

    private readonly LocalizationOptions _localization;
    private readonly IReadOnlyList<ResourceManager> _messageResources;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizedCommandErrorMessageProvider"/> class.
    /// </summary>
    /// <param name="messageResources">
    /// Additional resource managers used to resolve built-in message keys, in priority order.
    /// </param>
    /// <param name="localization">
    /// The localization options, or <see langword="null"/> to use the default options.
    /// </param>
    public LocalizedCommandErrorMessageProvider(
        IEnumerable<ResourceManager>? messageResources = null,
        LocalizationOptions? localization = null)
    {
        _messageResources = [.. messageResources ?? [], Resources];
        _localization = localization ?? LocalizationOptions.Default;
    }

    /// <inheritdoc/>
    public string GetMessage(CommandErrorContext context) => GetMessageParts(context).Text;

    /// <inheritdoc/>
    public CommandErrorMessage GetMessageParts(CommandErrorContext context)
    {
        var parts = new List<CommandErrorMessagePart>
        {
            new(GetBaseMessage(context), CommandErrorMessagePartKind.Text),
        };

        AppendSuggestionParts(context, parts);
        return new CommandErrorMessage(parts);
    }

    private string GetBaseMessage(CommandErrorContext context) =>
        context.Error switch
        {
            NoCommandSpecifiedError error => GetMessage(context, error),
            UnknownCommandError error => GetMessage(context, error),
            MissingSubcommandError error => GetMessage(context, error),
            UnknownOptionError error => GetMessage(context, error),
            MalformedOptionError error => GetMessage(context, error),
            OptionRequiresSeparateValueError error => GetMessage(context, error),
            MissingOptionValueError error => GetMessage(context, error),
            RepeatedOptionError error => GetMessage(context, error),
            MissingRequiredOptionError error => GetMessage(context, error),
            MissingRequiredArgumentError error => GetMessage(context, error),
            UnexpectedArgumentError error => GetMessage(context, error),
            TooFewVariadicValuesError error => GetMessage(context, error),
            TooManyVariadicValuesError error => GetMessage(context, error),
            InvalidParameterValueError error => GetMessage(context, error),
            _ => GetFallbackMessage(context),
        };

    /// <summary>
    /// Gets the message for a missing command.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, NoCommandSpecifiedError error) =>
        Format(CommandErrorResourceKeys.NoCommandSpecified);

    /// <summary>
    /// Gets the message for an unknown command.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, UnknownCommandError error) =>
        Format(CommandErrorResourceKeys.UnknownCommand, error.AttemptedCommandPath);

    /// <summary>
    /// Gets the message for a missing subcommand.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, MissingSubcommandError error) =>
        Format(CommandErrorResourceKeys.MissingSubcommand, error.CommandPath);

    /// <summary>
    /// Gets the message for an unknown option.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, UnknownOptionError error) =>
        Format(CommandErrorResourceKeys.UnknownOption, error.OptionName);

    /// <summary>
    /// Gets the message for a malformed option.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, MalformedOptionError error) =>
        Format(CommandErrorResourceKeys.MalformedOption, error.Token);

    /// <summary>
    /// Gets the message for a value-taking option in a short-option cluster.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, OptionRequiresSeparateValueError error) =>
        Format(CommandErrorResourceKeys.OptionRequiresSeparateValue, error.OptionName);

    /// <summary>
    /// Gets the message for a missing option value.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, MissingOptionValueError error) =>
        Format(CommandErrorResourceKeys.MissingOptionValue, error.OptionName);

    /// <summary>
    /// Gets the message for a repeated scalar option.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, RepeatedOptionError error) =>
        Format(CommandErrorResourceKeys.RepeatedOption, error.OptionName);

    /// <summary>
    /// Gets the message for a missing required option.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, MissingRequiredOptionError error) =>
        Format(CommandErrorResourceKeys.MissingRequiredOption, error.OptionName);

    /// <summary>
    /// Gets the message for a missing required argument.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, MissingRequiredArgumentError error) =>
        Format(CommandErrorResourceKeys.MissingRequiredArgument, error.ArgumentName);

    /// <summary>
    /// Gets the message for an unexpected argument.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, UnexpectedArgumentError error) =>
        Format(CommandErrorResourceKeys.UnexpectedArgument, error.Value);

    /// <summary>
    /// Gets the message for too few variadic values.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, TooFewVariadicValuesError error) =>
        Format(CommandErrorResourceKeys.TooFewVariadicValues, error.ArgumentName, error.Minimum, error.Actual);

    /// <summary>
    /// Gets the message for too many variadic values.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, TooManyVariadicValuesError error) =>
        Format(CommandErrorResourceKeys.TooManyVariadicValues, error.ArgumentName, error.Maximum, error.Actual);

    /// <summary>
    /// Gets the message for an invalid parameter value.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="error">The command error.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetMessage(CommandErrorContext context, InvalidParameterValueError error) =>
        Format(CommandErrorResourceKeys.InvalidParameterValue, error.Value, error.ParameterName, error.TargetType.Name);

    /// <summary>
    /// Gets the fallback message for an unhandled error type.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <returns>The error message.</returns>
    protected virtual string GetFallbackMessage(CommandErrorContext context) =>
        Format(CommandErrorResourceKeys.UnexpectedError);

    /// <summary>
    /// Gets the UI culture used to select error messages.
    /// </summary>
    /// <returns>The UI culture.</returns>
    protected virtual CultureInfo GetUICulture() => _localization.GetUICulture();

    /// <summary>
    /// Gets the culture used to format values in error messages.
    /// </summary>
    /// <returns>The formatting culture.</returns>
    protected virtual CultureInfo GetFormatCulture() => _localization.GetFormatCulture();

    /// <summary>
    /// Gets the text placed between a command-line error message and its suggestion.
    /// </summary>
    /// <remarks>
    /// Override this property to place suggestions on a new line or to add indentation.
    /// </remarks>
    protected virtual string SuggestionSeparator => " ";

    /// <summary>
    /// Appends suggestion segments to a command-line error message.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="parts">The message segments to append to.</param>
    protected virtual void AppendSuggestionParts(
        CommandErrorContext context,
        List<CommandErrorMessagePart> parts)
    {
        var suggestion = context.Suggestion;
        if (suggestion is null || suggestion.Values.Count == 0) return;

        var isSingle = suggestion.Values.Count == 1;
        var resourceKey = isSingle
            ? CommandErrorResourceKeys.DidYouMean
            : CommandErrorResourceKeys.DidYouMeanOneOf;
        var value = isSingle
            ? suggestion.Values[0]
            : string.Join(", ", suggestion.Values.Select(item => $"'{item}'"));

        parts.Add(new CommandErrorMessagePart(SuggestionSeparator, CommandErrorMessagePartKind.SuggestionLabel));
        AppendTemplateParts(parts, resourceKey, value);
    }

    private void AppendTemplateParts(
        List<CommandErrorMessagePart> parts,
        string resourceKey,
        string value)
    {
        var template = GetTemplate(resourceKey);
        if (template is null)
        {
            parts.Add(new CommandErrorMessagePart(
                Format(resourceKey, value),
                CommandErrorMessagePartKind.SuggestionLabel));
            return;
        }

        const string placeholder = "{0}";
        var index = template.IndexOf(placeholder, StringComparison.Ordinal);

        if (index < 0 ||
            template.IndexOf(placeholder, index + placeholder.Length, StringComparison.Ordinal) >= 0)
        {
            parts.Add(new CommandErrorMessagePart(
                string.Format(GetFormatCulture(), template, value),
                CommandErrorMessagePartKind.SuggestionLabel));
            return;
        }

        var prefix = UnescapeBraces(template[..index]);
        var suffix = UnescapeBraces(template[(index + placeholder.Length)..]);

        if (prefix.Length > 0)
        {
            parts.Add(new CommandErrorMessagePart(prefix, CommandErrorMessagePartKind.SuggestionLabel));
        }

        parts.Add(new CommandErrorMessagePart(value, CommandErrorMessagePartKind.SuggestionValue));

        if (suffix.Length > 0)
        {
            parts.Add(new CommandErrorMessagePart(suffix, CommandErrorMessagePartKind.SuggestionLabel));
        }
    }

    private static string UnescapeBraces(string value) =>
        value.Replace("{{", "{", StringComparison.Ordinal)
            .Replace("}}", "}", StringComparison.Ordinal);

    private string Format(string resourceKey, params object?[] arguments) =>
        string.Format(
            GetFormatCulture(),
            GetTemplate(resourceKey) ?? resourceKey,
            arguments);

    private string? GetTemplate(string resourceKey)
    {
        var culture = GetUICulture();

        foreach (var resources in _messageResources)
        {
            var template = TryGetString(resources, resourceKey, culture);
            if (template is not null) return template;
        }

        return null;
    }

    private static string? TryGetString(
        ResourceManager resources,
        string resourceKey,
        CultureInfo culture)
    {
        try
        {
            return resources.GetString(resourceKey, culture);
        }
        catch (MissingManifestResourceException)
        {
            return null;
        }
        catch (MissingSatelliteAssemblyException)
        {
            return null;
        }
    }
}
