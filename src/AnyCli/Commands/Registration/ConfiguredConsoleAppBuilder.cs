// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Diagnostics.CodeAnalysis;

namespace AnyCli.Commands.Registration;

/// <summary>
/// Finishes configuring a <see cref="ConsoleApp"/> after commands have been configured.
/// </summary>
public class ConfiguredConsoleAppBuilder
{
    internal ConfiguredConsoleAppBuilder(ConsoleAppBuilder builder)
    {
        Builder = builder;
    }

    internal ConsoleAppBuilder Builder { get; }

    internal void SetApplicationFeature<TFeature>(TFeature feature)
        where TFeature : class =>
        Builder.SetApplicationFeature(feature);

    /// <summary>
    /// Sets the application name.
    /// </summary>
    /// <param name="name">The application name.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    public virtual ConfiguredConsoleAppBuilder WithName(string name)
    {
        Builder.WithName(name);
        return this;
    }

    /// <summary>
    /// Sets the application version.
    /// </summary>
    /// <param name="version">The application version.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="version"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    public virtual ConfiguredConsoleAppBuilder WithVersion(string version)
    {
        Builder.WithVersion(version);
        return this;
    }

    /// <summary>
    /// Sets the service provider used to resolve commands.
    /// </summary>
    /// <param name="serviceProvider">The service provider.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="serviceProvider"/> is <see langword="null"/>.
    /// </exception>
    public virtual ConfiguredConsoleAppBuilder UseServiceProvider(IServiceProvider serviceProvider)
    {
        Builder.UseServiceProvider(serviceProvider);
        return this;
    }

    /// <summary>
    /// Registers a command execution interceptor.
    /// </summary>
    /// <typeparam name="TInterceptor">The interceptor type.</typeparam>
    /// <returns>The current builder.</returns>
    /// <remarks>
    /// Interceptors run in registration order before the command and in reverse order after it.
    /// When the interceptor is registered in the configured service provider, that instance is used;
    /// otherwise, a public parameterless constructor is used.
    /// </remarks>
    public virtual ConfiguredConsoleAppBuilder AddInterceptor<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TInterceptor>()
        where TInterceptor : class, ICommandInterceptor
    {
        Builder.AddInterceptor<TInterceptor>();
        return this;
    }

    /// <summary>
    /// Configures localization for built-in command-line messages.
    /// </summary>
    /// <param name="localization">The localization options.</param>
    /// <returns>The current builder.</returns>
    public virtual ConfiguredConsoleAppBuilder ConfigureLocalization(
        LocalizationOptions localization)
    {
        Builder.ConfigureLocalization(localization);
        return this;
    }

    /// <summary>
    /// Configures command-line help output.
    /// </summary>
    /// <param name="configure">The configuration callback.</param>
    /// <returns>The current builder.</returns>
    public virtual ConfiguredConsoleAppBuilder ConfigureHelp(
        Action<HelpConfigurationBuilder> configure)
    {
        Builder.ConfigureHelp(configure);
        return this;
    }

    /// <summary>
    /// Configures command-line error handling.
    /// </summary>
    /// <param name="configure">The configuration callback.</param>
    /// <returns>The current builder.</returns>
    public virtual ConfiguredConsoleAppBuilder ConfigureErrorHandling(
        Action<CommandErrorHandlingBuilder> configure)
    {
        Builder.ConfigureErrorHandling(configure);
        return this;
    }

    /// <summary>
    /// Creates the configured application.
    /// </summary>
    /// <returns>A new <see cref="ConsoleApp"/> instance.</returns>
    public ConsoleApp Build() => Builder.Build();
}
