// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// Ranks candidate values for a mistyped token.
/// </summary>
public interface ISuggestionMatcher
{
    /// <summary>
    /// Gets the candidates closest to a mistyped token.
    /// </summary>
    /// <param name="typo">The mistyped token.</param>
    /// <param name="candidates">The values that would have been accepted.</param>
    /// <returns>The suggested values, ordered from closest to furthest.</returns>
    IReadOnlyList<string> Match(string typo, IReadOnlyList<string> candidates);
}
