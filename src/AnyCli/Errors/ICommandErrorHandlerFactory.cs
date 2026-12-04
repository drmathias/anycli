// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// Creates a command-line error handler from the configured error handling services.
/// </summary>
public interface ICommandErrorHandlerFactory
{
    /// <summary>
    /// Creates a command-line error handler.
    /// </summary>
    /// <param name="context">The configured error handling services.</param>
    /// <returns>The error handler.</returns>
    ICommandErrorHandler Create(CommandErrorHandlerContext context);
}
