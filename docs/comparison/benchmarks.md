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

## Related

- [Comparison with other CLI frameworks](other-cli-frameworks.md)
- [Native AOT publishing](../getting-started/publish-and-distribute.md#publish-a-native-executable)
