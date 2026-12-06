// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

using AnyCli.Commands.Metadata;

using Spectre.Console;

namespace AnyCli.SpectreConsole;

/// <summary>
/// Creates <see cref="IAnsiConsole"/> instances that write to AnyCLI output writers.
/// </summary>
public static class SpectreConsoleAdapter
{
    private static readonly ConditionalWeakTable<
        IConsole,
        ConcurrentDictionary<SpectreConsoleOptions, AnsiConsolePair>> CommandConsoles = [];
    private static readonly ConditionalWeakTable<
        IConsoleWriter,
        ConcurrentDictionary<SpectreConsoleOptions, AnsiConsolePair>> WriterConsoles = [];
    private static readonly ConditionalWeakTable<
        IOutputWriter,
        ConcurrentDictionary<SpectreConsoleOptions, IAnsiConsole>> OutputConsoles = [];
    private static readonly ConditionalWeakTable<
        IOutputWriter,
        ConcurrentDictionary<SpectreConsoleOptions, IAnsiConsole>> ErrorConsoles = [];

    /// <summary>
    /// Creates an ANSI console that writes to the specified output writer.
    /// </summary>
    /// <param name="writer">The output writer to write to.</param>
    /// <param name="options">The console options, or <see langword="null"/> to use defaults.</param>
    /// <returns>A new <see cref="IAnsiConsole"/>.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="writer"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    /// Raw <see cref="IOutputWriter.Write(string)"/> and
    /// <see cref="IOutputWriter.WriteLine(string)"/> calls still write directly to
    /// <paramref name="writer"/>, so they can be mixed with ANSI output.
    /// </remarks>
    public static IAnsiConsole Create(IOutputWriter writer, SpectreConsoleOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(writer);
        options ??= SpectreConsoleOptions.Default;

        return AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = options.Ansi,
            ColorSystem = options.ColorSystem,
            Interactive = options.Interactive,
            Out = new AnsiConsoleOutput(new OutputWriterTextWriter(writer)),
        });
    }

    extension(CommandContext context)
    {
        /// <summary>
        /// Gets the ANSI console for the requested standard stream.
        /// </summary>
        /// <param name="destination">The stream to write to.</param>
        /// <returns>The ANSI console for the requested stream.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="destination"/> is not a supported stream.
        /// </exception>
        public IAnsiConsole GetAnsiConsole(WritingTo destination) =>
            GetCommandConsoles(context.Console, context.Application).Get(destination);
    }

    extension(HelpContext context)
    {
        /// <summary>
        /// Gets the ANSI console for the requested standard stream.
        /// </summary>
        /// <param name="destination">The stream to write to.</param>
        /// <returns>The ANSI console for the requested stream.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="destination"/> is not a supported stream.
        /// </exception>
        public IAnsiConsole GetAnsiConsole(WritingTo destination) =>
            GetWriterConsoles(context.Console, context.Application).Get(destination);
    }

    extension(CommandErrorContext context)
    {
        /// <summary>
        /// Gets the ANSI console for the requested standard stream.
        /// </summary>
        /// <param name="destination">The stream to write to.</param>
        /// <returns>The ANSI console for the requested stream.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="destination"/> is not a supported stream.
        /// </exception>
        public IAnsiConsole GetAnsiConsole(WritingTo destination) =>
            GetWriterConsoles(context.Console, context.Application).Get(destination);
    }

    private static AnsiConsolePair GetCommandConsoles(
        IConsole console,
        ApplicationInfo application)
    {
        var options = GetOptions(application);

        return CommandConsoles
            .GetValue(console, static _ => new())
            .GetOrAdd(
                options,
                static (consoleOptions, commandConsole) =>
                {
                    var output = GetOutputConsole(commandConsole.Output, consoleOptions);
                    if (commandConsole is IAnsiConsoleInputSource inputSource)
                    {
                        output = new InputAnsiConsole(output, inputSource.AnsiInput);
                    }

                    return new AnsiConsolePair(
                        output,
                        GetErrorConsole(commandConsole.Error, consoleOptions));
                },
                console);
    }

    private static AnsiConsolePair GetWriterConsoles(
        IConsoleWriter console,
        ApplicationInfo application)
    {
        var options = GetOptions(application);

        return WriterConsoles
            .GetValue(console, static _ => new())
            .GetOrAdd(
                options,
                static (consoleOptions, consoleWriter) => new AnsiConsolePair(
                    GetOutputConsole(consoleWriter.Output, consoleOptions),
                    GetErrorConsole(consoleWriter.Error, consoleOptions)),
                console);
    }

    private static SpectreConsoleOptions GetOptions(ApplicationInfo application) =>
        application.Features.Get<SpectreConsoleOptions>() ?? SpectreConsoleOptions.Default;

    private static IAnsiConsole GetOutputConsole(
        IOutputWriter writer,
        SpectreConsoleOptions options) =>
        OutputConsoles
            .GetValue(writer, static _ => new())
            .GetOrAdd(options, static (consoleOptions, outputWriter) =>
                Create(outputWriter, consoleOptions), writer);

    private static IAnsiConsole GetErrorConsole(
        IOutputWriter writer,
        SpectreConsoleOptions options) =>
        ErrorConsoles
            .GetValue(writer, static _ => new())
            .GetOrAdd(options, static (consoleOptions, errorWriter) =>
                Create(errorWriter, consoleOptions), writer);
}
