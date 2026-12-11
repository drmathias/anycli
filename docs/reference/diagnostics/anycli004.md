---
title: "ANYCLI004: Duplicate parameter parser registration"
description: Resolve AnyCLI compiler warning ANYCLI004 when multiple ParameterValueParserAttribute registrations target the same parameter type.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI004: Duplicate parameter parser registration

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI004` |
| Title | Duplicate parameter parser registration |
| Category | `AnyCli` |
| Diagnostic type | Source generator |
| Enabled by default | Yes |
| Default severity | Warning |
| Code fix available | No |

## Cause

More than one parser is registered for the same type.

## Resolution

The last registration overrides the previous registration. Remove duplicate registrations to silence the warning:

```csharp
// Causes ANYCLI004
[assembly: ParameterValueParser<TicketId, LegacyTicketIdParser>]
[assembly: ParameterValueParser<TicketId, TicketIdParser>]

// Fix: keep a single registration per value type
[assembly: ParameterValueParser<TicketId, TicketIdParser>]
```

## Related

- [Diagnostics overview](../diagnostics.md)
- [Parameter parsing reference](../parameter-parsing.md)
- [Parse custom types](../../guides/custom-value-parsers.md)
