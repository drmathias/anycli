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
- **Under one microsecond:** AnyCLI binds parameters and dispatches a command in ~541 ns (416 B allocated) — roughly 3.6× faster than `XenoAtom.CommandLine`, 6.6× faster than `System.CommandLine`, 7.3× faster than `CliFx`, and 197× faster than `Spectre.Console.Cli`, while trailing `ConsoleAppFramework`.
- **~8× faster startup with Native AOT:** Publishing with `PublishAot=true` drops AnyCLI's cold start from ~103.7 ms under JIT to ~12.9 ms under Native AOT, sharing statistical rank 2 with `CliFx`.
- **Competitive JIT startup:** Under standard JIT execution, AnyCLI starts in ~103.7 ms — behind `ConsoleAppFramework` and `XenoAtom.CommandLine`, comparable to `CliFx` and `System.CommandLine`, and ahead of `Spectre.Console.Cli`.
<!-- key-takeaways:end -->

## Results

Results are generated from the latest benchmark run in the repository. The same snapshot is also published in the project README.

<!-- benchmarks:start -->
_Environment: macOS Tahoe 26.2, Intel Core i7-9750H, 12 logical cores, .NET SDK 11.0.100, .NET 11.0.0, X64._

### Invocation

| Rank | Framework | Mean | Median | Ratio | Allocated |
| ---: | --- | ---: | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 5.808 ns | 5.807 ns | 0.01 | 0 B |
| **2** | **AnyCLI** | **540.957 ns** | **515.827 ns** | **1.00** | **416 B** |
| 3 | XenoAtom.CommandLine | 1,965.985 ns | 1,962.263 ns | 3.68 | 2992 B |
| 4 | System.CommandLine | 3,572.341 ns | 3,569.649 ns | 6.69 | 4848 B |
| 5 | CliFx | 3,974.126 ns | 3,967.167 ns | 7.44 | 4640 B |
| 6 | Spectre.Console.Cli | 106,343.762 ns | 106,573.297 ns | 199.19 | 45646 B |

### Cold start (JIT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 64.39 ms | 64.32 ms | 0.63 |
| 2 | XenoAtom.CommandLine | 91.65 ms | 91.38 ms | 0.90 |
| **3** | **AnyCLI** | **103.72 ms** | **95.59 ms** | **1.00** |
| 3 | CliFx | 104.06 ms | 104.02 ms | 1.03 |
| 3 | System.CommandLine | 105.39 ms | 105.27 ms | 1.04 |
| 4 | Spectre.Console.Cli | 209.69 ms | 209.30 ms | 2.07 |

### Cold start (NativeAOT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | XenoAtom.CommandLine | 10.07 ms | 10.06 ms | 0.80 |
| 2 | CliFx | 11.57 ms | 11.54 ms | 0.92 |
| **2** | **AnyCLI** | **12.92 ms** | **11.61 ms** | **1.00** |
| 3 | ConsoleAppFramework | 17.54 ms | 17.54 ms | 1.40 |
| 4 | System.CommandLine | 18.92 ms | 18.94 ms | 1.51 |

_Ranks are BenchmarkDotNet statistical ranks; ties indicate statistically similar results._
<!-- benchmarks:end -->

## Related

- [Comparison with other CLI frameworks](other-cli-frameworks.md)
- [Native AOT publishing](../getting-started/publish-and-distribute.md#publish-a-native-executable)
