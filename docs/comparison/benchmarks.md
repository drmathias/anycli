<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Benchmarks

These benchmarks compare AnyCLI with several .NET command-line frameworks. They are intended as relative guidance, not as a guarantee of performance on every machine or workload.

The benchmark command is:

```text
run input.txt --count 3 --verbose
```

The scenarios are:

- **Invocation** measures in-process command invocation and parameter binding.
- **Cold start (JIT)** measures starting a separate process with the JIT runtime.
- **Cold start (Native AOT)** measures starting a separate Native AOT executable. Spectre.Console.Cli is excluded because it does not support Native AOT.

Results are generated from the latest benchmark run in the repository. The same snapshot is also published in the project README.

<!-- benchmarks:start -->
_Environment: macOS Tahoe 26.2, Intel Core i7-9750H, 12 logical cores, .NET SDK 11.0.100, .NET 11.0.0, X64._

### Invocation

| Rank | Framework | Mean | Median | Ratio | Allocated |
| ---: | --- | ---: | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 5.843 ns | 5.806 ns | 0.006 | 0 B |
| **2** | **AnyCli** | **930.483 ns** | **930.297 ns** | **1.000** | **1360 B** |
| 3 | XenoAtom.CommandLine | 2,106.786 ns | 2,105.290 ns | 2.264 | 2992 B |
| 4 | System.CommandLine | 3,510.017 ns | 3,525.407 ns | 3.772 | 4848 B |
| 5 | CliFx | 3,708.785 ns | 3,706.795 ns | 3.986 | 4392 B |
| 6 | Spectre.Console.Cli | 101,664.884 ns | 101,834.057 ns | 109.261 | 45646 B |

### Cold start (JIT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 58.99 ms | 58.96 ms | 0.54 |
| 2 | XenoAtom.CommandLine | 93.49 ms | 93.27 ms | 0.85 |
| 2 | System.CommandLine | 98.20 ms | 97.75 ms | 0.89 |
| 3 | CliFx | 105.19 ms | 104.88 ms | 0.96 |
| **3** | **AnyCli** | **109.81 ms** | **109.72 ms** | **1.00** |
| 4 | Spectre.Console.Cli | 206.24 ms | 206.10 ms | 1.88 |

### Cold start (NativeAOT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | XenoAtom.CommandLine | 10.22 ms | 10.22 ms | 0.93 |
| 2 | ConsoleAppFramework | 10.68 ms | 10.66 ms | 0.97 |
| **2** | **AnyCli** | **11.00 ms** | **11.00 ms** | **1.00** |
| 3 | CliFx | 11.66 ms | 11.58 ms | 1.06 |
| 3 | System.CommandLine | 12.27 ms | 12.27 ms | 1.11 |

_Ranks are BenchmarkDotNet statistical ranks; ties indicate statistically similar results._
<!-- benchmarks:end -->

## Related

- [Comparison with other CLI frameworks](other-cli-frameworks.md)
- [Native AOT publishing](../getting-started/publish-and-distribute.md#publish-a-native-executable)
