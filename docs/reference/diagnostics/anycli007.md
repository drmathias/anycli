---
title: "ANYCLI007: Invalid argument position"
description: Fix AnyCLI compiler error ANYCLI007 by making positional argument indices unique, non-negative, and contiguous starting at zero.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI007: Invalid argument position

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI007` |
| Title | Invalid argument position |
| Category | `AnyCli` |
| Diagnostic type | Source generator |
| Enabled by default | Yes |
| Default severity | Error |
| Code fix available | No |

## Cause

Argument positions are not unique, non-negative, and contiguous starting at `0`.

## Resolution

Correct the `Argument` or `OptionalArgument` positions so they are unique and contiguous starting at zero:

```csharp
// Causes ANYCLI007: skips position 0
public sealed partial record CopyParameters
{
    [Argument(1)]
    public required string Source { get; init; }
}

// Fix
public sealed partial record CopyParameters
{
    [Argument(0)]
    public required string Source { get; init; }

    [OptionalArgument(1)]
    public string? Destination { get; init; }
}
```

## Related

- [Diagnostics overview](../diagnostics.md)
- [Parameter attributes](../parameter-attributes.md)
- [Optional and variadic arguments](../../guides/optional-and-variadic-arguments.md)
