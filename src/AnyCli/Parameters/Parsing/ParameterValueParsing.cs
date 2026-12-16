// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace AnyCli.Parameters.Parsing;

/// <summary>
/// Parses raw command-line parameter values into strongly typed values.
/// </summary>
/// <remarks>
/// This type is used by generated command parameters code.
/// </remarks>
public static class ParameterValueParsing
{
    /// <summary>
    /// Parses a value using <see cref="IParsable{TSelf}"/>.
    /// </summary>
    /// <typeparam name="T">The parsed type.</typeparam>
    /// <param name="value">The raw parameter value.</param>
    /// <param name="provider">The culture used to parse the value.</param>
    /// <param name="parameterName">The parameter name used in error messages.</param>
    /// <param name="source">The source of the parameter value.</param>
    /// <returns>The parsed value.</returns>
    /// <exception cref="CommandErrorException">The value could not be parsed.</exception>
    public static T ParseParsable<T>(
        string value,
        IFormatProvider? provider,
        string parameterName,
        ParameterSource source = ParameterSource.Unknown)
        where T : IParsable<T>
    {
        return T.TryParse(value, provider, out var result)
            ? result
            : throw CreateInvalidValue(value, parameterName, typeof(T), source);
    }

    /// <summary>
    /// Parses a value using <see cref="ISpanParsable{TSelf}"/>.
    /// </summary>
    /// <typeparam name="T">The parsed type.</typeparam>
    /// <param name="value">The raw parameter value.</param>
    /// <param name="provider">The culture used to parse the value.</param>
    /// <param name="parameterName">The parameter name used in error messages.</param>
    /// <param name="source">The source of the parameter value.</param>
    /// <returns>The parsed value.</returns>
    /// <exception cref="CommandErrorException">The value could not be parsed.</exception>
    public static T ParseSpanParsable<T>(
        string value,
        IFormatProvider? provider,
        string parameterName,
        ParameterSource source = ParameterSource.Unknown)
        where T : ISpanParsable<T>
    {
        return T.TryParse(value.AsSpan(), provider, out var result)
            ? result
            : throw CreateInvalidValue(value, parameterName, typeof(T), source);
    }

    /// <summary>
    /// Parses an enum value.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="value">The raw parameter value.</param>
    /// <param name="parameterName">The parameter name used in error messages.</param>
    /// <param name="source">The source of the parameter value.</param>
    /// <returns>The parsed enum value.</returns>
    /// <remarks>
    /// Parsing ignores case and accepts enum member names in their canonical kebab-case form,
    /// so <c>read-only</c> matches <c>ReadOnly</c>. Numeric values are not accepted; only enum
    /// member names can be parsed.
    /// </remarks>
    /// <exception cref="CommandErrorException">The value could not be parsed.</exception>
    public static TEnum ParseEnum<TEnum>(
        string value,
        string parameterName,
        ParameterSource source = ParameterSource.Unknown)
        where TEnum : struct, Enum =>
        DefaultEnumParameterParser.TryParse<TEnum>(value, out var result)
            ? result
            : throw CreateInvalidValue(value, parameterName, typeof(TEnum), source);

    /// <summary>
    /// Parses an enum value using a custom <see cref="IEnumParameterParser"/>.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <typeparam name="TParser">The enum parser type.</typeparam>
    /// <param name="value">The raw parameter value.</param>
    /// <param name="parameterName">The parameter name used in error messages.</param>
    /// <param name="source">The source of the parameter value.</param>
    /// <param name="services">The configured service provider, or <see langword="null"/>.</param>
    /// <returns>The parsed enum value.</returns>
    /// <exception cref="CommandErrorException">The value could not be parsed.</exception>
    public static TEnum ParseEnumCustom<
        TEnum,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TParser>(
        string value,
        string parameterName,
        ParameterSource source,
        IServiceProvider? services)
        where TEnum : struct, Enum
        where TParser : class, IEnumParameterParser
    {
        var parser = ParameterParserResolver.Resolve<TParser>(services);
        return parser.TryParse<TEnum>(value, CultureInfo.InvariantCulture, out var result)
            ? result
            : throw CreateInvalidValue(value, parameterName, typeof(TEnum), source);
    }

