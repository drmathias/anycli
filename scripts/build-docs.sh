#!/usr/bin/env bash
# SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
#
# SPDX-License-Identifier: MIT

set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$repo_root"

api_projects=(
    src/AnyCli/AnyCli.csproj
    src/AnyCli.Testing/AnyCli.Testing.csproj
    src/AnyCli.SpectreConsole/AnyCli.SpectreConsole.csproj
    src/AnyCli.SpectreConsole.Testing/AnyCli.SpectreConsole.Testing.csproj
)

# The DocFX metadata step reads the built Release assemblies, so build them first.
dotnet tool restore
dotnet build scripts/DocfxPlugin/DocfxPlugin.csproj --configuration Release --nologo

for project in "${api_projects[@]}"; do
    if [[ -f "$project" ]]; then
        dotnet build "$project" --configuration Release --framework net11.0 --nologo
    fi
done

# Build the HTML, then run the post-processing that adds canonical URLs, JSON-LD,
# social metadata, and the LLM index. These must run after every DocFX build.
dotnet tool run docfx docs/docfx.json
dotnet run scripts/generate-llms-txt.cs -- docs docs/_site
dotnet run scripts/add-social-meta.cs -- docs/_site

printf 'Documentation built at %s\n' "$repo_root/docs/_site"
