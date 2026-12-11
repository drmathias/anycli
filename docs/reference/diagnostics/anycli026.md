---
title: "ANYCLI026: Ambiguous parameter parser"
description: Resolve AnyCLI compiler warning ANYCLI026 when a parameter parser implements both sync and async parser interfaces for the same type.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI026: Ambiguous parameter parser

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI026` |
| Title | Ambiguous parameter parser |
| Category | `AnyCli` |
| Diagnostic type | Source generator |
| Enabled by default | Yes |
| Default severity | Warning |
| Code fix available | No |

## Cause

A parser type implements both the sync and async parser interfaces for the parameter type.

## Resolution

Async parsing is preferred. Implement only `IParameterParser<T>` or `IAsyncParameterParser<T>` to silence the warning:

```csharp
// Causes ANYCLI026: implements both sync and async parser interfaces
public sealed class TicketIdParser
    : IParameterParser<TicketId>, IAsyncParameterParser<TicketId> { /* ... */ }

// Fix: keep only the interface you need
public sealed class TicketIdParser : IAsyncParameterParser<TicketId>
{
    public ValueTask<ParameterParseResult<TicketId>> TryParseAsync(
        string value,
        IFormatProvider? provider,
        CancellationToken cancellationToken) => /* ... */;
}
```

## Related

- [Diagnostics overview](../diagnostics.md)
- [Parameter parsing reference](../parameter-parsing.md)
- [Parse custom types](../../guides/custom-value-parsers.md)
