<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

![AnyCli](https://raw.githubusercontent.com/drmathias/anycli/main/branding/anycli-readme.png)


[![License: MIT](https://shieldcn.dev/badge/license-MIT-5F5FFF.svg?variant=secondary&size=xs)](https://github.com/drmathias/anycli/blob/main/LICENSES/MIT.txt)
[![.NET 10](https://shieldcn.dev/badge/.NET-10-5F00D7.svg?variant=secondary&size=xs)](https://dotnet.microsoft.com/)
[![.NET 11](https://shieldcn.dev/badge/.NET-11-5F00D7.svg?variant=secondary&size=xs)](https://dotnet.microsoft.com/)
[![AOT Ready](https://shieldcn.dev/badge/AOT%20Ready-00AF00.svg?variant=secondary&size=xs)](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
[![GitHub Stars](https://shieldcn.dev/github/stars/drmathias/anycli.svg?gradient=5F5FFF%2CAF00AF&logoColor=fff&size=xs&mode=light)](https://github.com/drmathias/anycli)

AnyCli is a source-generated, AOT-friendly command-line framework for .NET with typed command parameters.

Read the [documentation](https://drmathias.github.io/anycli/) for getting started, guides, and the API reference.

## Philosophy

AnyCli is optimised for both utility and extensibility. It is mildly opinionated and suitable for building almost all types of CLI apps. If your use case isn't supported, please open an issue.

## Packages

| Package | Version | Description |
| --- | --- | --- |
| [`AnyCli`](https://www.nuget.org/packages/AnyCli) | [![NuGet](https://shieldcn.dev/nuget/AnyCli.svg?variant=branded&size=xs)](https://www.nuget.org/packages/AnyCli) | Core framework for building CLI applications. |
| [`AnyCli.SpectreConsole`](https://www.nuget.org/packages/AnyCli.SpectreConsole) | [![NuGet](https://shieldcn.dev/nuget/AnyCli.SpectreConsole.svg?variant=branded&size=xs)](https://www.nuget.org/packages/AnyCli.SpectreConsole) | Styled output, tables, markup, and rich rendering capabilities. |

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
| 1 | ConsoleAppFramework | 8.539 ns | 8.540 ns | 0.009 | 0 B |
| **2** | **AnyCli** | **930.922 ns** | **931.141 ns** | **1.000** | **1344 B** |
| 3 | XenoAtom.CommandLine | 2,080.266 ns | 2,079.963 ns | 2.235 | 2992 B |
| 4 | System.CommandLine | 3,404.509 ns | 3,400.459 ns | 3.657 | 4848 B |
| 5 | CliFx | 3,766.440 ns | 3,756.121 ns | 4.046 | 4392 B |
| 6 | Spectre.Console.Cli | 104,557.853 ns | 104,247.123 ns | 112.318 | 45649 B |

### Cold start (JIT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 58.70 ms | 58.61 ms | 0.55 |
| 2 | XenoAtom.CommandLine | 91.60 ms | 91.36 ms | 0.86 |
| 3 | System.CommandLine | 97.45 ms | 97.39 ms | 0.92 |
| 4 | CliFx | 103.91 ms | 103.73 ms | 0.98 |
| **4** | **AnyCli** | **106.12 ms** | **106.22 ms** | **1.00** |
| 5 | Spectre.Console.Cli | 203.76 ms | 203.31 ms | 1.92 |

### Cold start (NativeAOT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | XenoAtom.CommandLine | 9.881 ms | 9.843 ms | 0.90 |
| 2 | ConsoleAppFramework | 10.532 ms | 10.378 ms | 0.96 |
| **2** | **AnyCli** | **10.968 ms** | **10.886 ms** | **1.00** |
| 2 | CliFx | 11.315 ms | 11.274 ms | 1.03 |
| 3 | System.CommandLine | 12.032 ms | 12.003 ms | 1.10 |

_Ranks are BenchmarkDotNet statistical ranks; ties indicate statistically similar results._
<!-- benchmarks:end -->

## Kudos

Inspiration for the framework primarily comes from both [ConsoleAppFramework](https://github.com/Cysharp/ConsoleAppFramework) and [Spectre.Console.Cli](https://github.com/spectreconsole/spectre.console.cli).

## License

MIT
