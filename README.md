<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

![AnyCli](https://raw.githubusercontent.com/drmathias/anycli/main/branding/anycli-readme.png)


[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/drmathias/anycli/blob/main/LICENSES/MIT.txt)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/)
[![.NET 11](https://img.shields.io/badge/.NET-11-512BD4)](https://dotnet.microsoft.com/)
[![AOT Ready](https://img.shields.io/badge/AOT%20Ready-00AF00)](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
[![GitHub Stars](https://img.shields.io/github/stars/drmathias/anycli?label=GitHub%20Stars)](https://github.com/drmathias/anycli)

AnyCli is a source-generated, AOT-friendly command-line framework for .NET with typed command parameters.

Read the [documentation](https://drmathias.github.io/anycli/) for getting started, guides, and the API reference.

## Philosophy

AnyCli is optimised for both utility and extensibility. It is mildly opinionated and suitable for building almost all types of CLI apps. If your use case isn't supported, please open an issue.

## Packages

| Package | NuGet | Details |
| --- | --- | --- |
| [`AnyCli`](https://www.nuget.org/packages/AnyCli) | [![NuGet](https://img.shields.io/nuget/vpre/AnyCli?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli) <br> [![Downloads](https://img.shields.io/nuget/dt/AnyCli?label=downloads)](https://www.nuget.org/packages/AnyCli) | Core framework for building CLI applications. |
| [`AnyCli.SpectreConsole`](https://www.nuget.org/packages/AnyCli.SpectreConsole) | [![NuGet](https://img.shields.io/nuget/vpre/AnyCli.SpectreConsole?label=&logo=nuget)](https://www.nuget.org/packages/AnyCli.SpectreConsole) <br> [![Downloads](https://img.shields.io/nuget/dt/AnyCli.SpectreConsole?label=downloads)](https://www.nuget.org/packages/AnyCli.SpectreConsole) | Styled output, tables, markup, and rich rendering capabilities. |

## Features

- AOT-compatible command registration and execution
- Source-generated parameter binding with no runtime reflection
- Typed positional arguments and named options
- Required, optional, variadic, collection, and defaulted parameters
- Nested command groups and executable commands with subcommands
- Custom value parsers
- Custom default value providers
- Dependency injection support
- Typed enum exit codes
- Typed global options
- Interceptor middleware
- Full async and cancellation support for commands, parsers, default value providers and interceptors
- Fully customisable help and error handling
- Built in internationalisation - localized error messages and help for English, French, German, Spanish, Brazilian Portuguese, Italian, and Dutch
- Configurable localization
- Optional Spectre.Console adapter for rich, styled terminal output and error messages (tables, markup, progress bars etc.)

## Installation

```bash
dotnet add package AnyCli
```

For Spectre.Console integration:

```bash
dotnet add package AnyCli.SpectreConsole
```

## Benchmarks

<!-- benchmarks:start -->
_Environment: macOS Tahoe 26.2, Intel Core i7-9750H, 12 logical cores, .NET SDK 11.0.100, .NET 11.0.0, X64._

### Invocation

| Rank | Framework | Mean | Median | Ratio | Allocated |
| ---: | --- | ---: | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 8.400 ns | 8.406 ns | 0.009 | 0 B |
| **2** | **AnyCli** | **970.915 ns** | **970.621 ns** | **1.000** | **1344 B** |
| 3 | XenoAtom.CommandLine | 1,955.352 ns | 1,955.609 ns | 2.014 | 2992 B |
| 4 | System.CommandLine | 3,481.469 ns | 3,475.450 ns | 3.586 | 4848 B |
| 5 | CliFx | 3,719.213 ns | 3,706.795 ns | 3.831 | 4392 B |
| 6 | Spectre.Console.Cli | 106,985.167 ns | 106,154.290 ns | 110.191 | 45646 B |

### Cold start (JIT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 58.15 ms | 58.06 ms | 0.55 |
| 2 | XenoAtom.CommandLine | 94.26 ms | 95.10 ms | 0.89 |
| 3 | CliFx | 104.79 ms | 104.01 ms | 0.99 |
| **3** | **AnyCli** | **105.44 ms** | **105.48 ms** | **1.00** |
| 3 | System.CommandLine | 108.47 ms | 104.57 ms | 1.03 |
| 4 | Spectre.Console.Cli | 206.21 ms | 205.37 ms | 1.96 |

### Cold start (NativeAOT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | XenoAtom.CommandLine | 9.913 ms | 9.901 ms | 0.89 |
| 2 | ConsoleAppFramework | 10.313 ms | 10.303 ms | 0.93 |
| **3** | **AnyCli** | **11.130 ms** | **10.886 ms** | **1.00** |
| 3 | CliFx | 11.259 ms | 11.235 ms | 1.01 |
| 4 | System.CommandLine | 12.007 ms | 11.979 ms | 1.08 |

_Ranks are BenchmarkDotNet statistical ranks; ties indicate statistically similar results._
<!-- benchmarks:end -->

## Kudos

Inspiration for the framework primarily comes from both [ConsoleAppFramework](https://github.com/Cysharp/ConsoleAppFramework) and [Spectre.Console.Cli](https://github.com/spectreconsole/spectre.console.cli).

## License

MIT
