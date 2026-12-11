---
title: "ANYCLI017: Invalid variadic maximum count"
description: Fix AnyCLI compiler error ANYCLI017 by setting MaximumCount greater than 1 and at least MinimumCount, or switching to a scalar parameter.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI017: Invalid variadic maximum count

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI017` |
| Title | Invalid variadic maximum count |
| Category | `AnyCli` |
| Diagnostic type | Source generator |
| Enabled by default | Yes |
| Default severity | Error |
| Code fix available | No |

## Cause

`MaximumCount` is not greater than `1`, or is less than `MinimumCount`.

## Resolution

Set `MaximumCount` greater than one and at least `MinimumCount`, or use a scalar parameter:

```csharp
// Causes ANYCLI017: MaximumCount is less than MinimumCount
[VariadicArgument(0, MinimumCount = 3, MaximumCount = 2)]
public required string[] Tags { get; init; }

// Fix
[VariadicArgument(0, MinimumCount = 1, MaximumCount = 3)]
public required string[] Tags { get; init; }
```

## Related

- [Diagnostics overview](../diagnostics.md)
- [Parameter attributes](../parameter-attributes.md)
- [Optional and variadic arguments](../../guides/optional-and-variadic-arguments.md)
