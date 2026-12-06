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
| 1 | ConsoleAppFramework | 5.799 ns | 5.798 ns | 0.006 | 0 B |
| **2** | **AnyCli** | **928.144 ns** | **924.972 ns** | **1.000** | **1360 B** |
| 3 | XenoAtom.CommandLine | 2,079.988 ns | 2,079.865 ns | 2.242 | 2992 B |
| 4 | CliFx | 3,498.257 ns | 3,498.428 ns | 3.770 | 4392 B |
| 4 | System.CommandLine | 4,106.545 ns | 4,054.709 ns | 4.426 | 4848 B |
| 5 | Spectre.Console.Cli | 106,381.502 ns | 106,411.028 ns | 114.645 | 45646 B |

### Cold start (JIT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 61.79 ms | 60.38 ms | 0.55 |
| 2 | XenoAtom.CommandLine | 94.36 ms | 94.15 ms | 0.84 |
| 2 | System.CommandLine | 95.50 ms | 95.52 ms | 0.85 |
| 3 | CliFx | 108.12 ms | 107.41 ms | 0.96 |
| **3** | **AnyCli** | **112.68 ms** | **109.27 ms** | **1.00** |
| 4 | Spectre.Console.Cli | 209.38 ms | 208.15 ms | 1.86 |

### Cold start (NativeAOT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | XenoAtom.CommandLine | 9.859 ms | 9.811 ms | 0.92 |
| 1 | ConsoleAppFramework | 10.341 ms | 10.300 ms | 0.96 |
| **1** | **AnyCli** | **10.729 ms** | **10.708 ms** | **1.00** |
| 2 | CliFx | 11.603 ms | 11.369 ms | 1.08 |
| 2 | System.CommandLine | 11.979 ms | 11.966 ms | 1.12 |

_Ranks are BenchmarkDotNet statistical ranks; ties indicate statistically similar results._
<!-- benchmarks:end -->

## Related

- [Comparison with other CLI frameworks](other-cli-frameworks.md)
- [Native AOT publishing](../getting-started/publish-and-distribute.md#publish-a-native-executable)
