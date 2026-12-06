// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.SpectreConsole;

/// <summary>
/// Identifies the standard stream to write to.
/// </summary>
public enum WritingTo
{
    /// <summary>
    /// Write to standard output.
    /// </summary>
    Output,

    /// <summary>
    /// Write to standard error.
    /// </summary>
    Error,
}
