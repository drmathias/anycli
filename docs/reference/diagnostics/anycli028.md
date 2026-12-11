---
title: "ANYCLI028: Parameter type must be partial"
description: Fix AnyCLI analyzer error ANYCLI028 by adding the partial modifier to command parameter types so the source generator can emit binding code.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI028: Parameter type must be partial

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI028` |
| Title | Parameter type must be partial |
| Category | `AnyCli` |
| Diagnostic type | Analyzer |
| Enabled by default | Yes |
| Default severity | Error |
| Code fix available | Yes |

## Cause

A type that defines command parameters, or inherits them from a parameter base type, is not declared `partial` and does not implement `ICommandParameters<T>` manually.

## Resolution

Declare the parameter type as `partial`:

```csharp
public sealed partial record GreetParameters
{
    [Argument(0)]
    public required string Name { get; init; }
}
```

If the parameter type is nested, every containing type must also be declared `partial`. Alternatively, implement `ICommandParameters<T>` manually if the binding should not be generated.

## Related

- [Diagnostics overview](../diagnostics.md)
- [ANYCLI027: Nested parameter type requires partial containing types](anycli027.md)
- [Parameter attributes](../parameter-attributes.md)
