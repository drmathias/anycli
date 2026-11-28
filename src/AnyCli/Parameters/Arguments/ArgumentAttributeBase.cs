// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Parameters.Arguments;

/// <summary>
/// Base class for attributes that mark a property as a positional command argument.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public abstract class ArgumentAttributeBase : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ArgumentAttributeBase"/> class.
    /// </summary>
    /// <param name="position">The zero-based position of the argument.</param>
    /// <param name="name">
    /// The argument name, or <see langword="null"/> to derive it from the property name.
    /// </param>
    protected ArgumentAttributeBase(int position, string? name = null)
    {
        Position = position;
        Name = name;
    }

    /// <summary>
    /// Gets the zero-based position of the argument.
    /// </summary>
    public int Position { get; }

    /// <summary>
    /// Gets the argument name, or <see langword="null"/> to derive it from the property name.
    /// </summary>
    public string? Name { get; }

    /// <summary>
    /// Gets or sets a custom parser type implementing
    /// <see cref="IParameterParser{T}"/> for the argument type.
    /// </summary>
    public Type? Parser { get; set; }
}
