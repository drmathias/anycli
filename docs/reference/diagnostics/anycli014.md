---
title: "ANYCLI014: Duplicate option name"
description: Fix AnyCLI compiler error ANYCLI014 by ensuring every option name and alias is unique within a command parameter type.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI014: Duplicate option name

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI014` |
| Title | Duplicate option name |
| Category | `AnyCli` |
| Diagnostic type | Source generator |
| Enabled by default | Yes |
| Default severity | Error |
| Code fix available | No |

## Cause

An option name or alias is reused within the parameter type.

## Resolution

Make every option name and alias unique.

## Related

- [Diagnostics overview](../diagnostics.md)
- [Parameter attributes](../parameter-attributes.md)
- [Command-line syntax](../command-line-syntax.md)
