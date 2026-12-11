---
title: "ANYCLI002: Invalid parameter parser"
description: Fix AnyCLI compiler error ANYCLI002 by implementing IParameterParser<T> or IAsyncParameterParser<T> for the matching parameter property type.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI002: Invalid parameter parser

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI002` |
| Title | Invalid parameter parser |
| Category | `AnyCli` |
| Diagnostic type | Source generator |
| Enabled by default | Yes |
| Default severity | Error |
| Code fix available | No |

## Cause

The configured `Parser` type does not implement `IParameterParser<T>` or `IAsyncParameterParser<T>` for the property type, or the parser type is not valid for async instantiation.

## Resolution

Make the parser implement the matching closed parser interface. Async parsers must be instantiable classes and are resolved from DI or a public parameterless constructor:

```csharp
// Fix: implement IParameterParser<TicketId> (or IAsyncParameterParser<TicketId>)
public sealed class TicketIdParser : IParameterParser<TicketId>
{
    public bool TryParse(string value, IFormatProvider? provider, out TicketId result)
    {
        if (int.TryParse(value, provider, out var id) && id > 0)
        {
            result = new TicketId(id);
            return true;
        }

        result = default;
        return false;
    }
}
```

## Related

- [Diagnostics overview](../diagnostics.md)
- [Parameter parsing reference](../parameter-parsing.md)
- [Parse custom types](../../guides/custom-value-parsers.md)
