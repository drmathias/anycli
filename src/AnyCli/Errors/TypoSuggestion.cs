// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// A set of suggested replacements for a mistyped token.
/// </summary>
/// <param name="Values">The suggested values.</param>
public sealed record TypoSuggestion(IReadOnlyList<string> Values);
