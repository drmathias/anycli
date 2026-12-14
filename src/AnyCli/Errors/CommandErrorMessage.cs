// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Text;

namespace AnyCli.Errors;

/// <summary>
/// A rendered command-line error message split into styled segments.
/// </summary>
/// <param name="Parts">The message segments, in display order.</param>
public sealed record CommandErrorMessage(IReadOnlyList<CommandErrorMessagePart> Parts)
{
    /// <summary>
    /// Gets the plain-text representation of the message.
    /// </summary>
    public string Text => Combine(Parts);

    private static string Combine(IReadOnlyList<CommandErrorMessagePart> parts)
    {
        if (parts.Count == 0) return string.Empty;
        if (parts.Count == 1) return parts[0].Text;

        var builder = new StringBuilder();
        foreach (var part in parts) builder.Append(part.Text);
        return builder.ToString();
    }
}
