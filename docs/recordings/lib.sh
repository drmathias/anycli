# SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
#
# SPDX-License-Identifier: MIT

record_pack_anycli() {
    local package_dir="$RECORDING_WORK_DIR/packages"

    mkdir -p "$package_dir"
    dotnet pack "$ROOT/src/AnyCli/AnyCli.csproj" \
        --configuration Release \
        --output "$package_dir" \
        --nologo \
        "-p:PackageVersion=$RECORDING_PACKAGE_VERSION" >/dev/null

    printf '%s\n' "$package_dir"
}

record_new_app() {
    local app_dir="$1"

    dotnet new console \
        --name "$(basename "$app_dir")" \
        --output "$app_dir" \
        --framework net11.0 \
        --no-restore >/dev/null
}

record_add_anycli() {
    local app_dir="$1"
    local package_dir="$2"

    cat > "$app_dir/NuGet.config" <<NUGET
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$package_dir" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
NUGET

    dotnet add "$app_dir" package AnyCli \
        --version "$RECORDING_PACKAGE_VERSION" \
        --source "$package_dir" \
        --no-restore >/dev/null

    dotnet restore "$app_dir" --nologo >/dev/null
}

record_extract_codeblock() {
    local markdown_file="$1"
    local marker="$2"

    python3 - "$markdown_file" "$marker" <<'PY'
import re
import sys

path, marker = sys.argv[1], sys.argv[2]
text = open(path, encoding="utf-8").read()
start = text.find(marker)
if start < 0:
    raise SystemExit(f"Marker not found in {path}: {marker}")
match = re.search(r"```csharp\n(.*?)\n```", text[start:], re.S)
if not match:
    raise SystemExit(f"No C# code block found after marker in {path}")
print(match.group(1))
PY
}

record_build_app() {
    local app_dir="$1"

    dotnet build "$app_dir" --nologo >/dev/null
}

record_terminal() {
    local app_dir="$1"
    local gif_path="$2"
    shift 2

    local cast_path="$RECORDING_WORK_DIR/$RECORDING_NAME.cast"
    local commands_path="$RECORDING_WORK_DIR/$RECORDING_NAME.commands"
    local expect_path="$RECORDING_WORK_DIR/$RECORDING_NAME.expect"
    local zdotdir="$RECORDING_WORK_DIR/zdot"
    local demo_home="$RECORDING_WORK_DIR/home"

    mkdir -p "$zdotdir" "$demo_home" "$(dirname "$gif_path")"
    printf '%s\n' "$@" > "$commands_path"

    cat > "$zdotdir/.zshrc" <<'ZSHRC'
PROMPT='$ '
RPROMPT=''
PROMPT_EOL_MARK=''
unsetopt PROMPT_SP
ZSHRC

    cat > "$expect_path" <<'EXPECT'
set timeout 60
log_user 0

proc type {text} {
    foreach char [split $text ""] {
        send -- $char
        after 30
    }
    send -- "\r"
}

set command_file [open $::env(RECORDING_COMMANDS) r]
set commands {}
while {[gets $command_file line] >= 0} {
    if {$line ne ""} {
        lappend commands $line
    }
}
close $command_file

spawn -noecho asciinema rec \
    --overwrite \
    --quiet \
    --window-size 90x14 \
    --idle-time-limit 1 \
    --command "zsh -i" \
    $::env(RECORDING_CAST)

expect -re {\$ }
after 500

foreach command $commands {
    type $command
    expect -re {\$ }
    after 1500
}

send -- "\004"
expect eof
EXPECT

    export RECORDING_CAST="$cast_path"
    export RECORDING_COMMANDS="$commands_path"
    export ZDOTDIR="$zdotdir"
    export HOME="$demo_home"

    (cd "$app_dir" && expect "$expect_path")

    agg \
        --quiet \
        --theme github-dark \
        --font-size 16 \
        --cols 90 \
        --rows 14 \
        --last-frame-duration 3 \
        --select 0.1.. \
        "$cast_path" \
        "$gif_path"

    printf 'Wrote %s\n' "$gif_path"
}
