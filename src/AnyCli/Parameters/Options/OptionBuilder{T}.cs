// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Parameters.Options;

/// <summary>
/// Configures a single named option.
/// </summary>
/// <typeparam name="T">The option value or collection type.</typeparam>
public sealed class OptionBuilder<T>
{
    private readonly OptionDefinition _option;

    internal OptionBuilder(OptionDefinition option)
    {
        _option = option;
    }

    /// <summary>
    /// Sets the additional names for the option.
    /// </summary>
    /// <param name="aliases">The additional option names.</param>
    /// <returns>The current option builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="aliases"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// An alias is <see langword="null"/>, empty, whitespace, or not a valid option name.
    /// </exception>
    public OptionBuilder<T> SetAliases(params IReadOnlyCollection<string> aliases)
    {
        SetAliasesCore(_option, aliases);
        return this;
    }

    /// <summary>
    /// Sets the description shown in help output.
    /// </summary>
    /// <param name="description">The option description.</param>
    /// <returns>The current option builder.</returns>
    public OptionBuilder<T> SetDescription(HelpText description)
    {
        SetDescriptionCore(_option, description);
        return this;
    }

    /// <summary>
    /// Marks the option as required.
    /// </summary>
    /// <returns>A builder that does not allow a default value.</returns>
    public RequiredOptionBuilder<T> SetRequired()
    {
        _option.Required = true;
        return new RequiredOptionBuilder<T>(_option);
    }

    /// <summary>
    /// Sets the default value used when the option is not supplied.
    /// </summary>
    /// <param name="value">The default value.</param>
    /// <returns>A builder that does not allow the option to be required.</returns>
    public DefaultValueOptionBuilder<T> SetDefaultValue(T value)
    {
        _option.SetDefaultValue(value);
        return new DefaultValueOptionBuilder<T>(_option);
    }

    /// <summary>
    /// Sets the default value provider used when the option is not supplied.
    /// </summary>
    /// <param name="providerType">The default value provider type.</param>
    /// <returns>A builder that does not allow the option to be required.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="providerType"/> is <see langword="null"/>.
    /// </exception>
    public DefaultValueOptionBuilder<T> SetDefaultValueProvider(Type providerType)
    {
        _option.SetDefaultValueProvider(providerType);
        return new DefaultValueOptionBuilder<T>(_option);
    }

    /// <summary>
    /// Sets the localized default value display text shown in help output.
    /// </summary>
    /// <param name="display">The default value display text.</param>
    /// <returns>The current option builder.</returns>
    public OptionBuilder<T> SetDefaultValueDisplay(HelpText display)
    {
        _option.SetDefaultValueDisplay(display);
        return this;
    }

    /// <summary>
    /// Sets the values shown in help output and whether they are exhaustive.
    /// </summary>
    /// <param name="hintValues">The values.</param>
    /// <param name="isExhaustive">
    /// <see langword="true"/> when the values contain every accepted value; otherwise,
    /// <see langword="false"/>.
    /// </param>
    /// <returns>The current option builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="hintValues"/> is <see langword="null"/>.
    /// </exception>
    public OptionBuilder<T> SetHintValues(
        IReadOnlyCollection<string> hintValues,
        bool isExhaustive = false)
    {
        SetHintValuesCore(_option, hintValues, isExhaustive);
        return this;
    }

    /// <summary>
    /// Marks the option as having a property initializer.
    /// </summary>
    /// <returns>The current option builder.</returns>
    public OptionBuilder<T> SetHasInitializer()
    {
        _option.SetHasInitializer();
        return this;
    }

    internal static void SetAliasesCore(
        OptionDefinition option,
        IReadOnlyCollection<string> aliases)
    {
        ArgumentNullException.ThrowIfNull(aliases);
        option.SetAliases([.. aliases.Select(CommandOptionBuilder.NormalizeName)]);
    }

    internal static void SetDescriptionCore(
        OptionDefinition option,
        HelpText description)
    {
        option.Description = description;
    }

    internal static void SetHintValuesCore(
        OptionDefinition option,
        IReadOnlyCollection<string> hintValues,
        bool isExhaustive)
    {
        ArgumentNullException.ThrowIfNull(hintValues);
        option.SetHintValues([.. hintValues], isExhaustive);
    }
}

