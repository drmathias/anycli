# SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
#
# SPDX-License-Identifier: MIT

record_main() {
    local package_dir
    local app_dir="$RECORDING_WORK_DIR/OptionalArguments"
    local fixture_dir="$ROOT/docs/recordings/fixtures/guides/optional-and-variadic-arguments"
    local output_dir="$RECORDING_OUTPUT_DIR/recordings/guides"

    package_dir="$(record_pack_anycli)"

    record_new_app "$app_dir"
    record_add_anycli "$app_dir" "$package_dir"
    record_copy_fixture "$fixture_dir" "$app_dir"
    record_build_app "$app_dir"

    record_terminal "$app_dir" "$output_dir/optional-and-variadic-arguments.webm" \
        "dotnet run -- copy input.txt" \
        "dotnet run -- copy input.txt output.txt" \
        "dotnet run -- tag docs" \
        "dotnet run -- tag docs release urgent" \
        "dotnet run -- tag"
}
