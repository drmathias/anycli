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
| 1 | ConsoleAppFramework | 5.797 ns | 5.797 ns | 0.006 | 0 B |
| **2** | **AnyCli** | **911.346 ns** | **910.387 ns** | **1.000** | **1360 B** |
| 3 | XenoAtom.CommandLine | 2,078.393 ns | 2,080.561 ns | 2.281 | 2992 B |
| 4 | System.CommandLine | 3,481.193 ns | 3,481.707 ns | 3.820 | 4848 B |
| 5 | CliFx | 3,738.186 ns | 3,737.239 ns | 4.102 | 4392 B |
| 6 | Spectre.Console.Cli | 102,894.152 ns | 102,856.805 ns | 112.905 | 45646 B |

### Cold start (JIT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 57.88 ms | 57.82 ms | 0.52 |
| 2 | XenoAtom.CommandLine | 91.62 ms | 91.70 ms | 0.82 |
| 3 | CliFx | 103.14 ms | 102.99 ms | 0.93 |
| **4** | **AnyCli** | **111.41 ms** | **109.32 ms** | **1.00** |
| 4 | System.CommandLine | 123.47 ms | 112.96 ms | 1.11 |
| 5 | Spectre.Console.Cli | 212.38 ms | 211.22 ms | 1.91 |

### Cold start (NativeAOT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | XenoAtom.CommandLine | 10.03 ms | 10.03 ms | 0.86 |
| 2 | ConsoleAppFramework | 10.87 ms | 10.74 ms | 0.93 |
| **2** | **AnyCli** | **11.74 ms** | **11.67 ms** | **1.00** |
| 2 | CliFx | 12.28 ms | 12.09 ms | 1.05 |
| 2 | System.CommandLine | 13.28 ms | 13.36 ms | 1.13 |

_Ranks are BenchmarkDotNet statistical ranks; ties indicate statistically similar results._
<!-- benchmarks:end -->

## Related

- [Comparison with other CLI frameworks](other-cli-frameworks.md)
- [Native AOT publishing](../getting-started/publish-and-distribute.md#publish-a-native-executable)
