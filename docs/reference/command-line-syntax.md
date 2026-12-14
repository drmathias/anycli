---
title: Command-line syntax reference
description: Reference for positional arguments, long and short options, grouped boolean flags, end-of-options (--), global options, help, version, and errors in AnyCLI.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Command-line syntax

This page summarizes the command-line forms AnyCLI accepts. For exact attribute and parser APIs, see the [API reference](#api-reference) below.

## Arguments

Arguments are positional values and are matched in declaration order:

```bash
copy input.txt output.txt
```

A required argument must be present. An optional argument can be omitted. Variadic arguments consume the remaining positional values up to their configured maximum.

## Options

Options can use separate values or `=`:

```bash
list --status open
list --status=open
list -s open
list -s=open
```

Short flag options can be grouped:

```bash
run -vq
```

Grouped short options that take values are not supported; supply value-taking short options separately.

## Boolean options

A boolean option is a flag:

```bash
run --verbose
run --verbose=false
```

## End of options

Use `--` to stop option parsing. Remaining tokens are treated as positional values:

```bash
run -- --literal-value
```

## Global options

Global options can appear before or after the command name:

```bash
todo --log-level debug list
todo list --log-level debug
```

## Help and version

`-h` and `--help` display help. When an application version is configured, `-v` and `--version` display it.

## Errors

Command-line parsing failures are structured errors. Unknown command and option names can include "did you mean" suggestions. By default errors are written to standard error and return exit code `2`. Error output and exit codes can be customized through `ConfigureErrorHandling`.

See [Errors reference](errors.md) and [Customize command-line errors](../guides/customize-command-line-errors.md).

## API reference

- [`ArgumentAttribute`](xref:AnyCli.Parameters.Arguments.ArgumentAttribute), [`OptionalArgumentAttribute`](xref:AnyCli.Parameters.Arguments.OptionalArgumentAttribute), [`VariadicArgumentAttribute`](xref:AnyCli.Parameters.Arguments.VariadicArgumentAttribute)
- [`OptionAttribute`](xref:AnyCli.Parameters.Options.OptionAttribute), [`RequiredOptionAttribute`](xref:AnyCli.Parameters.Options.RequiredOptionAttribute), [`GlobalOptionsAttribute`](xref:AnyCli.Parameters.Options.GlobalOptionsAttribute)

## Related

- [Parameter attributes](parameter-attributes.md)
- [Arguments and options tutorial](../getting-started/arguments-and-options.md)
