// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// A segment of a rendered command-line error message.
/// </summary>
/// <param name="Text">The segment text.</param>
/// <param name="Kind">The role of the segment.</param>
public readonly record struct CommandErrorMessagePart(
    string Text,
    CommandErrorMessagePartKind Kind);
