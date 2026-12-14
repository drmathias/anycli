// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// Provides the values that would have been accepted for an error.
/// </summary>
/// <remarks>
/// Implement this interface on a <see cref="CommandError"/> to supply the candidates used for
/// typo suggestions.
/// </remarks>
public interface ICommandErrorCandidateSource
{
    /// <summary>
    /// Gets the values that would have been accepted.
    /// </summary>
    IReadOnlyList<string> ValidCandidates { get; }
}
