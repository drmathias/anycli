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
    dotnet pack "$ROOT/src/AnyCli.SpectreConsole/AnyCli.SpectreConsole.csproj" \
        --configuration Release \
        --output "$package_dir" \
        --nologo \
        "-p:PackageVersion=$RECORDING_PACKAGE_VERSION" >/dev/null

    printf '%s\n' "$package_dir"
}

record_new_app() {
    local app_dir="$1"
    local project_name="${2:-TodoCli}"

    dotnet new console \
        --name "$project_name" \
        --output "$app_dir" \
        --framework net11.0 \
        --no-restore >/dev/null

    python3 - "$app_dir/$project_name.csproj" <<'PY'
from pathlib import Path
import sys

project = Path(sys.argv[1])
text = project.read_text()
if "<NuGetAudit>" not in text:
    text = text.replace(
        "</PropertyGroup>",
        "    <NuGetAudit>false</NuGetAudit>\n  </PropertyGroup>",
        1)
project.write_text(text)
PY
}

record_configure_packages() {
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
}

record_add_package() {
    local app_dir="$1"
    local package_id="$2"
    local package_version="$3"
    local package_source="${4:-}"

    if [[ -n "$package_source" ]]; then
        dotnet add "$app_dir" package "$package_id" \
            --version "$package_version" \
            --source "$package_source" \
            --no-restore >/dev/null
    else
        dotnet add "$app_dir" package "$package_id" \
            --version "$package_version" \
            --no-restore >/dev/null
    fi
}

record_add_anycli() {
    local app_dir="$1"
    local package_dir="$2"

    record_configure_packages "$app_dir" "$package_dir"
    record_add_package "$app_dir" AnyCli "$RECORDING_PACKAGE_VERSION" "$package_dir"
    dotnet restore "$app_dir" --nologo >/dev/null
}

record_copy_fixture() {
    local fixture_dir="$1"
    local app_dir="$2"

    python3 - "$fixture_dir/Program.cs" "$app_dir/Program.cs" <<'PY'
from pathlib import Path
import sys

source, destination = sys.argv[1], sys.argv[2]
text = Path(source).read_text()
old = """    public static string DataPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TodoCli",
        "todo.json");"""
new = """    public static string DataPath { get; } =
        Environment.GetEnvironmentVariable("ANYCLI_RECORDING_DATA_PATH")
        ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TodoCli",
            "todo.json");"""
if old in text:
    text = text.replace(old, new, 1)
Path(destination).write_text(text)
PY

    if [[ -f "$fixture_dir/HelpDescriptions.resx" ]]; then
        cp "$fixture_dir/HelpDescriptions.resx" "$app_dir/HelpDescriptions.resx"
        cp "$fixture_dir/HelpDescriptions.es.resx" "$app_dir/HelpDescriptions.es.resx"
    fi
}

record_build_app() {
    local app_dir="$1"
    local log_path="$RECORDING_WORK_DIR/build-$(basename "$app_dir").log"

    if ! dotnet build "$app_dir" --nologo >"$log_path" 2>&1; then
        cat "$log_path" >&2
        return 1
    fi
}

record_publish_aot() {
    local app_dir="$1"
    local output_dir="$2"
    local rid
    local log_path="$RECORDING_WORK_DIR/aot-publish-$(basename "$app_dir").log"

    rid="$(dotnet --info | awk '/RID:/{print $2; exit}')"
    if [[ -z "$rid" ]]; then
        printf 'Unable to determine the .NET runtime identifier.
' >&2
        return 1
    fi

    if ! dotnet publish "$app_dir" \
        --configuration Release \
        --runtime "$rid" \
        "-p:PublishAot=true" \
        --nologo >"$log_path" 2>&1; then
        cat "$log_path" >&2
        return 1
    fi

    local binary
    binary="$(find "$app_dir/bin/Release" -path '*/publish/TodoCli' -type f | head -n 1)"
    if [[ -z "$binary" ]]; then
        printf 'Native AOT publish did not produce a TodoCli executable.\n' >&2
        return 1
    fi

    mkdir -p "$output_dir"
    cp "$binary" "$output_dir/todo"
    printf 'Published %s\n' "$output_dir/todo"
}

