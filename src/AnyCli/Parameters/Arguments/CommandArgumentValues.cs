// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Parameters.Arguments;

/// <summary>
/// Provides the parsed positional argument values for a command.
/// </summary>
public sealed class CommandArgumentValues
{
    private readonly IReadOnlyList<ArgumentDefinition> _definitions;
    private readonly object?[] _values;
    private readonly bool[]? _supplied;

    internal CommandArgumentValues(
        IReadOnlyList<ArgumentDefinition> definitions,
        object?[] values,
        bool[]? supplied)
    {
        _definitions = definitions;
        _values = values;
        _supplied = supplied;
    }

    internal IReadOnlyDictionary<string, object?> ToDictionary()
    {
        var values = new Dictionary<string, object?>(_definitions.Count, StringComparer.Ordinal);

        for (var index = 0; index < _definitions.Count; index++)
        {
            values[_definitions[index].Name] = _values[index];
        }

        return values;
    }

    /// <summary>
    /// Gets the value of a required argument.
    /// </summary>
    /// <param name="name">The argument name.</param>
    /// <returns>The argument value.</returns>
    /// <exception cref="InvalidOperationException">
    /// No argument named <paramref name="name"/> is defined, or it is not a required argument.
    /// </exception>
    public string GetRequired(string name)
    {
        var index = GetIndex(name);
        return _definitions[index].Arity != ArgumentArity.ExactlyOne
            ? throw new InvalidOperationException(
                $"Argument '{name}' does not accept exactly one required value.")
            : (string)_values[index]!;
    }

    /// <summary>
    /// Gets the value of an optional argument.
    /// </summary>
    /// <param name="name">The argument name.</param>
    /// <returns>The argument value, or <see langword="null"/> when no default was supplied.</returns>
    /// <exception cref="InvalidOperationException">
    /// No argument named <paramref name="name"/> is defined, or it is not an optional argument.
    /// </exception>
    public string? GetOptional(string name)
    {
        var index = GetIndex(name);
        return _definitions[index].Arity != ArgumentArity.ZeroOrOne
            ? throw new InvalidOperationException(
                $"Argument '{name}' does not accept zero or one value.")
            : (string?)_values[index];
    }

    /// <summary>
    /// Attempts to get an optional argument that was explicitly supplied.
    /// </summary>
    /// <param name="name">The argument name.</param>
    /// <param name="value">The supplied value, or the parser's default when not supplied.</param>
    /// <returns><see langword="true"/> when the argument was supplied; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="InvalidOperationException">
    /// No argument named <paramref name="name"/> is defined, or it is not an optional argument.
    /// </exception>
    public bool TryGetOptional(string name, out string? value)
    {
        var index = GetIndex(name);
        if (_definitions[index].Arity != ArgumentArity.ZeroOrOne)
        {
            throw new InvalidOperationException(
                $"Argument '{name}' does not accept zero or one value.");
        }

        value = (string?)_values[index];
        return _supplied?[index] == true;
    }

    /// <summary>
    /// Gets the values of a variadic argument.
    /// </summary>
    /// <param name="name">The argument name.</param>
    /// <returns>The argument values, or an empty list when none were supplied.</returns>
    /// <exception cref="InvalidOperationException">
    /// No argument named <paramref name="name"/> is defined, or it is not a variadic argument.
    /// </exception>
    public IReadOnlyList<string> GetVariadic(string name)
    {
        var index = GetIndex(name);
        return !_definitions[index].Arity.IsVariadic
            ? throw new InvalidOperationException(
                $"Argument '{name}' does not accept multiple values.")
            : (IReadOnlyList<string>)_values[index]!;
    }

    private int GetIndex(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        for (var index = 0; index < _definitions.Count; index++)
        {
            if (_definitions[index].Name == name) return index;
        }

        throw new InvalidOperationException($"No argument named '{name}' is defined for this command.");
    }
}
