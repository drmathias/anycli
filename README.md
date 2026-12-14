<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

![AnyCLI](https://raw.githubusercontent.com/drmathias/anycli/main/branding/anycli-readme.png)


[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/drmathias/anycli/blob/main/LICENSES/MIT.txt)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/)
[![.NET 11](https://img.shields.io/badge/.NET-11-512BD4)](https://dotnet.microsoft.com/)
[![AOT Ready](https://img.shields.io/badge/AOT%20Ready-00AF00)](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
[![GitHub Stars](https://img.shields.io/github/stars/drmathias/anycli?label=GitHub%20Stars)](https://github.com/drmathias/anycli)

AnyCLI is a source-generated, Native AOT-ready command-line framework for C# and .NET 10 and 11 with strongly typed command parameters and no runtime reflection.

Explore the [documentation](https://drmathias.github.io/anycli/): [Getting started](https://drmathias.github.io/anycli/getting-started/your-first-cli-app.html) · [Comparing .NET CLI frameworks](https://drmathias.github.io/anycli/comparison/other-cli-frameworks.html) · [Benchmarks](https://drmathias.github.io/anycli/comparison/benchmarks.html) · [Spectre.Console adapter](https://drmathias.github.io/anycli/reference/spectre-console-adapter.html) · [Testing](https://drmathias.github.io/anycli/guides/test-an-anycli-application.html)

## Quick example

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

AnyCLI's Roslyn source generator emits the parameter parser and binder for `partial` parameter types at compile time, keeping startup fast and Native AOT-safe while catching configuration errors at build time.

## Philosophy

AnyCLI is designed to balance everyday utility with low runtime overhead. You write conventional C# command classes and typed parameter records, get help, structured errors with "did you mean" suggestions, localization, dependency injection, and testing out of the box, and can replace any part of the pipeline without giving up Native AOT compatibility. If your use case isn't supported, please open an issue.

## Packages

| Package | NuGet | Details |
| --- | --- | --- |
| [`AnyCli`](https://www.nuget.org/packages/AnyCli) | [![NuGet](https://img.shields.io/nuget/v/AnyCli?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli) [![Downloads](https://img.shields.io/nuget/dt/AnyCli?label=downloads)](https://www.nuget.org/packages/AnyCli) | Core framework for building CLI applications. |
| [`AnyCli.Testing`](https://www.nuget.org/packages/AnyCli.Testing) | [![NuGet](https://img.shields.io/nuget/v/AnyCli.Testing?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli.Testing) [![Downloads](https://img.shields.io/nuget/dt/AnyCli.Testing?label=downloads)](https://www.nuget.org/packages/AnyCli.Testing) | Test utilities for AnyCLI applications. |
| [`AnyCli.SpectreConsole`](https://www.nuget.org/packages/AnyCli.SpectreConsole) | [![NuGet](https://img.shields.io/nuget/v/AnyCli.SpectreConsole?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli.SpectreConsole) [![Downloads](https://img.shields.io/nuget/dt/AnyCli.SpectreConsole?label=downloads)](https://www.nuget.org/packages/AnyCli.SpectreConsole) | Native AOT-compatible Spectre.Console adapter for styled output, tables, markup, and rich rendering. |
| [`AnyCli.SpectreConsole.Testing`](https://www.nuget.org/packages/AnyCli.SpectreConsole.Testing) | [![NuGet](https://img.shields.io/nuget/v/AnyCli.SpectreConsole.Testing?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli.SpectreConsole.Testing) [![Downloads](https://img.shields.io/nuget/dt/AnyCli.SpectreConsole.Testing?label=downloads)](https://www.nuget.org/packages/AnyCli.SpectreConsole.Testing) | Test utilities for AnyCLI applications that use the Spectre.Console adapter. |

## Features

- Native AOT and trimming-compatible command registration and execution
- Source-generated parameter binding with no runtime reflection
- Typed positional arguments and named options
- Required, optional, variadic, collection, and defaulted parameters
- Nested command groups and executable commands with subcommands
- Custom synchronous and asynchronous value parsers
- Custom synchronous and asynchronous default value providers
- Provider-agnostic dependency injection support, including per-run scoped lifetimes
- Typed enum exit codes
- Typed global options
- Interceptor middleware
- Full async and cancellation support for commands, parsers, default value providers, and interceptors
- Fully customizable help and error handling, including "did you mean" suggestions for typos
- Built-in localization with translated help and error messages for English, French, German, Spanish, Brazilian Portuguese, Italian, and Dutch
- Configurable UI and formatting cultures
- Optional Native AOT-compatible Spectre.Console adapter for styled terminal output, help, and error messages (tables, markup, progress bars, and prompts)
- End-to-end in-process testing harnesses for plain and Spectre.Console apps

## Installation

```bash
dotnet add package AnyCli
```

For Spectre.Console integration:

```bash
dotnet add package AnyCli.SpectreConsole
```

For core test utilities:

```bash
dotnet add package AnyCli.Testing
```

For Spectre.Console test utilities:

```bash
dotnet add package AnyCli.SpectreConsole.Testing
```

## Benchmarks

<!-- benchmarks:start -->
_Environment: macOS Tahoe 26.2, Intel Core i7-9750H, 12 logical cores, .NET SDK 11.0.100, .NET 11.0.0, X64._

### Invocation

| Rank | Framework | Mean | Median | Ratio | Allocated |
| ---: | --- | ---: | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 7.068 ns | 7.058 ns | 0.007 | 0 B |
| **2** | **AnyCLI** | **958.361 ns** | **954.851 ns** | **1.000** | **1360 B** |
| 3 | XenoAtom.CommandLine | 2,065.760 ns | 2,064.374 ns | 2.156 | 2992 B |
| 4 | System.CommandLine | 3,519.043 ns | 3,510.391 ns | 3.672 | 4848 B |
| 5 | CliFx | 3,778.683 ns | 3,774.081 ns | 3.943 | 4392 B |
| 6 | Spectre.Console.Cli | 106,265.944 ns | 106,318.563 ns | 110.892 | 45646 B |

### Cold start (JIT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 58.99 ms | 58.86 ms | 0.54 |
| 2 | XenoAtom.CommandLine | 96.32 ms | 94.17 ms | 0.89 |
| 2 | System.CommandLine | 96.90 ms | 96.88 ms | 0.89 |
| **3** | **AnyCLI** | **108.70 ms** | **108.48 ms** | **1.00** |
| 3 | CliFx | 112.06 ms | 111.37 ms | 1.03 |
| 4 | Spectre.Console.Cli | 221.63 ms | 217.94 ms | 2.04 |

### Cold start (NativeAOT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | XenoAtom.CommandLine | 10.08 ms | 10.07 ms | 0.92 |
| 2 | ConsoleAppFramework | 10.54 ms | 10.54 ms | 0.96 |
| **2** | **AnyCLI** | **10.95 ms** | **10.91 ms** | **1.00** |
| 2 | CliFx | 11.39 ms | 11.38 ms | 1.04 |
| 3 | System.CommandLine | 12.18 ms | 12.18 ms | 1.11 |

_Ranks are BenchmarkDotNet statistical ranks; ties indicate statistically similar results._
<!-- benchmarks:end -->

## Kudos

Inspiration for the framework primarily comes from both [ConsoleAppFramework](https://github.com/Cysharp/ConsoleAppFramework) and [Spectre.Console.Cli](https://github.com/spectreconsole/spectre.console.cli).

## License

MIT
