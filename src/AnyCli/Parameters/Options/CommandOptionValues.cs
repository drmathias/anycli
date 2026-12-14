// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Parameters.Options;

/// <summary>
/// Provides the parsed named option values for a command.
/// </summary>
public sealed class CommandOptionValues
{
    private readonly IReadOnlyList<OptionDefinition> _definitions;
    private readonly OptionValue[] _values;

    internal CommandOptionValues(
        IReadOnlyList<OptionDefinition> definitions,
        OptionValue[] values)
    {
        _definitions = definitions;
        _values = values;
    }

    internal static CommandOptionValues Empty { get; } =
        new([], []);

    internal IReadOnlyDictionary<string, object?> ToDictionary()
    {
        var values = new Dictionary<string, object?>(_definitions.Count, StringComparer.Ordinal);

        for (var index = 0; index < _definitions.Count; index++)
        {
            var option = _values[index];
            if (option.IsSupplied) values[_definitions[index].Name] = GetValue(option);
        }

        return values;
    }

    /// <summary>
    /// Gets a value indicating whether the option was supplied.
    /// </summary>
    /// <param name="name">The primary option name.</param>
    /// <returns><see langword="true"/> when the option was supplied; otherwise, <see langword="false"/>.</returns>
    public bool Has(string name)
    {
        return TryGetSuppliedOption(name, out _);
    }

    /// <summary>
    /// Attempts to get the value of an option.
    /// </summary>
    /// <param name="name">The primary option name.</param>
    /// <param name="value">
    /// The last supplied value, or <see langword="null"/> when the option was supplied without a
    /// value.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the option was supplied; otherwise, <see langword="false"/>.
    /// </returns>
    public bool TryGetValue(string name, out string? value)
    {
        if (!TryGetSuppliedOption(name, out var option))
        {
            value = null;
            return false;
        }

        value = option.LastValue;
        return true;
    }

    /// <summary>
    /// Gets every supplied value for a repeated option.
    /// </summary>
    /// <param name="name">The primary option name.</param>
    /// <returns>The supplied values, or an empty list when the option was not supplied.</returns>
    public IReadOnlyList<string> GetValues(string name)
    {
        return TryGetSuppliedOption(name, out var option)
            ? option.Values
            : [];
    }

    private bool TryGetSuppliedOption(string name, out OptionValue option)
    {
        var normalizedName = NormalizeName(name);

        for (var index = 0; index < _definitions.Count; index++)
        {
            if (_definitions[index].Name != normalizedName) continue;

            var value = _values[index];
            if (value.IsSupplied)
            {
                option = value;
                return true;
            }

            break;
        }

        option = default;
        return false;
    }

    private static object? GetValue(OptionValue option) =>
        option.Values.Count switch
        {
            0 => true,
            1 => option.Values[0],
            _ => option.Values,
        };

    private static string NormalizeName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return name.Length == 0 || name[0] == '-'
            ? name
            : name.Length == 1
                ? "-" + name
                : "--" + name;
    }
}
