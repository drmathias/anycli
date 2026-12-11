---
title: "ANYCLI022: Help default value on required parameter"
description: Resolve AnyCLI compiler warning ANYCLI022 by removing HelpDefaultValueAttribute from a required parameter or making the parameter optional.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI022: Help default value on required parameter

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI022` |
| Title | Help default value on required parameter |
| Category | `AnyCli` |
| Diagnostic type | Source generator |
| Enabled by default | Yes |
| Default severity | Warning |
| Code fix available | No |

## Cause

A required parameter has `HelpDefaultValue` metadata.

## Resolution

The help default value metadata is ignored. Remove `[HelpDefaultValue]` or make the parameter optional:

```csharp
// Causes ANYCLI022
[RequiredOption("--config")]
[HelpDefaultValue("config.json")]
public required string Config { get; init; }

// Fix: make the option optional with a default, or remove [HelpDefaultValue]
[Option("--config")]
[HelpDefaultValue("config.json")]
public string Config { get; init; } = "config.json";
```

## Related

- [Diagnostics overview](../diagnostics.md)
- [Set default values](../../guides/default-values.md)
- [Parameter attributes](../parameter-attributes.md)
