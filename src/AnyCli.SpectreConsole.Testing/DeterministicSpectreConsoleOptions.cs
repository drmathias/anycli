// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using Spectre.Console;

namespace AnyCli.SpectreConsole.Testing;

/// <summary>
/// Configures deterministic Spectre.Console output for tests.
/// </summary>
/// <remarks>
/// ANSI output and the standard color system are forced.
/// </remarks>
public sealed record DeterministicSpectreConsoleOptions : SpectreConsoleOptions
{
    /// <summary>
    /// Initializes deterministic console options.
    /// </summary>
    public DeterministicSpectreConsoleOptions()
    {
        Ansi = AnsiSupport.Yes;
        ColorSystem = ColorSystemSupport.Standard;
        Interactive = InteractionSupport.Yes;
    }
}
