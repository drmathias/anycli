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

AnyCLI is a typed, performant and Native-AOT ready command-line framework for .NET 10 and 11. At its core it provides command, argument and option parsing, built-in help and structured errors, first-class localization support with out-of-the-box translations for seven languages, provider-agnostic DI support, and so much more.

<table>
  <tbody>
    <tr>
      <td><img src="images/dotexample-help-en.png" alt="English help output for dotexample" width="100%"></td>
      <td><img src="images/dotexample-spectre-custom-es.png" alt="Spanish help output for dotexample" width="100%"></td>
    </tr>
  </tbody>
</table>

## Packages

| Package | NuGet | Details |
| --- | --- | --- |
| [`AnyCli`](https://www.nuget.org/packages/AnyCli) | [![NuGet](https://img.shields.io/nuget/vpre/AnyCli?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli) [![Downloads](https://img.shields.io/nuget/dt/AnyCli?label=downloads)](https://www.nuget.org/packages/AnyCli) | Core framework for building CLI applications. |
| [`AnyCli.Testing`](https://www.nuget.org/packages/AnyCli.Testing) | [![NuGet](https://img.shields.io/nuget/vpre/AnyCli.Testing?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli.Testing) [![Downloads](https://img.shields.io/nuget/dt/AnyCli.Testing?label=downloads)](https://www.nuget.org/packages/AnyCli.Testing) | Test utilities for AnyCLI applications. |
| [`AnyCli.SpectreConsole`](https://www.nuget.org/packages/AnyCli.SpectreConsole) | [![NuGet](https://img.shields.io/nuget/vpre/AnyCli.SpectreConsole?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli.SpectreConsole) [![Downloads](https://img.shields.io/nuget/dt/AnyCli.SpectreConsole?label=downloads)](https://www.nuget.org/packages/AnyCli.SpectreConsole) | Styled output, tables, markup, and rich rendering capabilities. |
| [`AnyCli.SpectreConsole.Testing`](https://www.nuget.org/packages/AnyCli.SpectreConsole.Testing) | [![NuGet](https://img.shields.io/nuget/vpre/AnyCli.SpectreConsole.Testing?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli.SpectreConsole.Testing) [![Downloads](https://img.shields.io/nuget/dt/AnyCli.SpectreConsole.Testing?label=downloads)](https://www.nuget.org/packages/AnyCli.SpectreConsole.Testing) | Test utilities for AnyCLI applications that use the Spectre.Console adapter. |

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

## Why use AnyCLI?

AnyCLI is built around a deliberate balance between performance and utility. Common operations stay small and predictable, while help, errors, parameter binding, localization, and output rendering are available out of the box.

With AnyCLI, every major behavior is extensible. The help renderer, error handler, message provider, console writer, parameter parsers, interceptors, and service resolution can be replaced to fit the application.

AnyCLI is a good fit for:

- Command-line applications that need predictable parsing and clear failure modes.
- Tools where startup, allocation, and command dispatch cost matter.
- Applications that need help and error messages localized from day one.
- Projects that want Native AOT support without giving up a conventional .NET programming model.
- Tools that need rich terminal output while keeping a plain-text fallback available.

## Features

### Commands and parameters

Commands are ordinary .NET classes, and their parameters are plain objects. Commands can be synchronous or asynchronous, with or without typed parameters. They can be nested into groups or own subcommands, and parameters support required, optional, variadic, repeated, collection, and defaulted values. Positional arguments, named options, short aliases, grouped flags, enums, custom synchronous and asynchronous parsers, and custom default value providers are all supported.

### Global options

Global options are declared once and inherited by every command. They can appear before or after the command name.

### Exit codes and cancellation

Commands can return strongly typed exit codes. Asynchronous commands, parsers, default value providers, and interceptors can observe cancellation.

### Dependency injection and interceptors

Commands and framework services support dependency injection, including one scoped lifetime per command run. Interceptors can run shared logic before and after command execution for logging, timing, validation, or setup.

### Help and structured errors

Help output is available by default and can be replaced. Parameter descriptions and default value display text are configurable, and failures are represented as structured errors with configurable handlers, messages, output writers, and exit codes.

### Localization, out of the box

Help headings, built-in option descriptions, and error messages are localized for seven languages. Application descriptions can be localized in the same way, and UI and formatting cultures can be configured independently.

<table>
  <thead>
    <tr>
      <th>English</th>
      <th>Spanish</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><img src="images/dotexample-help-en.png" alt="English help output for dotexample" width="100%"></td>
      <td><img src="images/dotexample-help-es.png" alt="Spanish help output for dotexample" width="100%"></td>
    </tr>
  </tbody>
</table>

### Performance and Native AOT

AnyCLI supports Native AOT and trimming. The common parsing and dispatch path is designed to stay small and allocation-light.

### Spectre.Console adapter

The optional Spectre.Console adapter adds rich output, tables, panels, markup, and styled error rendering. Plain console output remains available when rich rendering is not needed.

<table>
  <thead>
    <tr>
      <th>Default styling</th>
      <th>Custom styling</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><img src="images/dotexample-spectre-default-en.png" alt="English root help with default Spectre.Console styling" width="100%"></td>
      <td><img src="images/dotexample-spectre-custom-en.png" alt="English root help with custom Spectre.Console styling" width="100%"></td>
    </tr>
    <tr>
      <td><img src="images/dotexample-spectre-default-command-en.png" alt="English command help with default Spectre.Console styling" width="100%"></td>
      <td><img src="images/dotexample-spectre-custom-command-en.png" alt="English command help with custom Spectre.Console styling" width="100%"></td>
    </tr>
  </tbody>
</table>

## Next

- [Getting started](getting-started/your-first-cli-app.md)
- [Comparison with other CLI frameworks](comparison/other-cli-frameworks.md)
- [Benchmarks](comparison/benchmarks.md)
