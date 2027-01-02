---
title: Require a named CLI option in C#
description: Enforce mandatory command-line options with RequiredOptionAttribute so missing values return a structured error before the command runs.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Require an option

Use `[RequiredOption]` when a command cannot run without a named option.

## See it in action

<video autoplay loop muted playsinline width="775" height="235" poster="../images/recordings/guides/required-options.webp" aria-label="Terminal recording showing a required option">
  <source src="../images/recordings/guides/required-options.webm" type="video/webm">
  <source src="../images/recordings/guides/required-options.mp4" type="video/mp4">
</video>

```csharp
public sealed partial record DeployParameters
{
    [RequiredOption("--environment", "-e")]
    public required string Environment { get; init; }
}
```

If the option is omitted, AnyCLI reports a structured command-line error before the command runs. The default command-line error exit code is `2`.

`[RequiredOption]` does not support supplying default values; use `[Option]` with a default when omission is allowed.

## Related

- [Parameter attributes reference](../reference/parameter-attributes.md)
- [Set default values](default-values.md)
- [Command-line syntax](../reference/command-line-syntax.md)
