// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

using AnyCli.Commands.Metadata;

using Spectre.Console;

namespace AnyCli.SpectreConsole;

/// <summary>
/// Creates <see cref="IAnsiConsole"/> instances that write to AnyCli output writers.
/// </summary>
public static class SpectreConsoleAdapter
{
    private static readonly ConditionalWeakTable<
        IConsole,
        ConcurrentDictionary<SpectreConsoleOptions, IAnsiConsoleWriter>> CommandWriters = [];
    private static readonly ConditionalWeakTable<
        IConsoleWriter,
        ConcurrentDictionary<SpectreConsoleOptions, IAnsiConsoleWriter>> ConsoleWriters = [];
    private static readonly ConditionalWeakTable<
        IOutputWriter,
        ConcurrentDictionary<SpectreConsoleOptions, IAnsiConsoleErrorWriter>> ErrorWriters = [];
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
        options ??= new SpectreConsoleOptions();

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
        /// Gets the ANSI consoles for the command's standard output and error.
        /// </summary>
        /// <remarks>
        /// The console instances and writer wrapper are shared by the underlying writers and
        /// configured application options.
        /// </remarks>
        public IAnsiConsoleWriter AnsiConsole =>
            GetCommandConsoleWriter(context.Console, context.Application);
    }

    extension(HelpContext context)
    {
        /// <summary>
        /// Gets the ANSI consoles for the help context's standard output and error.
        /// </summary>
        /// <remarks>
        /// The console instances and writer wrapper are shared by the underlying writers and
        /// configured application options.
        /// </remarks>
        public IAnsiConsoleWriter AnsiConsole =>
            GetConsoleWriter(context.Console, context.Application);
    }

    extension(CommandErrorContext context)
    {
        /// <summary>
        /// Gets the ANSI console for the error context's standard error.
        /// </summary>
        /// <remarks>
        /// The console instance and writer wrapper are shared by the underlying writer and
        /// configured application options.
        /// </remarks>
        public IAnsiConsoleErrorWriter AnsiConsole =>
            GetErrorWriter(context.Console.Error, context.Application);
    }

    private static IAnsiConsoleWriter GetCommandConsoleWriter(
        IConsole console,
        ApplicationInfo application)
    {
        var options = GetOptions(application);

        return CommandWriters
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

                    return new AnsiConsoleWriter(output, GetErrorConsole(commandConsole.Error, consoleOptions));
                },
                console);
    }

    private static IAnsiConsoleWriter GetConsoleWriter(
        IConsoleWriter console,
        ApplicationInfo application)
    {
        var options = GetOptions(application);

        return ConsoleWriters
            .GetValue(console, static _ => new())
            .GetOrAdd(
                options,
                static (consoleOptions, consoleWriter) => new AnsiConsoleWriter(
                    GetOutputConsole(consoleWriter.Output, consoleOptions),
                    GetErrorConsole(consoleWriter.Error, consoleOptions)),
                console);
    }

    private static IAnsiConsoleErrorWriter GetErrorWriter(
        IOutputWriter errorWriter,
        ApplicationInfo application)
    {
        var options = GetOptions(application);

        return ErrorWriters
            .GetValue(errorWriter, static _ => new())
            .GetOrAdd(
                options,
                static (consoleOptions, writer) => new AnsiConsoleErrorWriter(
                    GetErrorConsole(writer, consoleOptions)),
                errorWriter);
    }

    private static SpectreConsoleOptions GetOptions(ApplicationInfo application) =>
        application.Features.Get<SpectreConsoleOptions>() ?? new SpectreConsoleOptions();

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
