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

<!-- key-takeaways:start -->
- **Under one microsecond:** AnyCLI binds parameters and dispatches a command in ~505 ns (416 B allocated) — roughly 3.9× faster than `XenoAtom.CommandLine`, 7× faster than `System.CommandLine`, 7.7× faster than `CliFx`, and 207× faster than `Spectre.Console.Cli`, while trailing `ConsoleAppFramework`.
- **~7.3× faster startup with Native AOT:** Publishing with `PublishAot=true` drops AnyCLI's cold start from ~104 ms under JIT to ~14.2 ms under Native AOT, sharing statistical rank 2 with `CliFx`.
- **Competitive JIT startup:** Under standard JIT execution, AnyCLI starts in ~104 ms — behind `ConsoleAppFramework` and `XenoAtom.CommandLine`, comparable to `CliFx` and `System.CommandLine`, and ahead of `Spectre.Console.Cli`.
<!-- key-takeaways:end -->

## Results

Results are generated from the latest benchmark run in the repository. The same snapshot is also published in the project README.

<!-- benchmarks:start -->
_Environment: macOS Tahoe 26.2, Intel Core i7-9750H, 12 logical cores, .NET SDK 11.0.100, .NET 11.0.0, X64._

### Invocation

| Rank | Framework | Mean | Median | Ratio | Allocated |
| ---: | --- | ---: | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 5.791 ns | 5.790 ns | 0.01 | 0 B |
| **2** | **AnyCLI** | **504.926 ns** | **430.894 ns** | **1.00** | **416 B** |
| 3 | XenoAtom.CommandLine | 1,964.644 ns | 1,963.269 ns | 4.05 | 2992 B |
| 4 | System.CommandLine | 3,535.129 ns | 3,530.462 ns | 7.28 | 4848 B |
| 5 | CliFx | 3,904.082 ns | 3,900.969 ns | 8.04 | 4640 B |
| 6 | Spectre.Console.Cli | 104,434.944 ns | 104,518.756 ns | 215.15 | 45647 B |

### Cold start (JIT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 64.31 ms | 64.29 ms | 0.63 |
| 2 | XenoAtom.CommandLine | 91.17 ms | 91.11 ms | 0.90 |
| **3** | **AnyCLI** | **104.02 ms** | **95.68 ms** | **1.00** |
| 3 | CliFx | 104.11 ms | 103.87 ms | 1.03 |
| 3 | System.CommandLine | 105.22 ms | 105.26 ms | 1.04 |
| 4 | Spectre.Console.Cli | 208.12 ms | 207.86 ms | 2.05 |

### Cold start (NativeAOT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | XenoAtom.CommandLine | 9.993 ms | 9.971 ms | 0.74 |
| 2 | CliFx | 11.428 ms | 11.410 ms | 0.84 |
| **2** | **AnyCLI** | **14.155 ms** | **12.116 ms** | **1.00** |
| 3 | ConsoleAppFramework | 17.340 ms | 17.342 ms | 1.28 |
| 4 | System.CommandLine | 25.650 ms | 23.684 ms | 1.89 |

_Ranks are BenchmarkDotNet statistical ranks; ties indicate statistically similar results._
<!-- benchmarks:end -->

## Related

- [Comparison with other CLI frameworks](other-cli-frameworks.md)
- [Native AOT publishing](../getting-started/publish-and-distribute.md#publish-a-native-executable)
