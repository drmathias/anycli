// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using Spectre.Console;

namespace AnyCli.SpectreConsole;

internal sealed class AnsiConsolePair(IAnsiConsole output, IAnsiConsole error)
{
    public IAnsiConsole Get(WritingTo destination) =>
        destination switch
        {
            WritingTo.Output => output,
            WritingTo.Error => error,
            _ => throw new ArgumentOutOfRangeException(nameof(destination)),
        };
}
