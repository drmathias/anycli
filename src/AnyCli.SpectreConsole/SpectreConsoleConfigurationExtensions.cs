// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using AnyCli.Commands.Registration;
using AnyCli.Parameters.Options;

namespace AnyCli.SpectreConsole;

/// <summary>
/// Provides Spectre.Console configuration for AnyCLI applications.
/// </summary>
public static class SpectreConsoleConfigurationExtensions
{
    /// <summary>
    /// Configures the Spectre.Console settings used by command, help, interceptor, and error contexts.
    /// </summary>
    /// <param name="builder">The application builder.</param>
    /// <param name="options">The console options.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/> or <paramref name="options"/> is <see langword="null"/>.
    /// </exception>
    public static ConsoleAppBuilder ConfigureSpectreConsole(
        this ConsoleAppBuilder builder,
        SpectreConsoleOptions options)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(options);

        builder.SetApplicationFeature(options);
        return builder;
    }

    /// <summary>
    /// Configures the Spectre.Console settings used by command, help, interceptor, and error contexts.
    /// </summary>
    /// <typeparam name="TGlobalOptions">The global options type.</typeparam>
    /// <param name="builder">The application builder.</param>
    /// <param name="options">The console options.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/> or <paramref name="options"/> is <see langword="null"/>.
    /// </exception>
    public static ConsoleAppBuilder<TGlobalOptions> ConfigureSpectreConsole<TGlobalOptions>(
        this ConsoleAppBuilder<TGlobalOptions> builder,
        SpectreConsoleOptions options)
        where TGlobalOptions : class, IGlobalOptions<TGlobalOptions>
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(options);

        builder.SetApplicationFeature(options);
        return builder;
    }

    /// <summary>
    /// Configures the Spectre.Console settings used by command, help, interceptor, and error contexts.
    /// </summary>
    /// <param name="builder">The application builder.</param>
    /// <param name="options">The console options.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/> or <paramref name="options"/> is <see langword="null"/>.
    /// </exception>
    public static ConfiguredConsoleAppBuilder ConfigureSpectreConsole(
        this ConfiguredConsoleAppBuilder builder,
        SpectreConsoleOptions options)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(options);

        builder.SetApplicationFeature(options);
        return builder;
    }

    /// <summary>
    /// Configures the Spectre.Console settings used by command, help, interceptor, and error contexts.
    /// </summary>
    /// <typeparam name="TExitCode">The exit code type.</typeparam>
    /// <param name="builder">The application builder.</param>
    /// <param name="options">The console options.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/> or <paramref name="options"/> is <see langword="null"/>.
    /// </exception>
    public static ConfiguredConsoleAppBuilder<TExitCode> ConfigureSpectreConsole<TExitCode>(
        this ConfiguredConsoleAppBuilder<TExitCode> builder,
        SpectreConsoleOptions options)
        where TExitCode : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(options);

        builder.SetApplicationFeature(options);
        return builder;
    }
}
