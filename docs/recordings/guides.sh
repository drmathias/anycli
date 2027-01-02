# SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
#
# SPDX-License-Identifier: MIT

record_guide_app() {
    local name="$1"
    local app_dir="$RECORDING_WORK_DIR/Guide-$name"

    record_new_app "$app_dir"
    record_add_anycli "$app_dir" "$PACKAGE_DIR"
    printf '%s\n' "$app_dir"
}

record_guide_finish() {
    local name="$1"
    local app_dir="$2"

    record_copy_fixture "$ROOT/docs/recordings/fixtures/guides/$name" "$app_dir"
    record_build_app "$app_dir"
}

record_guide_video() {
    local name="$1"
    local app_dir="$2"
    shift 2

    record_terminal "$app_dir" "$GUIDE_OUTPUT_DIR/$name.webm" "$@"
}

record_guide_required_options() {
    local app_dir
    app_dir="$(record_guide_app required-options)"
    record_guide_finish required-options "$app_dir"
    record_guide_video required-options "$app_dir" \
        "dotnet run -- deploy --environment staging" \
        "dotnet run -- deploy"
}

record_guide_repeated_options() {
    local app_dir
    app_dir="$(record_guide_app repeated-options)"
    record_guide_finish repeated-options "$app_dir"
    record_guide_video repeated-options "$app_dir" \
        "dotnet run -- add \"Write docs\" --tag docs --tag release" \
        "dotnet run -- add \"Ship release\" -t docs -t release -t urgent" \
        "dotnet run -- rename --name a --name b"
}

record_guide_default_values() {
    local app_dir
    app_dir="$(record_guide_app default-values)"
    record_guide_finish default-values "$app_dir"
    record_guide_video default-values "$app_dir" \
        "dotnet run -- show" \
        "dotnet run -- show --count 3 --status closed" \
        "dotnet run -- show \"Susan\" --count 1"
}

record_guide_hint_values() {
    local app_dir
    app_dir="$(record_guide_app hint-values)"
    record_guide_finish hint-values "$app_dir"
    record_guide_video hint-values "$app_dir" \
        "dotnet run -- render --help" \
        "dotnet run -- render staging --format json-lines --color always"
}

record_guide_custom_value_parsers() {
    local app_dir
    app_dir="$(record_guide_app custom-value-parsers)"
    record_guide_finish custom-value-parsers "$app_dir"
    record_guide_video custom-value-parsers "$app_dir" \
        "dotnet run -- create \"My First Post\"" \
        "dotnet run -- inspect --ticket 42" \
        "dotnet run -- inspect --ticket abc"
}

record_guide_write_an_interceptor() {
    local app_dir
    app_dir="$(record_guide_app write-an-interceptor)"
    record_guide_finish write-an-interceptor "$app_dir"
    record_guide_video write-an-interceptor "$app_dir" \
        "dotnet run -- add \"Write docs\""
}

record_guide_handle_cancellation() {
    local app_dir
    app_dir="$(record_guide_app handle-cancellation)"
    record_add_package "$app_dir" AnyCli.SpectreConsole "$RECORDING_PACKAGE_VERSION" "$PACKAGE_DIR"
    record_guide_finish handle-cancellation "$app_dir"
    record_guide_video handle-cancellation "$app_dir" \
        "^C5:dotnet run --no-build -- wait"
}

record_guide_customize_help_output() {
    local app_dir
    app_dir="$(record_guide_app customize-help-output)"
    record_guide_finish customize-help-output "$app_dir"
    record_guide_video customize-help-output "$app_dir" \
        "dotnet run -- --help" \
        "dotnet run -- greet --help"
}

record_guide_customize_command_line_errors() {
    local app_dir
    app_dir="$(record_guide_app customize-command-line-errors)"
    record_guide_finish customize-command-line-errors "$app_dir"
    record_guide_video customize-command-line-errors "$app_dir" \
        "dotnet run -- run --unknown"
}

record_guide_suggest_corrections_for_typos() {
    local app_dir
    app_dir="$(record_guide_app suggest-corrections-for-typos)"
    record_guide_finish suggest-corrections-for-typos "$app_dir"
    record_guide_video suggest-corrections-for-typos "$app_dir" \
        "dotnet run -- remot" \
        "dotnet run -- remote ad" \
        "dotnet run -- list --verbsoe"
    record_guide_video suggest-corrections-for-typos-one-of "$app_dir" \
        "dotnet run -- list --forma"

    local styled_dir
    styled_dir="$(record_guide_app suggest-corrections-for-typos-spectre)"
    record_add_package "$styled_dir" AnyCli.SpectreConsole "$RECORDING_PACKAGE_VERSION" "$PACKAGE_DIR"
    record_guide_finish suggest-corrections-for-typos-spectre "$styled_dir"
    record_guide_video suggest-corrections-for-typos-styled "$styled_dir" \
        "dotnet run -- remot" \
        "dotnet run -- list --verbsoe" \
        "dotnet run -- list --forma"

    local newline_dir
    newline_dir="$(record_guide_app suggest-corrections-for-typos-newline)"
    record_add_package "$newline_dir" AnyCli.SpectreConsole "$RECORDING_PACKAGE_VERSION" "$PACKAGE_DIR"
    record_guide_finish suggest-corrections-for-typos-newline "$newline_dir"
    record_guide_video suggest-corrections-for-typos-newline "$newline_dir" \
        "dotnet run -- remot" \
        "dotnet run -- list --verbsoe"
}

record_guide_localize_help_and_errors() {
    local app_dir
    app_dir="$(record_guide_app localize-help-and-errors)"
    record_guide_finish localize-help-and-errors "$app_dir"
    record_guide_video localize-help-and-errors "$app_dir" \
        "TODO_LANG=de dotnet run -- --help" \
        "TODO_LANG=de dotnet run -- missing"
}

record_main() {
    PACKAGE_DIR="$(record_pack_anycli)"
    GUIDE_OUTPUT_DIR="$RECORDING_OUTPUT_DIR/recordings/guides"

    local guides="${RECORDING_GUIDES:-required-options repeated-options default-values hint-values custom-value-parsers write-an-interceptor handle-cancellation customize-help-output customize-command-line-errors suggest-corrections-for-typos localize-help-and-errors}"
    local guide

    for guide in $guides; do
        case "$guide" in
            required-options) record_guide_required_options ;;
            repeated-options) record_guide_repeated_options ;;
            default-values) record_guide_default_values ;;
            hint-values) record_guide_hint_values ;;
            custom-value-parsers) record_guide_custom_value_parsers ;;
            write-an-interceptor) record_guide_write_an_interceptor ;;
            handle-cancellation) record_guide_handle_cancellation ;;
            customize-help-output) record_guide_customize_help_output ;;
            customize-command-line-errors) record_guide_customize_command_line_errors ;;
            suggest-corrections-for-typos) record_guide_suggest_corrections_for_typos ;;
            localize-help-and-errors) record_guide_localize_help_and_errors ;;
            *) printf 'Unknown guide recording: %s\n' "$guide" >&2; return 1 ;;
        esac
    done
}
