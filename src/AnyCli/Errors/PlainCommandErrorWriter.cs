// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// Writes command-line errors as plain text without styling.
/// </summary>
public sealed class PlainCommandErrorWriter : ICommandErrorWriter, ISegmentedCommandErrorWriter
{
    /// <inheritdoc/>
    public ValueTask WriteAsync(
        CommandErrorContext context,
        string message,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();

        context.Console.Error.WriteLine(message);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask WriteAsync(
        CommandErrorContext context,
        CommandErrorMessage message,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();

        context.Console.Error.WriteLine(message.Text);
        return ValueTask.CompletedTask;
    }
}
