// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Parameters;

/// <summary>
/// Describes the values shown for a parameter in help output.
/// </summary>
public readonly record struct HintValuesInfo
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HintValuesInfo"/> struct.
    /// </summary>
    /// <param name="values">The values shown in help output.</param>
    /// <param name="isExhaustive">
    /// <see langword="true"/> when the values contain every accepted value; otherwise,
    /// <see langword="false"/>.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="values"/> is <see langword="null"/>.
    /// </exception>
    public HintValuesInfo(IReadOnlyList<string> values, bool isExhaustive = false)
    {
        ArgumentNullException.ThrowIfNull(values);
        Values = values;
        IsExhaustive = isExhaustive;
    }

    /// <summary>
    /// Gets the values shown in help output.
    /// </summary>
    public IReadOnlyList<string> Values => field ?? [];

    /// <summary>
    /// Gets a value indicating whether <see cref="Values"/> contains all accepted values.
    /// </summary>
    /// <remarks>
    /// When <see langword="true"/>, built-in help renderers label the values as allowed values;
    /// otherwise, they label them as hint values.
    /// </remarks>
    public bool IsExhaustive { get; init; }

    /// <summary>
    /// Gets a value indicating whether no values are configured.
    /// </summary>
    public bool IsEmpty => Values.Count == 0;

    /// <summary>
    /// Gets an empty set of hint values.
    /// </summary>
    public static HintValuesInfo Empty => default;
}
