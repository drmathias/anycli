// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Help;

/// <summary>
/// Provides the values shown for a command parameter in help output.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class HintValuesAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HintValuesAttribute"/> class.
    /// </summary>
    /// <param name="values">The values shown in help output.</param>
    public HintValuesAttribute(params string[] values)
    {
        Values = values;
    }

    /// <summary>
    /// Gets the values shown in help output.
    /// </summary>
    public string[] Values { get; }

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="Values"/> contains every accepted value.
    /// </summary>
    /// <remarks>
    /// When <see langword="true"/>, built-in help renderers use the allowed label;
    /// otherwise, they use the hint label. Defaults to <see langword="false"/>.
    /// </remarks>
    public bool IsExhaustive { get; set; }
}