record_terminal() {
    local app_dir="$1"
    local video_path="$2"
    shift 2

    local run_name
    run_name="$(basename "$video_path" .webm)"
    local base_path="${video_path%.webm}"
    local webm_path="$base_path.webm"
    local mp4_path="$base_path.mp4"
    local poster_path="$base_path.webp"
    local gif_path="$RECORDING_WORK_DIR/$run_name.gif"
    local cast_path="$RECORDING_WORK_DIR/$run_name.cast"
    local commands_path="$RECORDING_WORK_DIR/$run_name.commands"
    local expect_path="$RECORDING_WORK_DIR/$run_name.expect"
    local zdotdir="$RECORDING_WORK_DIR/zdot-$run_name"
    local demo_home="$RECORDING_WORK_DIR/home-$run_name"
    local demo_data="$RECORDING_WORK_DIR/data-$run_name/todo.json"
    local rows="${RECORDING_ROWS:-14}"

    for command_text in "$@"; do
        if [[ "$command_text" == *"--help"* ]]; then
            rows="${RECORDING_HELP_ROWS:-20}"
            break
        fi
    done

    mkdir -p "$zdotdir" "$demo_home" "$(dirname "$demo_data")" "$(dirname "$video_path")"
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
set type_delay 30
set rows 20

if {[info exists ::env(RECORDING_WINDOW_ROWS)]} {
    set rows $::env(RECORDING_WINDOW_ROWS)
}

if {[info exists ::env(RECORDING_TYPE_DELAY_MS)]} {
    set type_delay $::env(RECORDING_TYPE_DELAY_MS)
}

proc type {text} {
    foreach char [split $text ""] {
        send -- $char
        after $::type_delay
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
    --window-size "90x$rows" \
    --idle-time-limit 1 \
    --command "zsh -i" \
    $::env(RECORDING_CAST)

expect -re {\$ }
after 500

foreach command $commands {
    if {[regexp {^\^C([0-9]+):(.*)$} $command whole delay real_command]} {
        type $real_command
        after [expr {$delay * 1000}]
        send -- "\003"
        expect -re {\$ }
        after 1500
        continue
    }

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
    export ANYCLI_RECORDING_DATA_PATH="$demo_data"
    export RECORDING_WINDOW_ROWS="$rows"

    (cd "$app_dir" && expect "$expect_path")

    agg \
        --quiet \
        --theme "$RECORDING_THEME" \
        --font-size "${RECORDING_FONT_SIZE:-14}" \
        --line-height "${RECORDING_LINE_HEIGHT:-1.12}" \
        --cols 90 \
        --rows "$rows" \
        --last-frame-duration 3 \
        --select 0.1.. \
        "$cast_path" \
        "$gif_path"

    ffmpeg -nostdin -y -loglevel error -i "$gif_path" -an \
        -vf "scale=trunc(iw/2)*2:trunc(ih/2)*2" \
        -c:v libvpx-vp9 -pix_fmt yuv420p -b:v 0 -crf 32 \
        "$webm_path"
    ffmpeg -nostdin -y -loglevel error -i "$gif_path" -an \
        -vf "scale=trunc(iw/2)*2:trunc(ih/2)*2" \
        -c:v libx264 -preset slow -crf 23 -pix_fmt yuv420p -movflags +faststart \
        "$mp4_path"
    ffmpeg -nostdin -y -loglevel error -i "$gif_path" -frames:v 1 \
        -c:v libwebp -quality 85 \
        "$poster_path"

    printf 'Wrote %s, %s, and %s\n' "$webm_path" "$mp4_path" "$poster_path"
}
