---
title: "ANYCLI027: Nested types must be partial"
description: Fix AnyCLI error ANYCLI027 by marking every containing type of a nested parameter class as partial, or moving it to top level.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI027: Nested parameter type requires partial containing types

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI027` |
| Title | Nested parameter type requires partial containing types |
| Category | `AnyCli` |
| Diagnostic type | Source generator |
| Enabled by default | Yes |
| Default severity | Error |
| Code fix available | Yes |

## Cause

A parameter or global options type is nested inside a type that is not declared `partial`. The source generator needs to emit a partial declaration of every containing type to add the binding implementation.

## Resolution

Declare every containing type as `partial`:

```csharp
public partial class GreetCommand
{
    public sealed partial record Parameters
    {
        [Argument(0)]
        public required string Name { get; init; }
    }
}
```

Alternatively, move the parameter type to the top level.

## Related

- [Diagnostics overview](../diagnostics.md)
- [Parameter attributes](../parameter-attributes.md)
