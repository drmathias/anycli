---
title: "Comparing .NET CLI frameworks: AnyCLI, System.CommandLine, Spectre.Console.Cli, and ConsoleAppFramework"
description: Compare AnyCLI with System.CommandLine, Spectre.Console.Cli, ConsoleAppFramework, CliFx, and XenoAtom.CommandLine on Native AOT, programming model, DI, localization, testing, and performance.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Comparison with other CLI frameworks

AnyCLI is often compared with [Spectre.Console.Cli](https://spectreconsole.net/cli/), [ConsoleAppFramework](https://github.com/Cysharp/ConsoleAppFramework), and [System.CommandLine](https://learn.microsoft.com/dotnet/standard/commandline/). They optimize for different things. This page focuses on the differences that usually affect the choice: the programming model, Native AOT and trimming, built-in user experience, extensibility, testing, and performance.

None of these frameworks is universally better. The right choice depends on whether you value rich output, minimum overhead, or a batteries-included command-line experience.

## At a glance

| Area | AnyCLI | Spectre.Console.Cli | ConsoleAppFramework | System.CommandLine |
| --- | --- | --- | --- | --- |
| Primary model | Typed parameter objects and command classes | Settings classes and command classes | Lambdas, methods, or command classes | Explicit command, option, and argument objects |
| Parsing | Source-generated typed binding | Reflection-based conversion and dispatch | Source-generated parsing and dispatch | Object-model parser with AOT-friendly APIs |
| Native AOT | Yes (core and Spectre.Console adapter) | No | Yes | Yes |
| Trimming | Yes | No | Yes | Yes |
| Runtime footprint | Small runtime library plus analyzer | Spectre.Console stack | Generator-only, with no runtime package dependency | System.CommandLine runtime library |
| Built-in rich output | Optional, Native AOT-compatible through `AnyCli.SpectreConsole` | Built in through Spectre.Console | No | No |
| Help | Built in, fully customizable, localized | Built in, customizable | Built in, minimal customization | Built in, customizable |
| Shell completions | Roll your own via a custom command | Not supported | Not supported | Optional via `System.CommandLine.StaticCompletions` |
| Localization | Out-of-the-box with help and errors translated for seven languages | Customize or replace text | Customize or replace text | Customize or replace text |
| Dependency injection | Built-in support for any `IServiceProvider` + per-run scope | Any `IServiceProvider` — requires implementing your own resolver | Microsoft.Extensions DI only, no automatic scope | None built in; integrate manually |
| Interceptors | Yes | Yes | Yes (filters) | Actions and validators; no built-in interceptor pipeline |
| Async and cancellation | Yes | Yes | Yes | Yes |
| Global options | First-class typed options inherited by commands | No | Yes, through `ConfigureGlobalOptions` | Recursive options can act as global options |
| Typed exit codes | Yes | Manually cast to `int` | Manually cast to `int` | Manually cast to `int` |
| Built-in testing | `AnyCli.Testing` and `AnyCli.SpectreConsole.Testing` harnesses | `Spectre.Console.Testing` | No dedicated harness | In-process invocation with custom writers |
| Source changes | Parameter types are `partial` and generated | Settings classes use attributes | Command methods and parameters are generated | Explicit command, option, and argument declarations |

## Native AOT and trimming

Native AOT is the biggest practical divider.

**AnyCLI** is designed around source-generated parameter binding and an AOT-compatible runtime path. Both the core `AnyCli` package and the optional `AnyCli.SpectreConsole` adapter are marked AOT-compatible and trimming-compatible, command registration is generated, and the normal parsing path does not require runtime reflection. This lets you pair Spectre.Console tables, markup, and styled help with `PublishAot=true`. Overall AOT compatibility still depends on your application code and any custom parsers or providers you write.

**Spectre.Console.Cli** is not AOT- or trimming-compatible. Its project explicitly marks the package as not AOT-compatible and not trimmable, and its command application uses reflection and dynamic code. It can still be used in normal JIT applications, but publishing with `PublishAot=true` is not a supported path.

**ConsoleAppFramework** is explicitly built for Native AOT: it generates parsing, routing, help, and dispatch code and claims zero runtime reflection and zero allocation on its hot path. Its generator-only model is one of its biggest strengths. When using features such as JSON object binding, its documentation notes that source-generated JSON metadata may be required for AOT.

**System.CommandLine** is trim-friendly and AOT-capable. Its core package is marked trimmable and AOT-compatible and is designed to work with Native AOT. It is not source-generated like AnyCLI or ConsoleAppFramework, so the tradeoff is a more explicit object model and higher dispatch overhead rather than reflection-based binding.

If Native AOT or aggressive trimming is a hard requirement, AnyCLI, ConsoleAppFramework, and System.CommandLine are all viable. Spectre.Console.Cli is the outlier.

## Programming model

AnyCLI uses typed parameter objects:

```csharp
public sealed partial record GreetParameters
{
    [Argument(0)]
    public required string Name { get; init; }
}
```

Commands are ordinary classes that receive the bound parameter object. Global options are inherited through parameter types, so a command parameter type can expose both command-specific values and shared application options.

Spectre.Console.Cli uses settings classes:

```csharp
public sealed class GreetSettings : CommandSettings
{
    [CommandArgument(0, "<name>")]
    public required string Name { get; init; }
}
```

This is familiar and attribute-driven, and it pairs naturally with Spectre.Console rendering.

ConsoleAppFramework is more method and lambda-centric. Parameters come from method signatures, lambdas, or command classes, and documentation comments can describe options instead of attributes. It is compact and fast, but it feels more like writing generated command functions than declaring a typed parameter model.

System.CommandLine is built around an explicit command model. You construct `Command`, `Option`, and `Argument` objects, then read values from `ParseResult` in an action. It is flexible and testable, but more verbose than a typed parameter object and does not provide the same generated binding layer.

## Help, errors, and localization

AnyCLI includes a complete help and error pipeline:

- help renderers
- structured command errors
- "did you mean" suggestions for mistyped command and option names
- configurable error handlers and writers
- exit code providers
- localized help headings and error messages in seven languages (English, French, German, Spanish, Brazilian Portuguese, Italian, and Dutch)
- a Native AOT-compatible Spectre.Console adapter for styled help and errors

Spectre.Console.Cli has strong built-in help rendering because it is part of the Spectre.Console ecosystem. Its output is visually rich, but the package is reflection-based and not AOT-safe. Localization and error presentation are customized through the Spectre help and error infrastructure.

ConsoleAppFramework generates help and handles help/version output efficiently. It does not offer many customization options nor rich rendering, which is consistent with its minimal, performance-first design.

System.CommandLine provides built-in help, version handling, parsing errors, shell completions, and response files. Help output is customizable, but it is plain-text and does not include the localized help and structured error pipeline that AnyCLI provides out of the box.

AnyCLI does not ship shell completion scripts or a completion protocol. Its `CommandContext` exposes `ApplicationInfo`, including the command tree, arguments, options, global options, and framework options, so an application can generate static completions or implement dynamic completion as a dedicated command. The application is responsible for tokenizing the partial command line and mapping it to the metadata.

## Dependency injection and extensibility

AnyCLI accepts any `IServiceProvider`, including `Microsoft.Extensions.DependencyInjection`. Commands, interceptors, parsers, default value providers, help and error services can be resolved through DI or created from a public parameterless constructor. When the provider exposes `IServiceScopeFactory`, AnyCLI creates one scope per command run and disposes it when the run completes. Interceptors are a first-class pipeline around command execution.

Spectre.Console.Cli has its own type registrar and documented Microsoft DI integration. It supports command interceptors and custom type converters.

ConsoleAppFramework supports DI through `ConfigureServices` and integrates with Microsoft.Extensions components. It uses filters rather than command interceptors.

System.CommandLine does not ship a built-in dependency injection model. You integrate DI manually through command actions, validators, completion sources, or custom middleware around invocation.

## Rich terminal output

Spectre.Console.Cli is a natural choice when rich Spectre.Console output is the central requirement and Native AOT is not needed.

AnyCLI keeps rich output optional and AOT-compatible. The core package stays focused on parsing, help, errors, and dispatch; the `AnyCli.SpectreConsole` package adds styled help, error rendering, tables, markup, and other Spectre.Console features without making Spectre a dependency of the core library or giving up Native AOT.

ConsoleAppFramework does not include a rendering layer. You can still use Spectre.Console or another library from command code, but it is not part of the framework's command-line UX.

System.CommandLine is also plain-text by default. It focuses on parsing, help, completions, and invocation rather than rich terminal rendering.

## Performance and startup

As a general summary:

- ConsoleAppFramework is usually the fastest command dispatch option and has the smallest generated runtime footprint.
<!-- anycli-performance:start -->
- AnyCLI invokes in around one microsecond (~1,323 ns) — slower than `ConsoleAppFramework`, yet faster than `System.CommandLine` and `Spectre.Console.Cli`, while providing a stronger built-in help, error, and localization layer.
<!-- anycli-performance:end -->
- System.CommandLine sits between AnyCLI and Spectre.Console.Cli on in-process invocation cost. Its Native AOT cold start is competitive with the other AOT-capable frameworks.
- Spectre.Console.Cli carries Spectre.Console's rendering and reflection costs, and it cannot be measured fairly in a Native AOT comparison because it does not support AOT.

See the [benchmarks page](benchmarks.md) for the current numbers and environment.

## Other frameworks in the benchmarks

The [benchmarks page](benchmarks.md) also measures two other popular AOT-capable .NET CLI libraries:

- **[CliFx](https://github.com/Tyrrrz/CliFx)** models commands as attribute-annotated classes implementing `ICommand` with `[CommandParameter]` and `[CommandOption]`. It includes built-in console abstractions and testing support, and works with Native AOT.
- **[XenoAtom.CommandLine](https://github.com/XenoAtom/XenoAtom.CommandLine)** is a lightweight, Native AOT-compatible command-line parser with a compact `Mono.Options`-inspired API and very fast Native AOT cold start.

## Choosing

Choose **AnyCLI** when you want:

- Native AOT and trimming (including with Spectre.Console rendering)
- a conventional .NET command and DI model with per-run scopes
- built-in localization, structured error handling, and typo suggestions
- customizability, end-to-end testing harnesses, and low overhead
- strongly typed parameters, global options, and exit codes

Choose **Spectre.Console.Cli** when you want:

- Spectre.Console’s rendering and help experience as the primary feature without requiring Native AOT
- an established package with many contributors

Choose **ConsoleAppFramework** when you want:

- Native AOT and trimming
- the lowest possible dispatch and startup overhead with minimal runtime dependencies

Choose **System.CommandLine** when you want:

- Native AOT and trimming
- a general-purpose parser maintained by Microsoft
- built-in shell completions and response files

## Further reading

- [AnyCLI getting started](../getting-started/your-first-cli-app.md)
- [AnyCLI Spectre.Console adapter](../reference/spectre-console-adapter.md)
- [Spectre.Console.Cli documentation](https://spectreconsole.net/cli/)
- [ConsoleAppFramework documentation](https://github.com/Cysharp/ConsoleAppFramework)
- [System.CommandLine documentation](https://learn.microsoft.com/dotnet/standard/commandline/)
