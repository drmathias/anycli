// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// Provides segmented, styled command-line error messages.
/// </summary>
/// <remarks>
/// Implement this interface alongside <see cref="ICommandErrorMessageProvider"/> to let writers
/// style individual message segments. The plain-text message should remain available through
/// <see cref="ICommandErrorMessageProvider.GetMessage"/>.
/// </remarks>
public interface ISegmentedCommandErrorMessageProvider
{
    /// <summary>
    /// Gets the segmented message for a command-line error.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <returns>The segmented message.</returns>
    CommandErrorMessage GetMessageParts(CommandErrorContext context);
}