    /// <summary>
    /// Parses a value using a custom <see cref="IParameterParser{T}"/>.
    /// </summary>
    /// <typeparam name="T">The parsed type.</typeparam>
    /// <typeparam name="TParser">The parser type.</typeparam>
    /// <param name="value">The raw parameter value.</param>
    /// <param name="provider">The culture used to parse the value.</param>
    /// <param name="parameterName">The parameter name used in error messages.</param>
    /// <param name="source">The source of the parameter value.</param>
    /// <param name="services">The configured service provider, or <see langword="null"/>.</param>
    /// <returns>The parsed value.</returns>
    /// <exception cref="CommandErrorException">The value could not be parsed.</exception>
    public static T ParseCustom<
        T,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TParser>(
        string value,
        IFormatProvider? provider,
        string parameterName,
        ParameterSource source,
        IServiceProvider? services)
        where TParser : class, IParameterParser<T>
    {
        var parser = ParameterParserResolver.Resolve<TParser>(services);
        if (parser.TryParse(value, provider, out var result))
        {
            return result;
        }

        throw CreateInvalidValue(value, parameterName, typeof(T), source);
    }

    /// <summary>
    /// Parses a value using an asynchronous custom <see cref="IAsyncParameterParser{T}"/>.
    /// </summary>
    /// <typeparam name="T">The parsed type.</typeparam>
    /// <typeparam name="TParser">The parser type.</typeparam>
    /// <param name="value">The raw parameter value.</param>
    /// <param name="provider">The culture used to parse the value.</param>
    /// <param name="parameterName">The parameter name used in error messages.</param>
    /// <param name="source">The source of the parameter value.</param>
    /// <param name="cancellationToken">The cancellation token for the current invocation.</param>
    /// <param name="services">The configured service provider, or <see langword="null"/>.</param>
    /// <returns>The parsed value.</returns>
    /// <exception cref="CommandErrorException">The value could not be parsed.</exception>
    public static async ValueTask<T> ParseCustomAsync<
        T,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TParser>(
        string value,
        IFormatProvider? provider,
        string parameterName,
        ParameterSource source,
        CancellationToken cancellationToken,
        IServiceProvider? services)
        where TParser : class, IAsyncParameterParser<T>
    {
        var parser = ParameterParserResolver.Resolve<TParser>(services);
        var result = await parser.TryParseAsync(value, provider, cancellationToken)
            .ConfigureAwait(false);
        return result.Success
            ? result.Value!
            : throw CreateInvalidValue(value, parameterName, typeof(T), source);
    }

    /// <summary>
    /// Parses an enum value using an asynchronous custom <see cref="IAsyncEnumParameterParser"/>.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <typeparam name="TParser">The enum parser type.</typeparam>
    /// <param name="value">The raw parameter value.</param>
    /// <param name="parameterName">The parameter name used in error messages.</param>
    /// <param name="source">The source of the parameter value.</param>
    /// <param name="cancellationToken">The cancellation token for the current invocation.</param>
    /// <param name="services">The configured service provider, or <see langword="null"/>.</param>
    /// <returns>The parsed enum value.</returns>
    /// <exception cref="CommandErrorException">The value could not be parsed.</exception>
    public static async ValueTask<TEnum> ParseEnumCustomAsync<
        TEnum,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TParser>(
        string value,
        string parameterName,
        ParameterSource source,
        CancellationToken cancellationToken,
        IServiceProvider? services)
        where TEnum : struct, Enum
        where TParser : class, IAsyncEnumParameterParser
    {
        var parser = ParameterParserResolver.Resolve<TParser>(services);
        var result = await parser.TryParseAsync<TEnum>(
                value,
                CultureInfo.InvariantCulture,
                cancellationToken)
            .ConfigureAwait(false);
        return result.Success
            ? result.Value!
            : throw CreateInvalidValue(value, parameterName, typeof(TEnum), source);
    }

    internal static CommandErrorException CreateInvalidValue(
        string value,
        string parameterName,
        Type targetType,
        ParameterSource source) =>
        new(new CommandError.InvalidParameterValue(parameterName, value, targetType, source));
}
