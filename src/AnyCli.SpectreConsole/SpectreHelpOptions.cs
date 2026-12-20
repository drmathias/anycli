// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using Spectre.Console;

namespace AnyCli.SpectreConsole;

/// <summary>
/// Configures the styles used by <see cref="SpectreHelpRenderer"/>.
/// </summary>
public sealed record SpectreHelpOptions
{
    private static readonly Style Subtle = new(decoration: Decoration.Italic);
    private static readonly Style Muted = new(foreground: Color.Grey69);
    private static readonly Style Argument = new(foreground: Color.MediumPurple1);
    private static readonly Style Option = new(foreground: Color.Olive);

    /// <summary>
    /// Gets the style used for section headings.
    /// </summary>
    public Style HeadingStyle { get; init; } = new(foreground: Color.Aqua);

    /// <summary>
    /// Gets the style used for usage lines.
    /// </summary>
    public Style UsageStyle { get; init; } = Style.Plain;

    /// <summary>
    /// Gets the style used for the options placeholder in usage lines.
    /// </summary>
    public Style OptionsPlaceholderStyle { get; init; } = Option;

    /// <summary>
    /// Gets the style used for the command placeholder in usage lines.
    /// </summary>
    public Style CommandPlaceholderStyle { get; init; } = new(foreground: Color.White);

    /// <summary>
    /// Gets the style used for command names.
    /// </summary>
    public Style CommandStyle { get; init; } = Style.Plain;

    /// <summary>
    /// Gets the style used for option syntax.
    /// </summary>
    public Style OptionStyle { get; init; } = Option;

    /// <summary>
    /// Gets the style used for argument syntax.
    /// </summary>
    public Style ArgumentStyle { get; init; } = Argument;

    /// <summary>
    /// Gets the style used for descriptions.
    /// </summary>
    public Style DescriptionStyle { get; init; } = Style.Plain;

    /// <summary>
    /// Gets the style used for the default value label.
    /// </summary>
    public Style DefaultLabelStyle { get; init; } = Muted;

    /// <summary>
    /// Gets the style used for default values.
    /// </summary>
    public Style DefaultValueStyle { get; init; } = Subtle;

    /// <summary>
    /// Gets the style used for separators between default values.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/>, <see cref="DefaultLabelStyle"/> is used.
    /// </remarks>
    public Style? DefaultValueSeparatorStyle { get; init; }

    /// <summary>
    /// Gets the style used for the hint values label.
    /// </summary>
    public Style HintLabelStyle { get; init; } = Muted;

    /// <summary>
    /// Gets the style used for hint values.
    /// </summary>
    public Style HintValuesStyle { get; init; } = Subtle;

    /// <summary>
    /// Gets the style used for separators between hint values.
    /// </summary>
    /// <remarks>
    /// When <see langword="null"/>, <see cref="HintLabelStyle"/> is used.
    /// </remarks>
    public Style? HintValuesSeparatorStyle { get; init; }
}
