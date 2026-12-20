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
- **Under one microsecond:** AnyCLI binds parameters and dispatches a command in ~475 ns (416 B allocated) — roughly 4.3× faster than `XenoAtom.CommandLine`, 7.3× faster than `System.CommandLine`, 8.2× faster than `CliFx`, and 219× faster than `Spectre.Console.Cli`, while trailing `ConsoleAppFramework`.
- **~7.3× faster startup with Native AOT:** Publishing with `PublishAot=true` drops AnyCLI's cold start from ~100 ms under JIT to ~13.6 ms under Native AOT, sharing statistical rank 2 with `CliFx`.
- **Competitive JIT startup:** Under standard JIT execution, AnyCLI starts in ~100 ms — behind `ConsoleAppFramework` and `XenoAtom.CommandLine`, comparable to `System.CommandLine` and `CliFx`, and ahead of `Spectre.Console.Cli`.
<!-- key-takeaways:end -->

## Results

Results are generated from the latest benchmark run in the repository. The same snapshot is also published in the project README.

<!-- benchmarks:start -->
_Environment: macOS Tahoe 26.2, Intel Core i7-9750H, 12 logical cores, .NET SDK 11.0.100, .NET 11.0.0, X64._

### Invocation

| Rank | Framework | Mean | Median | Ratio | Allocated |
| ---: | --- | ---: | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 5.792 ns | 5.792 ns | 0.01 | 0 B |
| **2** | **AnyCLI** | **475.083 ns** | **432.589 ns** | **1.00** | **416 B** |
| 3 | XenoAtom.CommandLine | 2,026.940 ns | 2,025.145 ns | 4.34 | 2992 B |
| 4 | System.CommandLine | 3,467.116 ns | 3,467.472 ns | 7.43 | 4848 B |
| 5 | CliFx | 3,916.224 ns | 3,918.855 ns | 8.39 | 4640 B |
| 6 | Spectre.Console.Cli | 104,261.043 ns | 104,416.324 ns | 223.45 | 45646 B |

### Cold start (JIT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 66.02 ms | 66.09 ms | 0.67 |
| 2 | XenoAtom.CommandLine | 91.48 ms | 91.45 ms | 0.92 |
| **3** | **AnyCLI** | **99.95 ms** | **96.20 ms** | **1.00** |
| 3 | System.CommandLine | 104.95 ms | 105.01 ms | 1.06 |
| 3 | CliFx | 110.14 ms | 108.09 ms | 1.11 |
| 4 | Spectre.Console.Cli | 306.56 ms | 325.05 ms | 3.09 |

### Cold start (NativeAOT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | XenoAtom.CommandLine | 9.979 ms | 9.962 ms | 0.75 |
| 2 | CliFx | 11.331 ms | 11.314 ms | 0.85 |
| **2** | **AnyCLI** | **13.602 ms** | **13.395 ms** | **1.00** |
| 3 | ConsoleAppFramework | 17.258 ms | 17.263 ms | 1.30 |
| 4 | System.CommandLine | 18.700 ms | 18.702 ms | 1.41 |

_Ranks are BenchmarkDotNet statistical ranks; ties indicate statistically similar results._
<!-- benchmarks:end -->

## Related

- [Comparison with other CLI frameworks](other-cli-frameworks.md)
- [Native AOT publishing](../getting-started/publish-and-distribute.md#publish-a-native-executable)
