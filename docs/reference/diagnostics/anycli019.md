---
title: "ANYCLI019: Interceptor exit code mismatch"
description: Fix AnyCLI analyzer error ANYCLI019 by calling ConfigureCommands<TExitCode>() on ConsoleAppBuilder to match the interceptor exit code type.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# ANYCLI019: Interceptor exit code mismatch

| Property | Value |
| --- | --- |
| Rule ID | `ANYCLI019` |
| Title | Interceptor exit code mismatch |
| Category | `AnyCli` |
| Diagnostic type | Analyzer |
| Enabled by default | Yes |
| Default severity | Error |
| Code fix available | No |

## Cause

An interceptor requires a command exit code type that the application does not configure.

## Resolution

Call `ConfigureCommands<TExitCode>(...)` with the required exit code type on the application builder:

```csharp
var app = ConsoleAppBuilder.Create()
    .WithName("todo")
    .ConfigureCommands<TodoExitCode>(commands => commands
        .AddAsyncCommand<ListCommand>("list"))
    .AddInterceptor<LoggingInterceptor>() // implements ICommandInterceptorWithExitCode<TodoExitCode>
    .Build();
```

## Related

- [Diagnostics overview](../diagnostics.md)
- [Interceptors reference](../interceptors.md)
- [Write an interceptor](../../guides/write-an-interceptor.md)
