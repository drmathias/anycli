---
title: Changelog and release notes
description: Release history, highlights, and breaking changes for stable versions of the AnyCLI .NET command-line framework.
_disableToc: true
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Changelog

All notable changes to AnyCLI are documented here. Only stable releases are listed.

## v2.2.0
**30 December 2026**

### Highlights in v2.2.0

- Enums now list [allowed values](guides/hint-values.md) in help output

### Added in v2.2.0

- `[HintValues]` attribute for providing hints for argument and option values in help output. An `IsExhaustive` property is included and can be set to true when defining a closed set of accepted values
- Default and Spectre.Console help renderers display allowed enum values automatically
- Spectre.Console help styling options for default and value-list labels, values, and separators: `DefaultLabelStyle`, `DefaultValueStyle`, `DefaultValueSeparatorStyle`, `HintLabelStyle`, `HintValuesStyle`, and `HintValuesSeparatorStyle`
- `IHelpTextProvider.GetHintValuesLabel()` and `IHelpTextProvider.GetAllowedValuesLabel()`
- `HelpTextResourceKeys.HintValues` and `HelpTextResourceKeys.AllowedValues`, with translations for all shipped cultures

### Changed in v2.2.0

- Default Spectre.Console `OptionsPlaceholderStyle` and `OptionStyle` changed to `Color.Olive`. Using the same color for the options placeholder and option syntax visually groups them, consistent with the existing argument styling.

## v2.1.4
**20 December 2026**

- Default help formatter now displays `true`/`false` in lowercase, aligning with how enum values are lowercased for display

## v2.1.3
**16 December 2026**

- Marked `CommandError` obsolete - custom implementations are discouraged

## v2.1.2
**15 December 2026**

- Fixes AnyCli.SpectreConsole convenience extension method `UseSpectreHelpRenderer` signature. Now accepts `SpectreHelpOptions` as intended, instead of `Action<SpectreHelpOptions>`.

## v2.1.1
**14 December 2026**

### Highlights in v2.1.1

  - Invocation time reduced ~50% to 540.957 ns with allocations reduced from 1360B to 416B
  - Improved cold start performance by ~30%

## v2.1.0
**14 December 2026**

### Highlights in v2.1.0

- Suggestions are now included in error messages for command and options typos; see [configure typo suggestions](guides/configure-typo-suggestions.md)

### Added in v2.1.0

- Default error suggestions for commands and options
- `SuggestionOptions.MaxSuggestions` can control how many suggestions are displayed and the matching algorithm can be customised with a custom `ISuggestionMatcher`

### Deprecated

- `UnknownCommandError.AvailableCommands` and `MissingSubcommandError.AvailableCommands`. These properties will be removed in the next major release. Use `UnknownCommandError.ValidCandidates` and `MissingSubcommandError.ValidCandidates` instead.

## v2.0.1
**08 December 2026**

- Symbols for analyzers projects are now packed

## v2.0.0
**06 December 2026**

### Highlights in v2.0.0

- Added one [dependency injection scope](getting-started/dependency-injection.md) per `RunAsync` call when the configured provider exposes `IServiceScopeFactory`
- Added `AnyCli.Testing` and `AnyCli.SpectreConsole.Testing` packages; see [testing a CLI app](guides/test-an-anycli-application.md)
- Reworked the Spectre.Console adapter around application-level console options and to provide a clearer mental model
- Replaced exposed service providers on help and error contexts with factory interfaces
- Added lower-bound dependency versions per target framework

### Added in v2.0.0

- Support for scoped dependency lifetimes
- `AnyCli.Testing` package with `CliTestHarness`, that can capture and coordinate input, output and error streams
- `AnyCli.SpectreConsole.Testing` package with a purpose-built `SpectreCliTestHarness` that supports Spectre.Console input and output
- `IHelpRendererFactory` and `UseRendererFactory`
- `ICommandErrorHandlerFactory` and `UseHandlerFactory`
- `ConfigureSpectreConsole` builder extensions for configuring application-wide Spectre.Console options
- `WritingTo` and `GetAnsiConsole(WritingTo)` for command, help, interceptor and error contexts
- `net10.0` package dependency on `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.0

### Changed in v2.0.0

- Help and error contexts no longer expose `ServiceProvider`; type-based factories are resolved from the active service provider when one is configured (the per-run scope when `IServiceScopeFactory` is available), falling back to a public parameterless constructor
- `CommandErrorContext.Console` is now `IConsoleWriter`, allowing error handling to access both standard output and standard error
- Spectre.Console options are now application-level settings configured with `ConfigureSpectreConsole`
- `SpectreConsoleOptions.Interactive` now defaults to `InteractionSupport.Detect`
- Spectre console instances are cached per writer and options

### Breaking changes

- Removed the `AnsiConsole` properties from command, help, interceptor and error contexts; use `GetAnsiConsole(WritingTo)` instead
- Removed `SpectreConsoleAdapter.Create(IConsole)` and `SpectreConsoleAdapter.CreateError(IConsole)`. These methods are no longer required; configure Spectre options with `ConsoleAppBuilder.ConfigureSpectreConsole` instead
- Removed `SpectreErrorOptions.ConsoleOptions`; configure Spectre options with `ConsoleAppBuilder.ConfigureSpectreConsole` instead
- Removed `SpectreConsoleOptions.ForTesting`; use `AnyCli.SpectreConsole.Testing`
- Removed `ServiceProvider` from `HelpRendererContext` and `CommandErrorHandlerContext`; inherit `IHelpRendererFactory` and `ICommandErrorHandlerFactory` respectively and use constructor injection

## v1.0.1
**02 December 2026**

- Enabled runtime async when targeting .NET 11

## v1.0.0
**01 December 2026**

Initial stable release. Thanks to all who provided feedback. From here on, Semantic Versioning will be followed.

### Highlights in v1.0.0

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
