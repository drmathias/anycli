---
title: Spectre.Console adapter reference (Native AOT-compatible)
description: Connect AnyCLI commands, help, and errors to Spectre.Console for styled terminal output and interactive testing while keeping Native AOT compatibility.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Spectre.Console adapter reference

The `AnyCli.SpectreConsole` package is a Native AOT-compatible adapter that connects AnyCLI command, help, interceptor, and error contexts to Spectre.Console. Install it with:

```bash
dotnet add package AnyCli.SpectreConsole
```

Use the `AnyCli.SpectreConsole` namespace for the adapter, providers, writers, and options. For exact members and signatures, see the [API reference](#api-reference) below.

## Adapter surface

The adapter provides:

- `context.GetAnsiConsole(WritingTo)` on command, help, and command error contexts
- `UseSpectreHelpRenderer` for styled help through `SpectreHelpRenderer`
- `UseSpectreErrorWriter` for styled errors through `SpectreCommandErrorWriter`

ANSI consoles are created from the existing output writers and cached per writer and options. Raw writes through `context.Console.Output` remain available and can be mixed with Spectre output.

## Configuration boundary

`UseSpectreHelpRenderer` uses the shared `IHelpTextProvider` and `IHelpValueFormatter` configured on `ConfigureHelp`. Headings, descriptions, and default values therefore behave the same way as with the default renderer.

`UseSpectreErrorWriter` replaces only the error writer. The error message provider and exit code remain configured through `ConfigureErrorHandling`.

## Help behavior

`SpectreHelpOptions` controls Spectre-specific styles. Default styles are fairly minimalistic and can be overridden as you choose. `DefaultLabelStyle` and `HintLabelStyle` style the `default` and value-list labels (`allowed values` for exhaustive lists and `hint values` for non-exhaustive lists) along with their brackets, colons, and spacing, while `DefaultValueStyle` and `HintValuesStyle` style only their values in the `[default: ...]`, `[allowed values: ...]`, and `[hint values: ...]` tags appended to option and argument descriptions. `DefaultValueSeparatorStyle` and `HintValuesSeparatorStyle` style the comma separators between multiple values and default to their corresponding label styles.

Help rendering uses only the output stream. The underlying help context also exposes an error console because it shares the console-writer abstraction, but that stream is not part of the help pipeline.

## Error behavior

`SpectreCommandErrorWriter` renders the error message with Spectre styling. `SpectreErrorOptions` controls the error style, which defaults to red. When suggestions are enabled (the default), the "Did you mean" label is rendered with `SuggestionLabelStyle`, which defaults to the terminal's default text color, and the suggested value is rendered with `SuggestionValueStyle`, which defaults to green. Error output uses the application-level Spectre console configuration, the same as command and help output.

## Console options

`SpectreConsoleOptions` controls ANSI output, color-system detection, and interaction detection. All three are detected by default.

Configure the options before `Build()` with `ConfigureSpectreConsole`:

```csharp
var app = ConsoleAppBuilder.Create()
    .WithName("todo")
    .ConfigureSpectreConsole(new SpectreConsoleOptions
    {
        Interactive = InteractionSupport.Detect,
    })
    .ConfigureCommands(...)
    .Build();
```

The settings apply to command, interceptor, help, and error contexts. The adapter shares one output console and one error console across contexts that use the same writers and application options.

## Testing

Install the testing package:

```bash
dotnet add package AnyCli.SpectreConsole.Testing
```

Use `SpectreCliTestHarness` for end-to-end tests. `SpectreCliTestHarness.SpectreOptions` forces deterministic ANSI output, enables interactive mode, and wires test input. The harness captures output while the app runs and coordinates input with prompts:

```csharp
using AnyCli.SpectreConsole.Testing;

using var harness = new SpectreCliTestHarness();

var app = ConsoleAppBuilder.Create()
    .WithName("todo")
    .ConfigureSpectreConsole(harness.SpectreOptions)
    .ConfigureCommands(...)
    .Build();

var runTask = harness.RunAsync(app, ["delete", "1"]);

await harness.WaitForOutputAsync("Delete task 1?");
harness.AnsiInput.PushTextWithEnter("y");

var exitCode = await runTask;
```

If the input is known in advance, `TestAnsiConsoleInput` can be used directly without output coordination. Use `PushTextWithEnter` for line-based prompts such as `Confirm`, and `PushKey` or `PushCharacter` for key-based prompts.

The adapter also supports direct console creation through `SpectreConsoleAdapter.Create` for services that do not receive a command context.

## API reference

- [`SpectreConsoleAdapter`](xref:AnyCli.SpectreConsole.SpectreConsoleAdapter)
- [`SpectreCliTestHarness`](xref:AnyCli.SpectreConsole.Testing.SpectreCliTestHarness), [`TestAnsiConsoleInput`](xref:AnyCli.SpectreConsole.Testing.TestAnsiConsoleInput)
- [`SpectreHelpRenderer`](xref:AnyCli.SpectreConsole.SpectreHelpRenderer), [`SpectreHelpOptions`](xref:AnyCli.SpectreConsole.SpectreHelpOptions)
- [`SpectreCommandErrorWriter`](xref:AnyCli.SpectreConsole.SpectreCommandErrorWriter), [`SpectreErrorOptions`](xref:AnyCli.SpectreConsole.SpectreErrorOptions)
- [`SpectreConsoleOptions`](xref:AnyCli.SpectreConsole.SpectreConsoleOptions), [`DeterministicSpectreConsoleOptions`](xref:AnyCli.SpectreConsole.Testing.DeterministicSpectreConsoleOptions)
- [`WritingTo`](xref:AnyCli.SpectreConsole.WritingTo)

## Related

- [Help reference](help.md)
- [Errors reference](errors.md)
- [Expose consoles to services](../guides/expose-consoles-to-services.md)
- [Understanding help and error handling](../explanation/understanding-help-and-errors.md)
- [Styled output with Spectre.Console](../getting-started/styled-output-with-spectreconsole.md)
