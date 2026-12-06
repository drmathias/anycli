# SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
#
# SPDX-License-Identifier: MIT

record_main() {
    local app_dir="$RECORDING_WORK_DIR/TodoCli"
    local package_dir

    package_dir="$(record_pack_anycli)"
    record_new_app "$app_dir"
    record_add_anycli "$app_dir" "$package_dir"
    record_extract_codeblock \
        "$ROOT/docs/getting-started/your-first-cli-app.md" \
        'Replace `Program.cs` with the following:' \
        > "$app_dir/Program.cs"
    record_build_app "$app_dir"

    record_terminal \
        "$app_dir" \
        "$RECORDING_OUTPUT_DIR/your-first-cli-app.gif" \
        "dotnet run -- --help" \
        "dotnet run -- list"
}
