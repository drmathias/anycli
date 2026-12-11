---
title: ".NET CLI framework benchmarks: invocation speed and Native AOT cold start"
description: BenchmarkDotNet comparison of AnyCLI, ConsoleAppFramework, XenoAtom.CommandLine, System.CommandLine, CliFx, and Spectre.Console.Cli for invocation, JIT cold start, and Native AOT cold start.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Benchmarks

These benchmarks compare AnyCLI with five other .NET command-line frameworks: `ConsoleAppFramework`, `XenoAtom.CommandLine`, `System.CommandLine`, `CliFx`, and `Spectre.Console.Cli`. They are intended as relative guidance, not as a guarantee of performance on every machine or workload.

The benchmark command is:

```text
run input.txt --count 3 --verbose
```

The scenarios are:

- **Invocation** measures in-process command invocation and parameter binding.
- **Cold start (JIT)** measures starting a separate process with the JIT runtime.
- **Cold start (Native AOT)** measures starting a separate Native AOT executable. Spectre.Console.Cli is excluded because it does not support Native AOT.

## Key takeaways

- **Sub-microsecond invocation:** AnyCLI binds parameters and dispatches a command in under 1 microsecond (~958 ns, 1,360 B allocated) — roughly 2.2× faster than `XenoAtom.CommandLine`, 3.7× faster than `System.CommandLine`, 3.9× faster than `CliFx`, and over 110× faster than `Spectre.Console.Cli`, while trailing generator-only `ConsoleAppFramework`.
- **~10× faster startup with Native AOT:** Publishing with `PublishAot=true` drops AnyCLI's cold start from ~109 ms under JIT to ~11 ms under Native AOT, tying for statistical rank 2 alongside `ConsoleAppFramework` and `CliFx`.
- **Competitive JIT startup:** Under standard JIT execution, AnyCLI starts in ~109 ms — comparable to `CliFx`, slightly behind `XenoAtom.CommandLine` and `System.CommandLine`, and roughly twice as fast as `Spectre.Console.Cli` (~222 ms).

## Results

Results are generated from the latest benchmark run in the repository. The same snapshot is also published in the project README.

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

## Related

- [Comparison with other CLI frameworks](other-cli-frameworks.md)
- [Native AOT publishing](../getting-started/publish-and-distribute.md#publish-a-native-executable)
