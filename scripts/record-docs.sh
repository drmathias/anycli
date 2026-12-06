#!/usr/bin/env bash
# SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
#
# SPDX-License-Identifier: MIT

set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
SCENARIO="${1:-}"

usage() {
    cat <<'USAGE'
Usage: scripts/record-docs.sh <scenario>

Available scenarios:
  your-first-cli-app

Requirements:
  asciinema, agg, expect, dotnet, python3

On macOS, install asciinema and agg with:
  brew install asciinema agg
USAGE
}

if [[ -z "$SCENARIO" || "$SCENARIO" == "-h" || "$SCENARIO" == "--help" ]]; then
    usage
    exit 0
fi

SCENARIO_SCRIPT="$ROOT/docs/recordings/$SCENARIO.sh"
if [[ ! -f "$SCENARIO_SCRIPT" ]]; then
    printf 'Unknown recording scenario: %s\n\n' "$SCENARIO" >&2
    usage >&2
    exit 1
fi

for command in asciinema agg expect dotnet python3; do
    if ! command -v "$command" >/dev/null 2>&1; then
        printf 'Missing required command: %s\n' "$command" >&2
        exit 1
    fi
done

export ROOT
export RECORDING_NAME="$SCENARIO"
export RECORDING_WORK_DIR
RECORDING_WORK_DIR="$(mktemp -d "${TMPDIR:-/tmp}/anycli-recording-$SCENARIO.XXXXXX")"
export RECORDING_OUTPUT_DIR="$ROOT/docs/images"
export RECORDING_PACKAGE_VERSION="2.0.0-docs.local"
export NUGET_PACKAGES="$RECORDING_WORK_DIR/nuget"
export DOTNET_CLI_HOME="$RECORDING_WORK_DIR/dotnet-home"
export DOTNET_NOLOGO=1
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_CLI_UI_LANGUAGE=en
export LANG=en_US.UTF-8
export LC_ALL=en_US.UTF-8
export MSBUILDTERMINALLOGGER=off

cleanup() {
    if [[ "${KEEP_RECORDING_WORK_DIR:-0}" != "1" ]]; then
        rm -rf "$RECORDING_WORK_DIR"
    else
        printf 'Kept recording workspace: %s\n' "$RECORDING_WORK_DIR"
    fi
}
trap cleanup EXIT

# shellcheck source=../docs/recordings/lib.sh
source "$ROOT/docs/recordings/lib.sh"
# shellcheck source=/dev/null
source "$SCENARIO_SCRIPT"

record_main
