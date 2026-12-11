---
title: "ANYCLI001: Unsupported parameter type"
description: Fix AnyCLI compiler error ANYCLI001 by using a supported type, implementing IParsable or ISpanParsable, or registering a custom parameter parser.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI001: Unsupported parameter type

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI001` |
| Title | Unsupported parameter type |
| Category | `AnyCli` |
| Diagnostic type | Source generator |
| Enabled by default | Yes |
| Default severity | Error |
| Code fix available | No |

## Cause

The parameter property type is not `string`, an enum, `ISpanParsable<T>`, or `IParsable<T>`, and no parser is configured.

## Resolution

Use a supported type, implement `IParsable<T>` or `ISpanParsable<T>`, set `Parser` on the attribute, or register a parser with `ParameterValueParserAttribute<TValue, TParser>`:

```csharp
// Causes ANYCLI001 if TicketId does not implement IParsable<TicketId>
public sealed partial record InspectParameters
{
    [Argument(0)]
    public TicketId Id { get; init; }
}

// Fix: specify a custom parser or register [assembly: ParameterValueParser<TicketId, TicketIdParser>]
public sealed partial record InspectParameters
{
    [Argument(0, Parser = typeof(TicketIdParser))]
    public TicketId Id { get; init; }
}
```

## Related

- [Diagnostics overview](../diagnostics.md)
- [Parameter parsing reference](../parameter-parsing.md)
- [Parse custom types](../../guides/custom-value-parsers.md)
