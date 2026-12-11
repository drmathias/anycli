---
title: "ANYCLI029: Global options type must be partial"
description: Fix AnyCLI analyzer error ANYCLI029 by declaring GlobalOptions types as partial so AnyCLI can source-generate their option binding code.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI029: Global options type must be partial

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI029` |
| Title | Global options type must be partial |
| Category | `AnyCli` |
| Diagnostic type | Analyzer |
| Enabled by default | Yes |
| Default severity | Error |
| Code fix available | Yes |

## Cause

A type marked `[GlobalOptions]` is not declared `partial` and does not implement `IGlobalOptions<T>` manually.

## Resolution

Declare the global options type as `partial`:

```csharp
[GlobalOptions]
public partial record AppOptions
{
    [Option("--log-level")]
    public string LogLevel { get; init; } = "information";
}
```

If the global options type is nested, every containing type must also be declared `partial`. Alternatively, implement `IGlobalOptions<T>` manually if the binding should not be generated.

## Related

- [Diagnostics overview](../diagnostics.md)
- [ANYCLI027: Nested parameter type requires partial containing types](anycli027.md)
- [Global options](../../getting-started/global-options.md)
