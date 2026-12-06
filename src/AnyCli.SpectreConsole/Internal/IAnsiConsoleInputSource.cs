// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using Spectre.Console;

namespace AnyCli.SpectreConsole;

internal interface IAnsiConsoleInputSource
{
    IAnsiConsoleInput AnsiInput { get; }
}
