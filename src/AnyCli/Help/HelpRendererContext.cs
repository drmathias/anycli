// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Help;

/// <summary>
/// Provides the configured services used to create a help renderer.
/// </summary>
/// <param name="TextProvider">The configured help text provider.</param>
/// <param name="ValueFormatter">The configured help value formatter.</param>
/// <param name="Localization">The configured localization options.</param>
public sealed record HelpRendererContext(
    IHelpTextProvider TextProvider,
    IHelpValueFormatter ValueFormatter,
    LocalizationOptions Localization);
