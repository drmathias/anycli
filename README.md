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
| 1 | ConsoleAppFramework | 6.680 ns | 6.681 ns | 0.005 | 0 B |
| **2** | **AnyCLI** | **1,323.124 ns** | **1,198.699 ns** | **1.000** | **1360 B** |
| 3 | XenoAtom.CommandLine | 2,092.605 ns | 2,092.409 ns | 1.643 | 2992 B |
| 4 | CliFx | 3,814.523 ns | 3,807.791 ns | 2.995 | 4392 B |
| 4 | System.CommandLine | 4,883.318 ns | 3,701.563 ns | 3.835 | 4848 B |
| 5 | Spectre.Console.Cli | 105,482.631 ns | 105,510.638 ns | 82.833 | 45646 B |

### Cold start (JIT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 70.73 ms | 69.63 ms | 0.66 |
| 2 | XenoAtom.CommandLine | 92.75 ms | 92.48 ms | 0.86 |
| 3 | System.CommandLine | 105.45 ms | 105.69 ms | 0.98 |
| 3 | CliFx | 107.16 ms | 106.57 ms | 1.00 |
| **3** | **AnyCLI** | **107.23 ms** | **107.30 ms** | **1.00** |
| 4 | Spectre.Console.Cli | 208.81 ms | 208.50 ms | 1.95 |

### Cold start (NativeAOT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | XenoAtom.CommandLine | 9.948 ms | 9.950 ms | 0.75 |
| 2 | CliFx | 11.335 ms | 11.329 ms | 0.85 |
| **2** | **AnyCLI** | **13.575 ms** | **13.302 ms** | **1.00** |
| 3 | ConsoleAppFramework | 17.518 ms | 17.480 ms | 1.32 |
| 4 | System.CommandLine | 18.870 ms | 18.871 ms | 1.42 |

_Ranks are BenchmarkDotNet statistical ranks; ties indicate statistically similar results._
<!-- benchmarks:end -->

## Kudos

Inspiration for the framework primarily comes from both [ConsoleAppFramework](https://github.com/Cysharp/ConsoleAppFramework) and [Spectre.Console.Cli](https://github.com/spectreconsole/spectre.console.cli).

## License

MIT
