---
title: "ANYCLI020: Invalid default value provider"
description: Fix AnyCLI compiler error ANYCLI020 by using a non-abstract class implementing IDefaultValueProvider<T> or IAsyncDefaultValueProvider<T>.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI020: Invalid default value provider

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI020` |
| Title | Invalid default value provider |
| Category | `AnyCli` |
| Diagnostic type | Source generator |
| Enabled by default | Yes |
| Default severity | Error |
| Code fix available | No |

## Cause

A `DefaultValueProvider` type is not a non-abstract class implementing `IDefaultValueProvider<T>` or `IAsyncDefaultValueProvider<T>` for the property type.

## Resolution

Use a concrete class that implements `IDefaultValueProvider<T>` or `IAsyncDefaultValueProvider<T>` for the parameter's type:

```csharp
public sealed class DataFileDefaultProvider : IDefaultValueProvider<string>
{
    public string CreateDefault() => "tasks.json";
}

public sealed partial record SyncParameters
{
    [Option("--data", DefaultValueProvider = typeof(DataFileDefaultProvider))]
    public string DataFile { get; init; } = "";
}
```

## Related

- [Diagnostics overview](../diagnostics.md)
- [Set default values](../../guides/default-values.md)
- [Parameter attributes](../parameter-attributes.md)
