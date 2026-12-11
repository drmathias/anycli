---
title: "ANYCLI013: Invalid option alias"
description: Fix AnyCLI compiler error ANYCLI013 by using a valid short option alias such as -o or long alias such as --output.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI013: Invalid option alias

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI013` |
| Title | Invalid option alias |
| Category | `AnyCli` |
| Diagnostic type | Source generator |
| Enabled by default | Yes |
| Default severity | Error |
| Code fix available | No |

## Cause

An option alias is not a valid short name such as `-o` or long name such as `--output`.

## Resolution

Correct the alias to use a valid short (`-o`) or long (`--output`) prefix:

```csharp
// Causes ANYCLI013: '-out' is neither a single-character short flag nor a '--' long option
[Option("--output", "-out")]
public string Output { get; init; } = "";

// Fix
[Option("--output", "-o")]
public string Output { get; init; } = "";
```

## Related

- [Diagnostics overview](../diagnostics.md)
- [Parameter attributes](../parameter-attributes.md)
- [Command-line syntax](../command-line-syntax.md)
