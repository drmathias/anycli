---
title: Configure typo suggestions
description: Configure "did you mean" suggestions for unknown commands and options, disable them, customize matching, and localize the wording.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Configure typo suggestions

AnyCLI appends a "did you mean" suggestion to command-line errors when a command or option name is mistyped.

## See it in action

<video autoplay loop muted playsinline width="775" height="235" poster="../images/recordings/guides/suggest-corrections-for-typos-styled.webp" aria-label="Terminal recording showing styled did-you-mean suggestions">
  <source src="../images/recordings/guides/suggest-corrections-for-typos-styled.webm" type="video/webm">
  <source src="../images/recordings/guides/suggest-corrections-for-typos-styled.mp4" type="video/mp4">
</video>

## Default behavior

Suggestions are enabled by default, so no configuration is required:

```csharp
var app = ConsoleAppBuilder.Create()
    .WithName("todo")
    .ConfigureCommands(commands => commands
        .AddGroup("remote", "Manage remotes", remote => remote
            .AddCommand<AddCommand, AddParameters>("add"))
        .AddAsyncCommand<ListCommand, ListParameters>("list"))
    .Build();
```

With the default configuration:

![Terminal showing did-you-mean suggestions for mistyped commands and options](../images/suggest-typos.webp)

## Disable typo suggestions

Set `MaxSuggestions` to `0`:

```csharp
.ConfigureErrorHandling(errors => errors.ConfigureSuggestions(
    new SuggestionOptions { MaxSuggestions = 0 }))
```

## Limit the number of suggestions

By default a single suggestion is shown. Increase the limit to offer alternatives:

```csharp
.ConfigureErrorHandling(errors => errors.ConfigureSuggestions(new SuggestionOptions
{
    MaxSuggestions = 3,
}))
```

When more than one suggestion is returned, the message uses the "one of" form:

![Terminal showing the did-you-mean one-of suggestion form](../images/suggest-typos-one-of.webp)

## Replace the matching strategy

Suggestions use edit distance by default, which ignores case and leading dashes. Register a custom matcher by type or instance:

```csharp
public sealed class MyMatcher : ISuggestionMatcher
{
    public IReadOnlyList<string> Match(
        string typo,
        IReadOnlyList<string> candidates) => ...;
}
```

```csharp
.ConfigureErrorHandling(errors => errors.UseSuggestionMatcher<MyMatcher>())
// or
.ConfigureErrorHandling(errors => errors.UseSuggestionMatcher(new MyMatcher()))
```

The matcher ranks the candidates; the pipeline applies `MaxSuggestions` to the ranked result. `UseSuggestionMatcher` only changes the matcher; it does not change whether suggestions are enabled.

## Styled suggestions

Errors are rendered as segmented messages, so writers can style parts of the message independently. The Spectre.Console error writer uses `SpectreErrorOptions.ErrorStyle` for the message, `SuggestionLabelStyle` for the "Did you mean" label (which defaults to the terminal's default text color), and `SuggestionValueStyle` for the suggested value (which defaults to green):

![Terminal showing the suggestion label in the default text color and the suggested value in green](../images/suggest-typos-styled.webp)

Customize the suggestion styles with `SpectreErrorOptions`:

```csharp
.ConfigureErrorHandling(errors => errors
    .UseSpectreErrorWriter(new SpectreErrorOptions
    {
        SuggestionLabelStyle = new Style(foreground: Color.Grey),
        SuggestionValueStyle = new Style(foreground: Color.Aqua),
    }))
```

To style suggestions in another output pipeline, implement `ISegmentedCommandErrorWriter` alongside `ICommandErrorWriter`. The handler uses the segmented path only when the configured message provider also implements `ISegmentedCommandErrorMessageProvider` (the built-in localized provider does). `CommandErrorMessage.Parts` tags suggestion labels and values with `CommandErrorMessagePartKind.SuggestionLabel` and `CommandErrorMessagePartKind.SuggestionValue`.

## Put suggestions on a new line

Subclass `LocalizedCommandErrorMessageProvider` and override `SuggestionSeparator`:

```csharp
using AnyCli.Errors;

public sealed class NewLineSuggestionMessageProvider : LocalizedCommandErrorMessageProvider
{
    protected override string SuggestionSeparator => Environment.NewLine;
}
```

Register it with `UseMessageProvider` and the Spectre.Console error writer:

```csharp
.ConfigureErrorHandling(errors => errors
    .UseMessageProvider<NewLineSuggestionMessageProvider>()
    .UseSpectreErrorWriter())
```

Result:

![Terminal showing Spectre-styled suggestions placed on a new line](../images/suggest-typos-newline.webp)

The separator is inserted between the error message and the suggestion, so you can also use it to indent the suggestion, for example `Environment.NewLine + "    "`. If you use `UseLocalizedMessageResources` for message overrides, register an instance constructed with those resources instead of using the type-based overload.

## Localize suggestions

The default message provider localizes the suggestion wording. Override the `DidYouMean` and `DidYouMeanOneOf` keys with `UseLocalizedMessageResources`:

```csharp
.ConfigureErrorHandling(errors => errors
    .UseLocalizedMessageResources(Resources.ErrorOverrides.ResourceManager))
```

Suggested values themselves are not localized; only the surrounding phrase is.

## Use suggestions in custom handlers

AnyCLI computes suggestions before the error handler runs and exposes them on `CommandErrorContext.Suggestion`. Custom handlers created with `UseHandler` can read them and render them however they need, including as structured output:

```csharp
public sealed class MyErrorHandler : ICommandErrorHandler
{
    public ValueTask HandleAsync(
        CommandErrorContext context,
        CancellationToken cancellationToken)
    {
        var suggestion = context.Suggestion?.Values.FirstOrDefault();
        // render as text, JSON, etc.
        return ValueTask.CompletedTask;
    }
}
```

The built-in localized message provider appends the suggestion automatically. A custom message provider can do the same by reading `context.Suggestion`.

## Scope

Suggestions cover:

- top-level and nested command names
- command, global, and option alias names
- framework options (`--help`, and `--version` when a version is configured)

Value and enum suggestions are not currently supported. When suggestions are disabled, for example by setting `SuggestionOptions.MaxSuggestions` to `0`, `CommandErrorContext.Suggestion` is `null`.

## Related

- [Errors reference](../reference/errors.md)
- [Customize command-line errors](customize-command-line-errors.md)
- [Localize help and errors](localize-help-and-errors.md)
