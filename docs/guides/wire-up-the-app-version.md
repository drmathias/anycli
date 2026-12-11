---
title: Wire up --version from MSBuild without reflection in .NET
description: Configure -v and --version in a Native AOT .NET CLI app by generating a build-time constant from the MSBuild Version property or reading assembly metadata.
---

<!--
SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>

SPDX-License-Identifier: MIT
-->

# Wire up the app version

`-v` and `--version` display the version configured with `WithVersion`. When no version is configured, the options are omitted.

## Configure a version

```csharp
var app = ConsoleAppBuilder.Create()
    .WithVersion("1.0.0")
    .Build();
```

```bash
todo --version
```

![todo version output](../images/todo-version.png)

Hardcoding the version means it must be kept in sync with the package version. Instead, generate the version from the MSBuild `Version` property so it never drifts.

## Generate the version at build time

Add the following target to the project file. It writes a `BuildInfo` class into the intermediate output and includes it in the compilation:

```xml
<Target Name="GenerateVersionFile" BeforeTargets="BeforeBuild">
  <ItemGroup>
    <VersionFileLine Include="internal static class BuildInfo" />
    <VersionFileLine Include="{" />
    <VersionFileLine Include="    public const string Version = &quot;$(Version)&quot;%3B" />
    <VersionFileLine Include="}" />
  </ItemGroup>
  <WriteLinesToFile File="$(IntermediateOutputPath)BuildInfo.g.cs" Lines="@(VersionFileLine)" Overwrite="true" />
  <ItemGroup>
    <Compile Include="$(IntermediateOutputPath)BuildInfo.g.cs" />
  </ItemGroup>
</Target>
```

Set the version in the project file:

```xml
<PropertyGroup>
  <Version>1.2.3</Version>
</PropertyGroup>
```

Then pass the generated constant to `WithVersion`:

```csharp
var app = ConsoleAppBuilder.Create()
    .WithVersion(BuildInfo.Version)
    .Build();
```

The version is baked in at build time, so it always matches the package version and requires no reflection. If `Version` is not set, the generated constant is empty and `--version` prints nothing.

### Prerelease versions

`$(Version)` produces a clean `1.2.3`. To include a prerelease label such as `1.2.3-rc.1`, use `$(InformationalVersion)` instead:

```xml
<VersionFileLine Include="    public const string Version = &quot;$(InformationalVersion)&quot;%3B" />
```

When SourceLink is enabled, `$(InformationalVersion)` may also include a `+<commit>` suffix; trim it if a clean `--version` string is preferred.

## Alternative: read from the assembly

If you prefer not to add a build target, you can read the version from the assembly in your own code:

```csharp
.WithVersion(typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion)
```

## Related

- [Command-line syntax reference](../reference/command-line-syntax.md)
- [Publish and distribute](../getting-started/publish-and-distribute.md)
