---
title: "Build .NET CLIs: AOT, Spectre.Console, DI & Testing"
description: Source-generated, reflection-free .NET command-line framework with typed parameters, localization, and built-in test harness.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# AnyCLI


[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/drmathias/anycli/blob/main/LICENSES/MIT.txt)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/)
[![.NET 11](https://img.shields.io/badge/.NET-11-512BD4)](https://dotnet.microsoft.com/)
[![AOT Ready](https://img.shields.io/badge/AOT%20Ready-00AF00)](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
[![GitHub Stars](https://img.shields.io/github/stars/drmathias/anycli?label=GitHub%20Stars)](https://github.com/drmathias/anycli)

AnyCLI is a source-generated, Native AOT-ready command-line framework for C# and .NET 10 and 11. It binds typed positional arguments and named options at compile time with no runtime reflection, and includes built-in help, structured errors with "did you mean" suggestions, provider-agnostic dependency injection, an end-to-end testing harness, an AOT-compatible Spectre.Console adapter, and out-of-the-box localization in English, French, German, Spanish, Brazilian Portuguese, Italian, and Dutch.

<p>
  <img src="images/dotdeploy-help.gif" alt="AnyCLI help output for the release command across default, Spectre.Console, and custom styles" width="100%">
</p>

## Packages

| Package | NuGet | Details |
| --- | --- | --- |
| [`AnyCli`](https://www.nuget.org/packages/AnyCli) | [![AnyCli on NuGet](https://img.shields.io/nuget/v/AnyCli?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli) [![AnyCli downloads](https://img.shields.io/nuget/dt/AnyCli?label=downloads)](https://www.nuget.org/packages/AnyCli) | Core framework for building CLI applications. |
| [`AnyCli.Testing`](https://www.nuget.org/packages/AnyCli.Testing) | [![AnyCli.Testing on NuGet](https://img.shields.io/nuget/v/AnyCli.Testing?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli.Testing) [![AnyCli.Testing downloads](https://img.shields.io/nuget/dt/AnyCli.Testing?label=downloads)](https://www.nuget.org/packages/AnyCli.Testing) | Test utilities for AnyCLI applications. |
| [`AnyCli.SpectreConsole`](https://www.nuget.org/packages/AnyCli.SpectreConsole) | [![AnyCli.SpectreConsole on NuGet](https://img.shields.io/nuget/v/AnyCli.SpectreConsole?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli.SpectreConsole) [![AnyCli.SpectreConsole downloads](https://img.shields.io/nuget/dt/AnyCli.SpectreConsole?label=downloads)](https://www.nuget.org/packages/AnyCli.SpectreConsole) | Native AOT-compatible Spectre.Console adapter for styled output, tables, markup, and rich help and error rendering. |
| [`AnyCli.SpectreConsole.Testing`](https://www.nuget.org/packages/AnyCli.SpectreConsole.Testing) | [![AnyCli.SpectreConsole.Testing on NuGet](https://img.shields.io/nuget/v/AnyCli.SpectreConsole.Testing?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli.SpectreConsole.Testing) [![AnyCli.SpectreConsole.Testing downloads](https://img.shields.io/nuget/dt/AnyCli.SpectreConsole.Testing?label=downloads)](https://www.nuget.org/packages/AnyCli.SpectreConsole.Testing) | Test utilities for AnyCLI applications that use the Spectre.Console adapter. |

Install the core package:

```bash
dotnet add package AnyCli
```

Add the Spectre.Console adapter when you want rich rendering:

```bash
dotnet add package AnyCli.SpectreConsole
```

### Minimal example

```csharp
using AnyCli.Commands.Execution;
using AnyCli.Commands.Registration;
using AnyCli.Parameters.Arguments;

var app = ConsoleAppBuilder.Create()
    .WithName("demo")
    .ConfigureCommands(commands => commands
        .AddCommand<GreetCommand, GreetParameters>("greet"))
    .Build();

return await app.RunAsync(args);

public sealed partial record GreetParameters
{
    [Argument(0)]
    public required string Name { get; init; }
}

public sealed class GreetCommand : ICommand<GreetParameters>
{
    public int Execute(CommandContext context, GreetParameters parameters)
    {
        context.Console.Output.WriteLine($"Hello, {parameters.Name}!");
        return 0;
    }
}
```

`GreetParameters` is declared `partial` so AnyCLI's Roslyn source generator can emit the argument parser and binder at compile time. There is no runtime reflection on the parsing path, and configuration mistakes are caught as [compiler diagnostics](reference/diagnostics.md) before you run the app.

Evaluating .NET CLI frameworks? Read the [framework comparison](comparison/other-cli-frameworks.md), inspect the [benchmarks](comparison/benchmarks.md), or start with the [getting started tutorial](getting-started/your-first-cli-app.md).

## Why use AnyCLI?

AnyCLI is built around a deliberate balance between performance and utility. Common operations stay small and predictable, while help, errors, parameter binding, localization, testing, and output rendering are available out of the box.

With AnyCLI, every major behavior is extensible. The help renderer, error handler, message provider, console writer, parameter parsers, interceptors, and service resolution can be replaced to fit the application.

AnyCLI is a good fit for:

- Command-line applications that need predictable parsing and clear failure modes.
- Tools where startup, allocation, and command dispatch cost matter.
- Projects that want Native AOT and trimming without giving up a conventional .NET programming model or Spectre.Console rendering.
- Applications that need help and error messages localized from day one.
- Teams that want fast, deterministic end-to-end tests for commands, output streams, and interactive prompts.

## Features

### Commands and parameters

Commands are ordinary .NET classes, and their parameters are plain objects. Commands can be synchronous or asynchronous, with or without typed parameters. They can be nested into groups or own subcommands, and parameters support required, optional, variadic, repeated, collection, and defaulted values. Positional arguments, named options, short aliases, grouped flags, enums, custom synchronous and asynchronous parsers, and custom default value providers are all supported.

### Global options

Global options are declared once and inherited by every command. They can appear before or after the command name.

### Exit codes and cancellation

Commands can return strongly typed exit codes. Asynchronous commands, parsers, default value providers, and interceptors can observe cancellation.

### Dependency injection and interceptors

Commands and framework services support dependency injection through any `IServiceProvider`, including one scoped lifetime per command run when `IServiceScopeFactory` is available. Interceptors run shared logic before and after command execution for logging, timing, validation, or setup.

### Help and structured errors

Help output is available by default and can be replaced. Parameter descriptions, default value display text, and allowed or hint values are configurable, and failures are represented as structured errors with configurable handlers, messages, output writers, and exit codes. Mistyped command and option names receive "did you mean" suggestions by default, and the matching algorithm can be replaced.

<table>
  <thead>
    <tr>
      <th>Allowed and hint values</th>
      <th>Structured errors with suggestions</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><img src="images/hint-values.png" alt="AnyCLI help output showing enum allowed values and attribute-defined hint values" width="100%"></td>
      <td><img src="images/suggest-typos-styled.png" alt="AnyCLI command-line errors with styled did-you-mean suggestions" width="100%"></td>
    </tr>
  </tbody>
</table>

### Localization, out of the box

Help headings, built-in option descriptions, and error messages are localized for English, French, German, Spanish, Brazilian Portuguese, Italian, and Dutch. Application descriptions can be localized in the same way, and UI and formatting cultures can be configured independently.

<table>
  <thead>
    <tr>
      <th>English</th>
      <th>Spanish</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><img src="images/dotexample-help-en.png" alt="AnyCLI English root help output" width="100%"></td>
      <td><img src="images/dotexample-help-es.png" alt="AnyCLI Spanish root help output" width="100%"></td>
    </tr>
  </tbody>
</table>

### Performance and Native AOT

<!-- performance-summary:start -->
AnyCLI supports Native AOT and trimming across both the core package and the Spectre.Console adapter. On the repository benchmark suite, in-process command invocation runs in under one microsecond (~505 ns). Native AOT cold start takes ~14.2 ms. See the [benchmarks](comparison/benchmarks.md) for full details.
<!-- performance-summary:end -->

### Spectre.Console adapter

The optional `AnyCli.SpectreConsole` adapter is Native AOT-compatible and adds rich output, tables, panels, markup, and styled help and error rendering. Plain console output remains available when rich rendering is not needed.

<table>
  <thead>
    <tr>
      <th>Default styling</th>
      <th>Custom styling</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><img src="images/dotexample-spectre-default-en.png" alt="AnyCLI root help with default Spectre.Console styling" width="100%"></td>
      <td><img src="images/dotexample-spectre-custom-en.png" alt="AnyCLI root help with custom Spectre.Console styling" width="100%"></td>
    </tr>
    <tr>
      <td><img src="images/dotexample-spectre-default-command-en.png" alt="AnyCLI command help with default Spectre.Console styling" width="100%"></td>
      <td><img src="images/dotexample-spectre-custom-command-en.png" alt="AnyCLI command help with custom Spectre.Console styling" width="100%"></td>
    </tr>
  </tbody>
</table>

### End-to-end testing

`AnyCli.Testing` and `AnyCli.SpectreConsole.Testing` provide in-process harnesses (`CliTestHarness` and `SpectreCliTestHarness`) for testing commands, stdout/stderr, exit codes, and interactive prompts with xUnit, NUnit, MSTest, or TUnit. See [Test a CLI application](guides/test-an-anycli-application.md).

## Next

- [Getting started](getting-started/your-first-cli-app.md)
- [Comparison with other CLI frameworks](comparison/other-cli-frameworks.md)
- [Benchmarks](comparison/benchmarks.md)
