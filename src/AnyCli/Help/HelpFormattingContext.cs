// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Help;

internal sealed record HelpFormattingContext(
    IServiceProvider? ServiceProvider,
    HelpRendererContext Help);
