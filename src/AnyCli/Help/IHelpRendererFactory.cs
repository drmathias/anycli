// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Help;

/// <summary>
/// Creates a help renderer from the configured help formatting services.
/// </summary>
public interface IHelpRendererFactory
{
    /// <summary>
    /// Creates a help renderer.
    /// </summary>
    /// <param name="context">The configured help formatting services.</param>
    /// <returns>The help renderer.</returns>
    IHelpRenderer Create(HelpRendererContext context);
}
