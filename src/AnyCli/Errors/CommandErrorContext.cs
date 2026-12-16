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
/// <param name="Suggestion">
/// The typo suggestion for the error, when suggestions are enabled and apply.
/// </param>
/// <remarks>
/// Error writers, message providers, and custom handlers can use
/// <see cref="Suggestion"/> to format or include suggestions. The built-in localized message
/// provider appends it automatically.
/// </remarks>
public sealed record CommandErrorContext(
    ApplicationInfo Application,
    IReadOnlyList<string> CommandPath,
    CommandError Error,
    IConsoleWriter Console,
    TypoSuggestion? Suggestion = null);
