---
title: Accept repeated command-line options into collections
description: Bind repeated CLI options to arrays, lists, sets, and immutable collections in C# while automatically rejecting duplicate scalar options.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Accept repeated options

Use a collection-typed property to accept an option multiple times.

## See it in action

<video autoplay loop muted playsinline width="775" height="235" poster="../images/recordings/guides/repeated-options.webp" aria-label="Terminal recording showing repeated collection options and a rejected repeated scalar option">
  <source src="../images/recordings/guides/repeated-options.webm" type="video/webm">
  <source src="../images/recordings/guides/repeated-options.mp4" type="video/mp4">
</video>

```csharp
public sealed partial record AddParameters
{
    [Option("--tag", "-t")]
    public string[] Tags { get; init; } = [];
}
```

The resulting collection contains the values in command-line order.

## Collection types

Common collection targets are supported, including arrays, lists, sets, and immutable collections:

```csharp
[Option("--include")]
public List<string> Include { get; init; } = [];

[Option("--label")]
public HashSet<string> Labels { get; init; } = [];
```

Set-shaped targets remove duplicate values. Other collection targets preserve all values.

## Scalar options

A scalar option cannot be repeated:

```csharp
[Option("--name")]
public string Name { get; init; } = "";
```

Supplying `--name` more than once produces a structured command-line error.

## Related

- [Parameter attributes reference](../reference/parameter-attributes.md)
- [Command-line syntax](../reference/command-line-syntax.md)
