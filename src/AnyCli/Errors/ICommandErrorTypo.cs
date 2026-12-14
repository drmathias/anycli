// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// Provides the token that was not recognized for an error.
/// </summary>
/// <remarks>
/// Implement this interface on a <see cref="CommandError"/> to opt into typo suggestions.
/// </remarks>
public interface ICommandErrorTypo
{
    /// <summary>
    /// Gets the token that was not recognized.
    /// </summary>
    string Typo { get; }
}
