# SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
#
# SPDX-License-Identifier: MIT

record_step() {
    local step="$1"
    local app_dir="$2"
    local fixture_dir="$3"
    local video_path="$4"
    shift 4

    if [[ -n "${RECORDING_STEPS:-}" && " $RECORDING_STEPS " != *" $step "* ]]; then
        return
    fi

    record_new_app "$app_dir"
    record_add_anycli "$app_dir" "$PACKAGE_DIR"

    case "$step" in
        04|05|06|07|08|09|10)
            record_add_package "$app_dir" Microsoft.Extensions.DependencyInjection 11.0.0
            ;;
    esac

    case "$step" in
        05|06|07|08|09|10)
            record_add_package "$app_dir" Serilog.Extensions.Logging 10.0.0
            record_add_package "$app_dir" Serilog.Sinks.File 7.0.0
            ;;
    esac

    case "$step" in
        08|09|10)
            record_add_package "$app_dir" AnyCli.SpectreConsole "$RECORDING_PACKAGE_VERSION" "$PACKAGE_DIR"
            ;;
    esac

    record_copy_fixture "$fixture_dir" "$app_dir"
    record_build_app "$app_dir"
    record_terminal "$app_dir" "$video_path" "$@"
}

record_main() {
    PACKAGE_DIR="$(record_pack_anycli)"
    local output_dir="$RECORDING_OUTPUT_DIR/recordings/your-first-cli-app"
    local fixtures="$ROOT/docs/recordings/fixtures/your-first-cli-app"

    record_step 01 "$RECORDING_WORK_DIR/TodoCli-01" "$fixtures/step-01" \
        "$output_dir/01-first-app.webm" \
        "dotnet run -- --help" \
        "dotnet run -- list"

    record_step 02 "$RECORDING_WORK_DIR/TodoCli-02" "$fixtures/step-02" \
        "$output_dir/02-arguments-and-options.webm" \
        "dotnet run -- add \"Write docs\" --priority high" \
        "dotnet run -- list" \
        "dotnet run -- add"

    record_step 03 "$RECORDING_WORK_DIR/TodoCli-03" "$fixtures/step-03" \
        "$output_dir/03-typed-exit-codes.webm" \
        "dotnet run -- add \"Write docs\" --priority high" \
        "dotnet run -- done 1" \
        "dotnet run -- list" \
        "dotnet run -- done 99"

    record_step 04 "$RECORDING_WORK_DIR/TodoCli-04" "$fixtures/step-04" \
        "$output_dir/04-dependency-injection.webm" \
        "dotnet run -- add \"Write docs\" --priority high" \
        "dotnet run -- done 1" \
        "dotnet run -- list"

    record_step 05 "$RECORDING_WORK_DIR/TodoCli-05" "$fixtures/step-05" \
        "$output_dir/05-logging-with-interceptors.webm" \
        "dotnet run -- add \"Write docs\" --priority high" \
        "cat todo.log"

    record_step 06 "$RECORDING_WORK_DIR/TodoCli-06" "$fixtures/step-06" \
        "$output_dir/06-global-options.webm" \
        "dotnet run -- add \"Write docs\" --priority high --log-level debug" \
        "cat todo.log"

    record_step 07 "$RECORDING_WORK_DIR/TodoCli-07" "$fixtures/step-07" \
        "$output_dir/07-command-groups.webm" \
        "dotnet run -- data --help" \
        "dotnet run -- add \"Write docs\" --priority high" \
        "dotnet run -- data reset" \
        "dotnet run -- list"

    record_step 08 "$RECORDING_WORK_DIR/TodoCli-08" "$fixtures/step-08" \
        "$output_dir/08-styled-output.webm" \
        "dotnet run -- add \"Write docs\" --priority high" \
        "dotnet run -- add \"Review PR\" --priority normal" \
        "dotnet run -- list" \
        "dotnet run -- add \"Write docs\" --unknown"

    record_step 09 "$RECORDING_WORK_DIR/TodoCli-09" "$fixtures/step-09" \
        "$output_dir/09-localize-the-app.webm" \
        "TODO_LANG=es dotnet run -- add --help" \
        "TODO_LANG=es dotnet run -- list"

    record_step 10 "$RECORDING_WORK_DIR/TodoCli-10" "$fixtures/step-10" \
        "$output_dir/10-publish-and-distribute.webm" \
        "dotnet run -- --help" \
        "dotnet run -- --version"
}
