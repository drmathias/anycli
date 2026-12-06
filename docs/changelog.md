---
_disableToc: true
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Changelog

All notable changes to AnyCLI are documented here. Only stable releases are listed.

## v1.0.1
**02 December 2026**

- Enabled runtime async when targeting .NET 11

## v1.0.0
**01 December 2026**

Initial stable release. Thanks to all who provided feedback. From here on, Semantic Versioning will be followed.

#### Highlights

- `AnyCli` and `AnyCli.SpectreConsole` packages
- Command registration and execution
- Required, optional, variadic, collection, and defaulted parameters
- Nested command groups and executable commands with subcommands
- Help and error handling
- Localization support with built-in translations for: English, French, German, Spanish, Brazilian Portuguese, Italian, and Dutch
- DI support
- Custom value parsers
- Custom default value providers
- Command interceptor middleware
- Typed exit codes
- Typed global options
- Typed positional arguments and named options
