---
title: "ANYCLI025: Ambiguous default value provider"
description: Resolve AnyCLI compiler warning ANYCLI025 when a default value provider implements both IDefaultValueProvider<T> and IAsyncDefaultValueProvider<T>.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI025: Ambiguous default value provider

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI025` |
| Title | Ambiguous default value provider |
| Category | `AnyCli` |
| Diagnostic type | Source generator |
| Enabled by default | Yes |
| Default severity | Warning |
| Code fix available | No |

## Cause

A provider type implements both `IDefaultValueProvider<T>` and `IAsyncDefaultValueProvider<T>`.

## Resolution

The async provider is used. Implement only `IDefaultValueProvider<T>` or `IAsyncDefaultValueProvider<T>` to silence the warning:

```csharp
// Causes ANYCLI025: implements both sync and async provider interfaces
public sealed class DataFileDefaultProvider
    : IDefaultValueProvider<string>, IAsyncDefaultValueProvider<string> { /* ... */ }

// Fix: keep only the interface you need
public sealed class DataFileDefaultProvider : IAsyncDefaultValueProvider<string>
{
    public ValueTask<string> CreateDefaultAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult("tasks.json");
}
```

## Related

- [Diagnostics overview](../diagnostics.md)
- [Set default values](../../guides/default-values.md)
- [Parameter attributes](../parameter-attributes.md)
