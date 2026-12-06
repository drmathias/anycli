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
| 1 | ConsoleAppFramework | 5.933 ns | 5.824 ns | 0.006 | 0 B |
| **2** | **AnyCli** | **946.572 ns** | **948.855 ns** | **1.000** | **1360 B** |
| 3 | XenoAtom.CommandLine | 2,048.490 ns | 2,049.945 ns | 2.164 | 2992 B |
| 4 | System.CommandLine | 3,585.071 ns | 3,580.616 ns | 3.788 | 4848 B |
| 4 | CliFx | 3,634.675 ns | 3,591.429 ns | 3.840 | 4392 B |
| 5 | Spectre.Console.Cli | 103,577.194 ns | 103,595.514 ns | 109.428 | 45646 B |

### Cold start (JIT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | ConsoleAppFramework | 74.15 ms | 72.60 ms | 0.66 |
| 2 | System.CommandLine | 97.27 ms | 97.22 ms | 0.87 |
| 2 | XenoAtom.CommandLine | 99.86 ms | 95.81 ms | 0.90 |
| **2** | **AnyCli** | **111.70 ms** | **109.44 ms** | **1.00** |
| 2 | CliFx | 127.77 ms | 119.86 ms | 1.15 |
| 3 | Spectre.Console.Cli | 206.50 ms | 206.34 ms | 1.85 |

### Cold start (NativeAOT)

| Rank | Framework | Mean | Median | Ratio |
| ---: | --- | ---: | ---: | ---: |
| 1 | XenoAtom.CommandLine | 10.06 ms | 10.05 ms | 0.82 |
| 2 | ConsoleAppFramework | 10.48 ms | 10.46 ms | 0.85 |
| 3 | CliFx | 11.36 ms | 11.32 ms | 0.92 |
| **3** | **AnyCli** | **12.34 ms** | **12.23 ms** | **1.00** |
| 3 | System.CommandLine | 12.36 ms | 12.37 ms | 1.00 |

_Ranks are BenchmarkDotNet statistical ranks; ties indicate statistically similar results._
<!-- benchmarks:end -->

## Related

- [Comparison with other CLI frameworks](other-cli-frameworks.md)
- [Native AOT publishing](../getting-started/publish-and-distribute.md#publish-a-native-executable)
