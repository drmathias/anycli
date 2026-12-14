// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using Spectre.Console;

namespace AnyCli.SpectreConsole;

/// <summary>
/// Writes command-line errors using Spectre.Console styling to standard error.
/// </summary>
/// <param name="options">
/// The error output options, or <see langword="null"/> to use defaults.
/// </param>
public sealed class SpectreCommandErrorWriter(SpectreErrorOptions? options = null) :
    ICommandErrorWriter,
    ISegmentedCommandErrorWriter
{
    private readonly SpectreErrorOptions _options = options ?? new SpectreErrorOptions();

    /// <summary>
    /// Initializes a new instance of the <see cref="SpectreCommandErrorWriter"/> class.
    /// </summary>
    public SpectreCommandErrorWriter() : this(null)
    {
    }

    /// <inheritdoc/>
    public ValueTask WriteAsync(
        CommandErrorContext context,
        string message,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();

        var console = context.GetAnsiConsole(WritingTo.Error);
        console.Write(new Text(message, _options.ErrorStyle));
        console.WriteLine();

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

        var console = context.GetAnsiConsole(WritingTo.Error);

        foreach (var part in message.Parts)
        {
            var style = part.Kind switch
            {
                CommandErrorMessagePartKind.SuggestionValue => _options.SuggestionValueStyle,
                CommandErrorMessagePartKind.SuggestionLabel => _options.SuggestionLabelStyle,
                _ => _options.ErrorStyle,
            };

            console.Write(new Text(part.Text, style));
        }

        console.WriteLine();

        return ValueTask.CompletedTask;
    }
}
