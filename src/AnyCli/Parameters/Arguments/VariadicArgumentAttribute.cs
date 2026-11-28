// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Parameters.Arguments;

/// <summary>
/// Marks a parameters property as a variadic positional command argument.
/// </summary>
public sealed class VariadicArgumentAttribute(int position, string? name = null) : ArgumentAttributeBase(position, name)
{
    /// <summary>
    /// Gets or sets the minimum number of values required. Defaults to <c>0</c>.
    /// Set to <c>1</c> for one-or-more semantics.
    /// </summary>
    public int MinimumCount { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of values accepted. Defaults to
    /// <see cref="int.MaxValue"/> for no upper bound.
    /// </summary>
    public int MaximumCount { get; set; } = int.MaxValue;

    /// <summary>
    /// Gets or sets a default value provider that creates the values when no argument values are supplied.
    /// </summary>
    public Type? DefaultValueProvider { get; set; }
}
