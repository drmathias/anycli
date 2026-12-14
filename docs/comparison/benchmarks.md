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
- **Around one microsecond:** AnyCLI binds parameters and dispatches a command in ~1,236 ns (1,360 B allocated) — roughly 1.8× faster than `XenoAtom.CommandLine`, 2.9× faster than `System.CommandLine`, 3.3× faster than `CliFx`, and 88× faster than `Spectre.Console.Cli`, while trailing `ConsoleAppFramework`.
- **~11× faster startup with Native AOT:** Publishing with `PublishAot=true` drops AnyCLI's cold start from ~147.8 ms under JIT to ~13.6 ms under Native AOT, sharing statistical rank 1 with `XenoAtom.CommandLine` and `CliFx`.
- **Competitive JIT startup:** Under standard JIT execution, AnyCLI starts in ~147.8 ms — behind `ConsoleAppFramework`, `XenoAtom.CommandLine`, `CliFx`, and `System.CommandLine` and ahead of `Spectre.Console.Cli`.
<!-- key-takeaways:end -->

## Results

Results are generated from the latest benchmark run in the repository. The same snapshot is also published in the project README.

<!-- benchmarks:start -->
_Environment: macOS Tahoe 26.2, Intel Core i7-9750H, 12 logical cores, .NET SDK 11.0.100, .NET 11.0.0, X64._

### Invocation

| Rank | Framework | Mean | Median | Ratio | Allocated |
| ---: | --- | ---: | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 6.033 ns | 5.996 ns | 0.005 | 0 B |
| **2** | **AnyCLI** | **1,236.467 ns** | **1,200.570 ns** | **1.000** | **1360 B** |
| 3 | XenoAtom.CommandLine | 2,200.389 ns | 2,201.517 ns | 1.804 | 2992 B |
| 4 | System.CommandLine | 3,638.228 ns | 3,612.114 ns | 2.983 | 4848 B |
| 5 | CliFx | 4,064.064 ns | 4,048.122 ns | 3.332 | 4392 B |
| 6 | Spectre.Console.Cli | 108,254.274 ns | 108,085.632 ns | 88.753 | 45646 B |

### Cold start (JIT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 66.39 ms | 66.40 ms | 0.47 |
| 2 | XenoAtom.CommandLine | 95.46 ms | 95.03 ms | 0.68 |
| 3 | CliFx | 105.48 ms | 105.43 ms | 0.75 |
| 3 | System.CommandLine | 110.42 ms | 108.28 ms | 0.78 |
| **4** | **AnyCLI** | **147.76 ms** | **126.51 ms** | **1.00** |
| 5 | Spectre.Console.Cli | 217.19 ms | 217.19 ms | 1.54 |

### Cold start (NativeAOT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | XenoAtom.CommandLine | 10.64 ms | 10.44 ms | 0.81 |
| 1 | CliFx | 11.94 ms | 11.93 ms | 0.91 |
| **1** | **AnyCLI** | **13.63 ms** | **11.67 ms** | **1.00** |
| 2 | ConsoleAppFramework | 18.12 ms | 18.16 ms | 1.38 |
| 3 | System.CommandLine | 19.60 ms | 19.56 ms | 1.49 |

_Ranks are BenchmarkDotNet statistical ranks; ties indicate statistically similar results._
<!-- benchmarks:end -->

## Related

- [Comparison with other CLI frameworks](other-cli-frameworks.md)
- [Native AOT publishing](../getting-started/publish-and-distribute.md#publish-a-native-executable)
