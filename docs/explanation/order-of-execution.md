---
title: Command execution lifecycle and order of execution
description: Understand how AnyCLI resolves commands, parses arguments and global options, binds typed parameters, handles help or errors, and runs interceptors.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Order of execution

AnyCLI resolves the command path, parses the command line, binds typed values, and runs interceptors in a fixed order. The order explains which extension points can see which failures, when default value providers run, and why help and version requests bypass normal command execution.

## The happy path

For a successful command invocation, the phases are:

```text
validate the run arguments
    -> resolve the command path and parse global options
    -> parse command arguments, options, and trailing global options
    -> validate required command and global options
    -> bind typed command parameters
    -> create CommandContext<TGlobalOptions>
    -> run interceptors
    -> execute the command
    -> return the exit code
```

A few details matter:

- Command resolution and global option parsing happen in one pass. Global options may appear before, between, or after command path segments.
- Parsing checks command requirements up front. Typed conversion, defaults, and parsers run during binding, after global option requirements are validated.
- When global options are configured, the bound parameter instance is also the typed global options instance on `CommandContext<TGlobalOptions>`.
- Interceptors run only after parsing and binding succeed.

## Early exits

Some outcomes stop execution before the command body runs:

| Outcome | What happens | Do interceptors run? |
| --- | --- | --- |
| Root or command help | Help is written and the app returns `0`. | No |
| Version request | The version is written and the app returns `0`. | No |
| Parsing failure | The error pipeline runs. | No |
| Parameter validation fails | The error pipeline runs. | No |
| Parameter binding fails| The error pipeline runs. | No |
| Command body throws an exception | The exception propagates through interceptors unless an interceptor handles it. | Yes |
| Command body returns an exit code | Normal command completion. | Yes |

Help and version requests are handled during parsing, before required global options are validated and before command parameters are bound. This is why `--help` works even when required options or arguments are missing.

Parameter binding also happens before interceptors. A binding failure therefore does not reach logging, timing, or telemetry interceptors. This is deliberate: interceptors only observe commands that successfully parsed and bound.

## Interceptors and global options

Interceptors receive a `CommandInterceptorContext`. When global options are configured, the context is a `CommandInterceptorContext<TGlobalOptions>` and exposes the bound global options. Because binding already completed, those values are ready before the first interceptor runs.

Interceptors are the innermost wrapper around the command body, but the outermost wrapper around command execution after command selection and binding:

```text
first interceptor before
  second interceptor before
    command
  second interceptor after
first interceptor after
```

An interceptor can short-circuit by returning without calling `next`. The command does not run, but parsing and binding have already happened. An interceptor can also replace the cancellation token passed downstream; that token affects command execution, not the parameter binding that already completed.

When a command throws an exception, the exception travels through the interceptor pipeline. Interceptors may catch it, replace it, or let it propagate. AnyCLI does not convert command exceptions into command-line errors.

## Related

- [Interceptors reference](../reference/interceptors.md)
- [Command-line syntax](../reference/command-line-syntax.md)
- [Help reference](../reference/help.md)
- [Errors reference](../reference/errors.md)
- [Write an interceptor](../guides/write-an-interceptor.md)
- [Understanding help and error handling](understanding-help-and-errors.md)