/// <summary>
/// Configures a required named option.
/// </summary>
/// <typeparam name="T">The option value or collection type.</typeparam>
public sealed class RequiredOptionBuilder<T>
{
    private readonly OptionDefinition _option;

    internal RequiredOptionBuilder(OptionDefinition option)
    {
        _option = option;
    }

    /// <summary>
    /// Sets the additional names for the option.
    /// </summary>
    /// <param name="aliases">The additional option names.</param>
    /// <returns>The current option builder.</returns>
    public RequiredOptionBuilder<T> SetAliases(params IReadOnlyCollection<string> aliases)
    {
        OptionBuilder<T>.SetAliasesCore(_option, aliases);
        return this;
    }

    /// <summary>
    /// Sets the description shown in help output.
    /// </summary>
    /// <param name="description">The option description.</param>
    /// <returns>The current option builder.</returns>
    public RequiredOptionBuilder<T> SetDescription(HelpText description)
    {
        OptionBuilder<T>.SetDescriptionCore(_option, description);
        return this;
    }

    /// <summary>
    /// Sets the values shown in help output and whether they are exhaustive.
    /// </summary>
    /// <param name="hintValues">The values.</param>
    /// <param name="isExhaustive">
    /// <see langword="true"/> when the values contain every accepted value; otherwise,
    /// <see langword="false"/>.
    /// </param>
    /// <returns>The current option builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="hintValues"/> is <see langword="null"/>.
    /// </exception>
    public RequiredOptionBuilder<T> SetHintValues(
        IReadOnlyCollection<string> hintValues,
        bool isExhaustive = false)
    {
        OptionBuilder<T>.SetHintValuesCore(_option, hintValues, isExhaustive);
        return this;
    }
}

/// <summary>
/// Configures a named option that has a default value.
/// </summary>
/// <typeparam name="T">The option value or collection type.</typeparam>
public sealed class DefaultValueOptionBuilder<T>
{
    private readonly OptionDefinition _option;

    internal DefaultValueOptionBuilder(OptionDefinition option)
    {
        _option = option;
    }

    /// <summary>
    /// Sets the additional names for the option.
    /// </summary>
    /// <param name="aliases">The additional option names.</param>
    /// <returns>The current option builder.</returns>
    public DefaultValueOptionBuilder<T> SetAliases(params IReadOnlyCollection<string> aliases)
    {
        OptionBuilder<T>.SetAliasesCore(_option, aliases);
        return this;
    }

    /// <summary>
    /// Sets the description shown in help output.
    /// </summary>
    /// <param name="description">The option description.</param>
    /// <returns>The current option builder.</returns>
    public DefaultValueOptionBuilder<T> SetDescription(HelpText description)
    {
        OptionBuilder<T>.SetDescriptionCore(_option, description);
        return this;
    }

    /// <summary>
    /// Sets the localized default value display text shown in help output.
    /// </summary>
    /// <param name="display">The default value display text.</param>
    /// <returns>The current option builder.</returns>
    public DefaultValueOptionBuilder<T> SetDefaultValueDisplay(HelpText display)
    {
        _option.SetDefaultValueDisplay(display);
        return this;
    }

    /// <summary>
    /// Sets the values shown in help output and whether they are exhaustive.
    /// </summary>
    /// <param name="hintValues">The values.</param>
    /// <param name="isExhaustive">
    /// <see langword="true"/> when the values contain every accepted value; otherwise,
    /// <see langword="false"/>.
    /// </param>
    /// <returns>The current option builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="hintValues"/> is <see langword="null"/>.
    /// </exception>
    public DefaultValueOptionBuilder<T> SetHintValues(
        IReadOnlyCollection<string> hintValues,
        bool isExhaustive = false)
    {
        OptionBuilder<T>.SetHintValuesCore(_option, hintValues, isExhaustive);
        return this;
    }

    /// <summary>
    /// Marks the option as having a property initializer.
    /// </summary>
    /// <returns>The current option builder.</returns>
    public DefaultValueOptionBuilder<T> SetHasInitializer()
    {
        _option.SetHasInitializer();
        return this;
    }
}
