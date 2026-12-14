// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// Configures typo suggestions.
/// </summary>
public sealed record SuggestionOptions
{
    /// <summary>
    /// Gets the maximum number of suggestions to offer for a single error.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>1</c>. Values less than or equal to <c>0</c> disable suggestions.
    /// </remarks>
    public int MaxSuggestions { get; init; } = 1;
}
