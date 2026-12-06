// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using AnyCli.Console;
using AnyCli.Testing;

using Spectre.Console;

namespace AnyCli.SpectreConsole.Testing;

/// <summary>
/// Provides a test console with observable output and coordinated Spectre.Console input.
/// </summary>
/// <remarks>
/// Output and line input come from <see cref="CliTestHarness"/>. Use <see cref="AnsiInput"/>
/// for Spectre.Console prompt input and <see cref="CliTestHarness.Input"/> for
/// <see cref="IInputReader"/> input.
/// </remarks>
public sealed class SpectreCliTestHarness : CliTestHarness, IAnsiConsoleInputSource
{
    /// <summary>
    /// Gets the input queue for Spectre.Console prompts.
    /// </summary>
    public TestAnsiConsoleInput AnsiInput { get; } = new();

    /// <summary>
    /// Gets deterministic Spectre.Console options for this test console.
    /// </summary>
    /// <remarks>
    /// The options force deterministic ANSI output and enable interactive mode. Input is supplied
    /// by this console through <see cref="AnsiInput"/>.
    /// </remarks>
    public DeterministicSpectreConsoleOptions SpectreOptions => new();

    IAnsiConsoleInput IAnsiConsoleInputSource.AnsiInput => AnsiInput;

    /// <inheritdoc/>
    public override bool FailOnInputRead
    {
        get => base.FailOnInputRead && AnsiInput.FailOnInputRead;
        set
        {
            base.FailOnInputRead = value;
            AnsiInput.FailOnInputRead = value;
        }
    }

    /// <inheritdoc/>
    public override int InputReadCount => base.InputReadCount + AnsiInput.ReadCount;

    /// <inheritdoc/>
    public override void Dispose()
    {
        AnsiInput.Dispose();
        base.Dispose();
    }
}
