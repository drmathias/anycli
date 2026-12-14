// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// Identifies the role of a <see cref="CommandErrorMessagePart"/>.
/// </summary>
public enum CommandErrorMessagePartKind
{
    /// <summary>
    /// The part is ordinary message text.
    /// </summary>
    Text,

    /// <summary>
    /// The part is the label that introduces a suggestion, such as "Did you mean".
    /// </summary>
    SuggestionLabel,

    /// <summary>
    /// The part is a suggested replacement value.
    /// </summary>
    SuggestionValue,
}
