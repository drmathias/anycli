// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// Writes segmented command-line error messages.
/// </summary>
/// <remarks>
/// Implement this interface alongside <see cref="ICommandErrorWriter"/> to style individual
/// message segments.
/// </remarks>
public interface ISegmentedCommandErrorWriter
{
    /// <summary>
    /// Writes a segmented command-line error message.
    /// </summary>
    /// <param name="context">The error context.</param>
    /// <param name="message">The segmented message.</param>
    /// <param name="cancellationToken">The cancellation token for the current invocation.</param>
    /// <returns>A task that completes when the message has been written.</returns>
    ValueTask WriteAsync(
        CommandErrorContext context,
        CommandErrorMessage message,
        CancellationToken cancellationToken);
}
