// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// Provides the data needed to handle a command-line error.
/// </summary>
/// <param name="Application">The application metadata.</param>
/// <param name="CommandPath">The command path associated with the error.</param>
/// <param name="Error">The structured command error.</param>
/// <param name="Console">The console writer for standard output and error.</param>
public sealed record CommandErrorContext(
    ApplicationInfo Application,
    IReadOnlyList<string> CommandPath,
    CommandError Error,
    IConsoleWriter Console)
{
    // TODO(v3): move Suggestion into the primary constructor
    /// <summary>
    /// Gets the typo suggestion for the error, when suggestions are enabled and apply.
    /// </summary>
    /// <remarks>
    /// Error writers, message providers, and custom handlers can use this value to format or
    /// include suggestions. The built-in localized message provider appends it automatically.
    /// </remarks>
    public TypoSuggestion? Suggestion { get; init; }
}
