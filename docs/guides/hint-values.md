---
title: Apply hint values and allowed values to CLI parameters
description: Use the HintValues attribute to show suggested or accepted values for CLI options and arguments in help output with AnyCLI.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Apply hint values and allowed values

Help output can show the values a parameter accepts. Enum parameters do this automatically; for other parameters, use `[HintValues]`.

## See it in action

<video autoplay loop muted playsinline width="775" height="329" poster="../images/recordings/guides/hint-values.webp" aria-label="Terminal recording showing hint values and allowed values in command help output">
  <source src="../images/recordings/guides/hint-values.webm" type="video/webm">
  <source src="../images/recordings/guides/hint-values.mp4" type="video/mp4">
</video>

## Enum parameters

Enum-backed options and arguments automatically list their values using the same lower kebab-case names accepted by the parser. These values are exhaustive, so the default help renderer labels them as `allowed`:

```csharp
public sealed partial record RenderParameters
{
    [Option("--format")]
    [HelpDescription("Output format")]
    public OutputFormat Format { get; init; } = OutputFormat.PlainText;
}

public enum OutputFormat
{
    PlainText,
    JsonLines,
}
```

## Other parameters

Use `[HintValues]` on a property to show values for a non-enum option or argument:

```csharp
public sealed partial record SelectParameters
{
    [Argument(0)]
    [HelpDescription("Target environment")]
    [HintValues("dev", "staging", "prod")]
    public string Environment { get; init; } = "";

    [Option("--color")]
    [HelpDescription("Output color")]
    [HintValues("auto", "always", "never", IsExhaustive = true)]
    public string Color { get; init; } = "auto";
}
```

## Choose the label

`[HintValues]` sets the values shown in help output and defaults to non-exhaustive:

- Without `IsExhaustive = true`, the default help renderer uses the `hint` label.
- With `IsExhaustive = true`, the default help renderer uses the `allowed` label.

Use `hint` for examples or common values, and `allowed` when the list is complete.

## Help-only metadata

`[HintValues]` affects help output only. It does not change parsing, validation, or binding behavior.

The generator exposes the configured values through `OptionInfo.HintValues` and `ArgumentInfo.HintValues`. Custom renderers can use these properties to display or style the values.

The labels are supplied by `IHelpTextProvider.GetHintValuesLabel` and `IHelpTextProvider.GetAllowedValuesLabel`. The built-in label resource keys are `HelpTextResourceKeys.HintValues` and `HelpTextResourceKeys.AllowedValues`.

## Related

- [Parameter attributes reference](../reference/parameter-attributes.md)
- [Help reference](../reference/help.md)
- [Customize help output](customize-help-output.md)
- [Set default values](default-values.md)
