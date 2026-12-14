// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Parameters.Options;

internal struct OptionValue
{
    private bool _supplied;
    private string? _value;
    private List<string>? _values;

    public readonly bool IsSupplied => _supplied;

    public readonly string? LastValue => _values is { Count: > 0 } ? _values[^1] : _value;

    public readonly IReadOnlyList<string> Values => _values ?? (_value is null ? [] : [_value]);

    public void Add(string value, bool multiple)
    {
        _supplied = true;

        if (!multiple)
        {
            _value = value;
            return;
        }

        _values ??= [];
        _values.Add(value);
    }
}
