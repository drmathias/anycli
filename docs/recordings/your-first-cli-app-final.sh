# SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
#
# SPDX-License-Identifier: MIT

record_main() {
    local package_dir
    local app_dir="$RECORDING_WORK_DIR/TodoCli-final"
    local fixture_dir="$ROOT/docs/recordings/fixtures/your-first-cli-app/step-10"
    local bin_dir="$RECORDING_WORK_DIR/bin"
    local output_dir="$RECORDING_OUTPUT_DIR/recordings/your-first-cli-app"

    package_dir="$(record_pack_anycli)"

    record_new_app "$app_dir"
    record_add_anycli "$app_dir" "$package_dir"
    record_add_package "$app_dir" Microsoft.Extensions.DependencyInjection 11.0.0
    record_add_package "$app_dir" Serilog.Extensions.Logging 10.0.0
    record_add_package "$app_dir" Serilog.Sinks.File 7.0.0
    record_add_package "$app_dir" AnyCli.SpectreConsole "$RECORDING_PACKAGE_VERSION" "$package_dir"
    record_copy_fixture "$fixture_dir" "$app_dir"
    record_publish_aot "$app_dir" "$bin_dir"

    export PATH="$bin_dir:$PATH"
    export RECORDING_TYPE_DELAY_MS="${RECORDING_TYPE_DELAY_MS:-133}"
    export RECORDING_HELP_ROWS="${RECORDING_HELP_ROWS:-28}"

    record_terminal "$app_dir" "$output_dir/00-final-app.webm" \
        "todo --version" \
        "todo --help" \
        "todo add --help" \
        "todo add \"Write docs\" --priority high" \
        "todo add \"Review PR\" --priority normal" \
        "todo list" \
        "todo done 1" \
        "todo list" \
        "todo done 99" \
        "todo data --help" \
        "todo data reset" \
        "todo list"
}