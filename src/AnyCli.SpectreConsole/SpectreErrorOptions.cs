// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using Spectre.Console;

namespace AnyCli.SpectreConsole;

/// <summary>
/// Configures command-line error output rendered by Spectre.Console.
/// </summary>
public sealed record SpectreErrorOptions
{
    /// <summary>
    /// Gets the style used for error messages.
    /// </summary>
    public Style ErrorStyle { get; init; } = new(foreground: Color.Red);

    /// <summary>
    /// Gets the style used for the label that introduces a suggestion.
    /// </summary>
    /// <remarks>
    /// Defaults to the terminal's default text color.
    /// </remarks>
    public Style SuggestionLabelStyle { get; init; } = Style.Plain;

    /// <summary>
    /// Gets the style used for suggested replacement values in typo suggestions.
    /// </summary>
    public Style SuggestionValueStyle { get; init; } = new(foreground: Color.Green);
}
