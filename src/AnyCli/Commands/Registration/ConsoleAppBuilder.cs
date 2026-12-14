// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Resources;


namespace AnyCli.Commands.Registration;

/// <summary>
/// Configures and creates a <see cref="ConsoleApp"/>.
/// </summary>
public sealed class ConsoleAppBuilder
{
    private readonly Dictionary<Type, object> _applicationFeatures = [];
    private readonly GlobalOptionBuilder _globalOptions = new();
    private readonly List<Func<IServiceProvider?, ICommandInterceptor>> _interceptorFactories = [];
    private Func<CommandError, int> _errorExitCodeProvider = static _ => 2;
    private Func<IServiceProvider?, CommandErrorHandlerContext, ICommandErrorHandler>? _errorHandlerFactory;
    private Func<IServiceProvider?, ICommandErrorMessageProvider>? _errorMessageProviderFactory;
    private Func<IServiceProvider?, ICommandErrorWriter> _errorWriterFactory =
        static _ => new PlainCommandErrorWriter();
    private readonly HelpFormattingOptions _helpFormatting = new();
    private IGlobalOptionsDefinition? _globalOptionsDefinition;
    private Func<IServiceProvider?, HelpRendererContext, IHelpRenderer>? _helpRendererFactory;
    private LocalizationOptions _localization = LocalizationOptions.Default;
    private IServiceProvider? _serviceProvider;
    private string? _name;
    private string? _version;
    private SuggestionOptions _suggestionOptions = new();
    private Func<IServiceProvider?, ISuggestionMatcher>? _suggestionMatcherFactory;

    private ConsoleAppBuilder()
    {
    }

    internal void SetApplicationFeature<TFeature>(TFeature feature)
        where TFeature : class
    {
        ArgumentNullException.ThrowIfNull(feature);
        _applicationFeatures[typeof(TFeature)] = feature;
    }

    /// <summary>
    /// Creates a new builder.
    /// </summary>
    /// <returns>A new <see cref="ConsoleAppBuilder"/> instance.</returns>
    public static ConsoleAppBuilder Create() => new();

    /// <summary>
    /// Sets the application name.
    /// </summary>
    /// <param name="name">The application name.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    public ConsoleAppBuilder WithName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _name = name;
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
    public ConsoleAppBuilder WithVersion(string version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        _version = version;
        return this;
    }

    /// <summary>
    /// Configures typed global options that apply to every command.
    /// </summary>
    /// <typeparam name="TGlobalOptions">The global options type.</typeparam>
    /// <returns>A builder that registers commands using <typeparamref name="TGlobalOptions"/>.</returns>
    /// <exception cref="InvalidOperationException">
    /// Global options have already been configured.
    /// </exception>
    public ConsoleAppBuilder<TGlobalOptions> AddGlobalOptions<TGlobalOptions>()
        where TGlobalOptions : class, IGlobalOptions<TGlobalOptions>
    {
        if (_globalOptionsDefinition is not null)
        {
            throw new InvalidOperationException(
                "Global options have already been configured.");
        }

        TGlobalOptions.Configure(_globalOptions);
        _globalOptionsDefinition = new GlobalOptionsDefinition<TGlobalOptions>();

        return new ConsoleAppBuilder<TGlobalOptions>(this);
    }

    /// <summary>
    /// Sets the service provider used to resolve commands.
    /// </summary>
    /// <param name="serviceProvider">The service provider.</param>
    /// <returns>The current builder.</returns>
    /// <remarks>
    /// When set, registered commands and framework services are resolved from it. Types that are
    /// not registered fall back to their public parameterless constructors. If the provider exposes
    /// <c>IServiceScopeFactory</c>, each <see cref="ConsoleApp.RunAsync(string[], IConsole, CancellationToken)"/>
    /// call creates a scope for that run, and scoped services are disposed when the run completes.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="serviceProvider"/> is <see langword="null"/>.
    /// </exception>
    public ConsoleAppBuilder UseServiceProvider(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        _serviceProvider = serviceProvider;
        return this;
    }

    /// <summary>
    /// Registers a synchronous command that does not use parameters.
    /// </summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <param name="parent">The parent command group.</param>
    /// <param name="name">The command name.</param>
    /// <param name="description">A short description shown in help output.</param>
    /// <returns>The current builder.</returns>
    /// <remarks>
    /// When the command is registered in the configured service provider, that instance is used;
    /// otherwise, a public parameterless constructor is used.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    internal CommandNode AddNoParametersCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand>(
        CommandNode parent, string name,
        HelpText description = default)
        where TCommand : NoParametersCommand
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var registration = new CommandRegistration(
            null,
            (serviceProvider, context, _, _) =>
                new ValueTask<int>(ResolveCommand<TCommand>(serviceProvider).Execute(context)),
            [],
            []);
        var command = new CommandNode(name, description) { Command = registration };
        parent.AddChild(command);
        return command;
    }

    /// <summary>
    /// Registers an asynchronous command that does not use parameters.
    /// </summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <param name="parent">The parent command group.</param>
    /// <param name="name">The command name.</param>
    /// <param name="description">A short description shown in help output.</param>
    /// <returns>The current builder.</returns>
    /// <remarks>
    /// When the command is registered in the configured service provider, that instance is used;
    /// otherwise, a public parameterless constructor is used.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    internal CommandNode AddNoParametersAsyncCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand>(
        CommandNode parent, string name,
        HelpText description = default)
        where TCommand : NoParametersAsyncCommand
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var registration = new CommandRegistration(
            null,
            (serviceProvider, context, _, cancellationToken) => new ValueTask<int>(
                ResolveCommand<TCommand>(serviceProvider).ExecuteAsync(context, cancellationToken)),
            [],
            []);
        var command = new CommandNode(name, description) { Command = registration };
        parent.AddChild(command);
        return command;
    }

    /// <summary>
    /// Registers a synchronous command that does not use parameters and returns a custom exit code enum.
    /// </summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <typeparam name="TExitCode">The exit code enum type.</typeparam>
    /// <param name="parent">The parent command group.</param>
    /// <param name="name">The command name.</param>
    /// <param name="description">A short description shown in help output.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    internal CommandNode AddNoParametersExitCodeCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand,
        TExitCode>(CommandNode parent, string name, HelpText description = default)
        where TCommand : NoParametersCommand<TExitCode>
        where TExitCode : struct, Enum
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var registration = new CommandRegistration(
            null,
            (serviceProvider, context, _, _) => new ValueTask<int>(
                Convert.ToInt32(
                    ResolveCommand<TCommand>(serviceProvider).Execute(context),
                    CultureInfo.InvariantCulture)),
            [],
            []);
        var command = new CommandNode(name, description) { Command = registration };
        parent.AddChild(command);
        return command;
    }

    /// <summary>
    /// Registers an asynchronous command that does not use parameters and returns a custom exit code enum.
    /// </summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <typeparam name="TExitCode">The exit code enum type.</typeparam>
    /// <param name="parent">The parent command group.</param>
    /// <param name="name">The command name.</param>
    /// <param name="description">A short description shown in help output.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    internal CommandNode AddNoParametersExitCodeAsyncCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand,
        TExitCode>(CommandNode parent, string name, HelpText description = default)
        where TCommand : NoParametersAsyncCommand<TExitCode>
        where TExitCode : struct, Enum
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var registration = new CommandRegistration(
            null,
            (serviceProvider, context, _, cancellationToken) => new ValueTask<int>(
                ConvertExitCodeAsync(
                    ResolveCommand<TCommand>(serviceProvider).ExecuteAsync(context, cancellationToken))),
            [],
            []);
        var command = new CommandNode(name, description) { Command = registration };
        parent.AddChild(command);
        return command;
    }

    /// <summary>
    /// Registers a synchronous command that uses typed parameters generated by the AnyCLI source generator.
    /// </summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <typeparam name="TParameters">The parameters type.</typeparam>
    /// <param name="parent">The parent command group.</param>
    /// <param name="name">The command name.</param>
    /// <param name="description">A short description shown in help output.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    internal CommandNode AddCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand,
        TParameters>(CommandNode parent, string name, HelpText description = default)
        where TCommand : class, ICommand<TParameters>
        where TParameters : class, ICommandParameters<TParameters>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var definitions = BuildParametersDefinitions<TParameters>();
        var registration = new CommandRegistration(
            (serviceProvider, commandArguments, globalOptionValues, cancellationToken) =>
                BindParametersAsync<TParameters>(
                    serviceProvider,
                    commandArguments,
                    globalOptionValues,
                    cancellationToken),
            (serviceProvider, context, parameters, _) =>
                new ValueTask<int>(
                    ResolveCommand<TCommand>(serviceProvider)
                        .Execute(context, (TParameters)parameters!)),
            definitions.Arguments,
            definitions.Options)
        {
            ParametersType = typeof(TParameters),
        };
        var command = new CommandNode(name, description) { Command = registration };
        parent.AddChild(command);
        return command;
    }

    /// <summary>
    /// Registers a synchronous command that uses typed parameters and returns a custom exit code enum.
    /// </summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <typeparam name="TParameters">The parameters type.</typeparam>
    /// <typeparam name="TExitCode">The exit code enum type.</typeparam>
    /// <param name="parent">The parent command group.</param>
    /// <param name="name">The command name.</param>
    /// <param name="description">A short description shown in help output.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    internal CommandNode AddExitCodeCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand,
        TParameters,
        TExitCode>(CommandNode parent, string name, HelpText description = default)
        where TCommand : class, ICommand<TParameters, TExitCode>
        where TParameters : class, ICommandParameters<TParameters>
        where TExitCode : struct, Enum
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var definitions = BuildParametersDefinitions<TParameters>();
        var registration = new CommandRegistration(
            (serviceProvider, commandArguments, globalOptionValues, cancellationToken) =>
                BindParametersAsync<TParameters>(
                    serviceProvider,
                    commandArguments,
                    globalOptionValues,
                    cancellationToken),
            (serviceProvider, context, parameters, _) =>
            {
                var exitCode = ResolveCommand<TCommand>(serviceProvider)
                    .Execute(context, (TParameters)parameters!);
                return new ValueTask<int>(
                    Convert.ToInt32(exitCode, CultureInfo.InvariantCulture));
            },
            definitions.Arguments,
            definitions.Options)
        {
            ParametersType = typeof(TParameters),
        };
        var command = new CommandNode(name, description) { Command = registration };
        parent.AddChild(command);
        return command;
    }

    /// <summary>
    /// Registers an asynchronous command that uses typed parameters generated by the AnyCLI source generator.
    /// </summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <typeparam name="TParameters">The parameters type.</typeparam>
    /// <param name="parent">The parent command group.</param>
    /// <param name="name">The command name.</param>
    /// <param name="description">A short description shown in help output.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    internal CommandNode AddAsyncCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand,
        TParameters>(CommandNode parent, string name, HelpText description = default)
        where TCommand : class, IAsyncCommand<TParameters>
        where TParameters : class, ICommandParameters<TParameters>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var definitions = BuildParametersDefinitions<TParameters>();
        var registration = new CommandRegistration(
            (serviceProvider, commandArguments, globalOptionValues, cancellationToken) =>
                BindParametersAsync<TParameters>(
                    serviceProvider,
                    commandArguments,
                    globalOptionValues,
                    cancellationToken),
            (serviceProvider, context, parameters, cancellationToken) => new ValueTask<int>(
                ResolveCommand<TCommand>(serviceProvider)
                    .ExecuteAsync(context, (TParameters)parameters!, cancellationToken)),
            definitions.Arguments,
            definitions.Options)
        {
            ParametersType = typeof(TParameters),
        };
        var command = new CommandNode(name, description) { Command = registration };
        parent.AddChild(command);
        return command;
    }

    /// <summary>
    /// Registers an asynchronous command that uses typed parameters and returns a custom exit code enum.
    /// </summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <typeparam name="TParameters">The parameters type.</typeparam>
    /// <typeparam name="TExitCode">The exit code enum type.</typeparam>
    /// <param name="parent">The parent command group.</param>
    /// <param name="name">The command name.</param>
    /// <param name="description">A short description shown in help output.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is <see langword="null"/>, empty, or whitespace.
    /// </exception>
    internal CommandNode AddExitCodeAsyncCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand,
        TParameters,
        TExitCode>(CommandNode parent, string name, HelpText description = default)
        where TCommand : class, IAsyncCommand<TParameters, TExitCode>
        where TParameters : class, ICommandParameters<TParameters>
        where TExitCode : struct, Enum
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var definitions = BuildParametersDefinitions<TParameters>();
        var registration = new CommandRegistration(
            (serviceProvider, commandArguments, globalOptionValues, cancellationToken) =>
                BindParametersAsync<TParameters>(
                    serviceProvider,
                    commandArguments,
                    globalOptionValues,
                    cancellationToken),
            (serviceProvider, context, parameters, cancellationToken) => new ValueTask<int>(
                ConvertExitCodeAsync(
                    ResolveCommand<TCommand>(serviceProvider)
                        .ExecuteAsync(context, (TParameters)parameters!, cancellationToken))),
            definitions.Arguments,
            definitions.Options)
        {
            ParametersType = typeof(TParameters),
        };
        var command = new CommandNode(name, description) { Command = registration };
        parent.AddChild(command);
        return command;
    }

    /// <summary>
    /// Configures commands that return standard integer exit codes.
    /// </summary>
    /// <param name="configure">The configuration callback.</param>
    /// <returns>A builder that can be used to finish configuring the application.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="configure"/> is <see langword="null"/>.
    /// </exception>
    public ConfiguredConsoleAppBuilder ConfigureCommands(Action<CommandRegistrar> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(new CommandRegistrar(this, Root));
        return new ConfiguredConsoleAppBuilder(this);
    }

    /// <summary>
    /// Configures commands that return a custom exit code enum.
    /// </summary>
    /// <typeparam name="TExitCode">The exit code enum type.</typeparam>
    /// <param name="configure">The configuration callback.</param>
    /// <returns>A builder that can be used to finish configuring the application.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="configure"/> is <see langword="null"/>.
    /// </exception>
    public ConfiguredConsoleAppBuilder<TExitCode> ConfigureCommands<TExitCode>(
        Action<CommandRegistrarWithExitCode<TExitCode>> configure)
        where TExitCode : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(new CommandRegistrarWithExitCode<TExitCode>(this, Root));
        return new ConfiguredConsoleAppBuilder<TExitCode>(this);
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
    public ConsoleAppBuilder AddInterceptor<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TInterceptor>()
        where TInterceptor : class, ICommandInterceptor
    {
        _interceptorFactories.Add(serviceProvider => ResolveInterceptor<TInterceptor>(serviceProvider));
        return this;
    }

    /// <summary>
    /// Configures localization for built-in command-line messages.
    /// </summary>
    /// <param name="localization">The localization options.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="localization"/> is <see langword="null"/>.
    /// </exception>
    public ConsoleAppBuilder ConfigureLocalization(LocalizationOptions localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _localization = localization;
        return this;
    }

    /// <summary>
    /// Configures command-line help output.
    /// </summary>
    /// <param name="configure">The configuration callback.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="configure"/> is <see langword="null"/>.
    /// </exception>
    public ConsoleAppBuilder ConfigureHelp(Action<HelpConfigurationBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(new HelpConfigurationBuilder(this));
        return this;
    }

    internal HelpFormattingOptions HelpFormatting => _helpFormatting;

    internal void UseHelpRendererCore<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] THelpRenderer>()
        where THelpRenderer : class, IHelpRenderer
    {
        _helpRendererFactory = (serviceProvider, _) =>
            ResolveHelpRenderer<THelpRenderer>(serviceProvider);
    }

    internal void UseHelpRendererCore(Func<HelpRendererContext, IHelpRenderer> factory)
    {
        _helpRendererFactory = (_, context) => factory(context);
    }

    internal void UseHelpRendererFactoryCore<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TFactory>()
        where TFactory : class, IHelpRendererFactory
    {
        _helpRendererFactory = (serviceProvider, context) =>
            ResolveHelpRendererFactory<TFactory>(serviceProvider).Create(context);
    }

    internal void UseHelpRendererFactoryCore(IHelpRendererFactory factory)
    {
        _helpRendererFactory = (_, context) => factory.Create(context);
    }

    /// <summary>
    /// Configures command-line error handling.
    /// </summary>
    /// <param name="configure">The configuration callback.</param>
    /// <returns>The current builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="configure"/> is <see langword="null"/>.
    /// </exception>
    public ConsoleAppBuilder ConfigureErrorHandling(
        Action<CommandErrorHandlingBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(new CommandErrorHandlingBuilder(this));
        return this;
    }

    internal void UseErrorHandlerCore<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] THandler>()
        where THandler : class, ICommandErrorHandler
    {
        _errorHandlerFactory = (serviceProvider, _) =>
            ResolveErrorHandler<THandler>(serviceProvider);
    }

    internal void UseErrorHandlerCore(Func<CommandErrorHandlerContext, ICommandErrorHandler> factory)
    {
        _errorHandlerFactory = (_, context) => factory(context);
    }

    internal void UseErrorHandlerFactoryCore<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TFactory>()
        where TFactory : class, ICommandErrorHandlerFactory
    {
        _errorHandlerFactory = (serviceProvider, context) =>
            ResolveErrorHandlerFactory<TFactory>(serviceProvider).Create(context);
    }

    internal void UseErrorHandlerFactoryCore(ICommandErrorHandlerFactory factory)
    {
        _errorHandlerFactory = (_, context) => factory.Create(context);
    }

    internal void UseErrorMessageProviderCore<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TProvider>()
        where TProvider : class, ICommandErrorMessageProvider
    {
        _errorMessageProviderFactory = ResolveErrorMessageProvider<TProvider>;
    }

    internal void UseErrorMessageProviderCore(ICommandErrorMessageProvider provider)
    {
        _errorMessageProviderFactory = _ => provider;
    }

    internal void UseLocalizedErrorMessageResourcesCore(
        IEnumerable<ResourceManager> messageResources)
    {
        _errorMessageProviderFactory = _ => new LocalizedCommandErrorMessageProvider(
            messageResources,
            _localization);
    }

    internal void ConfigureSuggestionsCore(SuggestionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _suggestionOptions = options;
    }

    internal void UseSuggestionMatcherCore<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TMatcher>()
        where TMatcher : class, ISuggestionMatcher
    {
        _suggestionMatcherFactory = serviceProvider =>
            ResolveSuggestionMatcher<TMatcher>(serviceProvider);
    }

    internal void UseSuggestionMatcherCore(ISuggestionMatcher matcher)
    {
        ArgumentNullException.ThrowIfNull(matcher);
        _suggestionMatcherFactory = _ => matcher;
    }

    private ISuggestionMatcher? CreateSuggestionMatcher(IServiceProvider? serviceProvider)
    {
        if (_suggestionOptions.MaxSuggestions <= 0) return null;

        return _suggestionMatcherFactory?.Invoke(serviceProvider)
            ?? new DefaultSuggestionMatcher();
    }

    internal void UseErrorWriterCore<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TWriter>()
        where TWriter : class, ICommandErrorWriter
    {
        _errorWriterFactory = ResolveErrorWriter<TWriter>;
    }

    internal void UseErrorWriterCore(ICommandErrorWriter writer)
    {
        _errorWriterFactory = _ => writer;
    }

    internal void SetErrorExitCodeProvider(Func<CommandError, int> exitCodeProvider)
    {
        _errorExitCodeProvider = exitCodeProvider;
    }

    internal void ValidateGlobalOptionsBase(Type globalOptionsType)
    {
        foreach (var (commandName, command) in EnumerateCommands(Root, string.Empty))
        {
            if (command.ParametersType is null)
            {
                throw new InvalidOperationException(
                    $"Command '{commandName}' must use typed parameters that derive from '{globalOptionsType.FullName}' when global options are configured.");
            }

            if (!globalOptionsType.IsAssignableFrom(command.ParametersType))
            {
                throw new InvalidOperationException(
                    $"Command '{commandName}' parameters type '{command.ParametersType.FullName}' must derive from '{globalOptionsType.FullName}'.");
            }
        }
    }

    /// <summary>
    /// Creates the configured application.
    /// </summary>
    /// <returns>A new <see cref="ConsoleApp"/> instance.</returns>
    public ConsoleApp Build()
    {
        ValidateCommandTree(Root);

        var globalOptions = _globalOptions.Build();
        ValidateGlobalOptions(globalOptions);
        ConfigureOptionLookups(globalOptions);

        return new ConsoleApp(
            _name,
            _version,
            Root,
            globalOptions,
            _globalOptionsDefinition,
            _serviceProvider,
            CreateHelpRendererFactory(),
            CreateErrorHandlerFactory(),
            _errorExitCodeProvider,
            [.. _interceptorFactories],
            _applicationFeatures.Count == 0
                ? ApplicationFeatures.Empty
                : new ApplicationFeatures(_applicationFeatures));
    }

    private void ConfigureOptionLookups(IReadOnlyList<OptionDefinition> globalOptions)
    {
        for (var index = 0; index < globalOptions.Count; index++)
        {
            globalOptions[index].Index = index;
        }

        var frameworkNames = OptionLookup.FrameworkSuggestionNames(_version is not null);
        ConfigureOptionLookups(Root, globalOptions, frameworkNames);
    }

    private static void ConfigureOptionLookups(
        CommandNode parent,
        IReadOnlyList<OptionDefinition> globalOptions,
        IReadOnlyList<string> frameworkNames)
    {
        var children = parent.Children;
        for (var childIndex = 0; childIndex < children.Count; childIndex++)
        {
            var child = children[childIndex];
            if (child.Command is { } command)
            {
                var options = command.Options;
                for (var index = 0; index < options.Count; index++)
                {
                    options[index].Index = index;
                }

                command.OptionLookup = OptionLookup.Create(
                    options,
                    globalOptions,
                    frameworkNames);
            }

            ConfigureOptionLookups(child, globalOptions, frameworkNames);
        }
    }

    private Func<IServiceProvider?, IHelpRenderer> CreateHelpRendererFactory() =>
        serviceProvider =>
        {
            var defaultContext = new HelpRendererContext(
                new LocalizedHelpTextProvider(
                    descriptionResources: null,
                    _localization),
                new DefaultHelpValueFormatter(),
                _localization);
            var formattingContext = new HelpFormattingContext(serviceProvider, defaultContext);
            var context = defaultContext with
            {
                TextProvider = _helpFormatting.CreateTextProvider(formattingContext),
                ValueFormatter = _helpFormatting.CreateValueFormatter(formattingContext),
            };

            return _helpRendererFactory is null
                ? new DefaultHelpRenderer(context.TextProvider, context.ValueFormatter)
                : _helpRendererFactory(serviceProvider, context);
        };

    private Func<IServiceProvider?, ICommandErrorHandler> CreateErrorHandlerFactory() =>
        serviceProvider =>
        {
            var context = new CommandErrorHandlerContext(
                _errorMessageProviderFactory?.Invoke(serviceProvider) ??
                new LocalizedCommandErrorMessageProvider(
                    messageResources: null,
                    _localization),
                _errorWriterFactory(serviceProvider),
                _localization);

            var handler = _errorHandlerFactory is null
                ? context.DefaultHandler
                : _errorHandlerFactory(serviceProvider, context);

            var matcher = CreateSuggestionMatcher(serviceProvider);

            return matcher is null
                ? handler
                : new SuggestingCommandErrorHandler(handler, matcher, _suggestionOptions);
        };

    private static void ValidateCommandTree(CommandNode parent)
    {
        foreach (var child in parent.Children)
        {
            if (child.Children.Count > 0) EnsureCanHaveSubcommands(child);

            ValidateCommandTree(child);
        }
    }

    private void ValidateGlobalOptions(IReadOnlyList<OptionDefinition> globalOptions)
    {
        if (globalOptions.Count == 0) return;

        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var option in globalOptions)
        {
            foreach (var name in option.Names)
            {
                names.Add(name);

                if (name is "-h" or "--help")
                {
                    throw new InvalidOperationException(
                        $"Global option '{name}' conflicts with a built-in help option.");
                }

                if (_version is not null && (name is "-v" or "--version"))
                {
                    throw new InvalidOperationException(
                        $"Global option '{name}' conflicts with a built-in version option.");
                }
            }
        }

        foreach (var (commandName, command) in EnumerateCommands(Root, string.Empty))
        {
            foreach (var option in command.Options)
            {
                foreach (var name in option.Names)
                {
                    if (names.Contains(name))
                    {
                        throw new InvalidOperationException(
                            $"Global option '{name}' conflicts with an option on command '{commandName}'.");
                    }
                }
            }
        }
    }

    private static ParametersDefinitions BuildParametersDefinitions<TParameters>()
        where TParameters : class, ICommandParameters<TParameters>
    {
        var builder = new CommandParameterDefinitionBuilder();
        TParameters.Configure(builder);
        return new ParametersDefinitions(builder.Arguments.Build(), builder.Options.Build());
    }

    private static async ValueTask<object?> BindParametersAsync<TParameters>(
        IServiceProvider? serviceProvider,
        ParsedCommandParameters parameters,
        CommandOptionValues globalOptionValues,
        CancellationToken cancellationToken)
        where TParameters : class, ICommandParameters<TParameters> =>
        await TParameters.BindAsync(
                parameters,
                globalOptionValues,
                cancellationToken,
                serviceProvider)
            .ConfigureAwait(false);

    internal CommandNode Root { get; } = new(string.Empty, string.Empty);

    internal static void EnsureCanHaveSubcommands(CommandNode command)
    {
        if (command.Command is { Arguments.Count: > 0 })
        {
            throw new InvalidOperationException(
                $"Command '{command.Name}' has subcommands and cannot define positional arguments.");
        }
    }

    internal CommandNode AddGroup(CommandNode parent, string name, HelpText description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var group = new CommandNode(name, description);
        parent.AddChild(group);
        return group;
    }

    private static IEnumerable<(string Name, CommandRegistration Command)> EnumerateCommands(
        CommandNode parent,
        string prefix)
    {
        foreach (var child in parent.Children)
        {
            var name = prefix.Length == 0 ? child.Name : prefix + " " + child.Name;
            if (child.Command is { } command)
            {
                yield return (name, command);
            }

            foreach (var nested in EnumerateCommands(child, name))
            {
                yield return nested;
            }
        }
    }

    private sealed record ParametersDefinitions(
        IReadOnlyList<ArgumentDefinition> Arguments,
        IReadOnlyList<OptionDefinition> Options);

    private static async Task<int> ConvertExitCodeAsync<TExitCode>(Task<TExitCode> exitCode)
        where TExitCode : struct, Enum =>
        Convert.ToInt32(await exitCode.ConfigureAwait(false), CultureInfo.InvariantCulture);

    private static THelpRenderer ResolveHelpRenderer<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] THelpRenderer>(
        IServiceProvider? serviceProvider)
        where THelpRenderer : class =>
        ServiceResolver.Resolve<THelpRenderer>(serviceProvider, "help renderer");

    private static TFactory ResolveHelpRendererFactory<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TFactory>(
        IServiceProvider? serviceProvider)
        where TFactory : class, IHelpRendererFactory =>
        ServiceResolver.Resolve<TFactory>(serviceProvider, "help renderer factory");

    private static THandler ResolveErrorHandler<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] THandler>(
        IServiceProvider? serviceProvider)
        where THandler : class, ICommandErrorHandler =>
        ResolveErrorService<THandler>(serviceProvider, "command error handler");

    private static TFactory ResolveErrorHandlerFactory<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TFactory>(
        IServiceProvider? serviceProvider)
        where TFactory : class, ICommandErrorHandlerFactory =>
        ResolveErrorService<TFactory>(serviceProvider, "command error handler factory");

    private static TProvider ResolveErrorMessageProvider<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TProvider>(
        IServiceProvider? serviceProvider)
        where TProvider : class, ICommandErrorMessageProvider =>
        ResolveErrorService<TProvider>(serviceProvider, "command error message provider");

    private static TWriter ResolveErrorWriter<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TWriter>(
        IServiceProvider? serviceProvider)
        where TWriter : class, ICommandErrorWriter =>
        ResolveErrorService<TWriter>(serviceProvider, "command error writer");

    private static TService ResolveErrorService<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TService>(
        IServiceProvider? serviceProvider,
        string serviceDescription)
        where TService : class =>
        ServiceResolver.Resolve<TService>(serviceProvider, serviceDescription);

    private static TInterceptor ResolveInterceptor<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TInterceptor>(
        IServiceProvider? serviceProvider)
        where TInterceptor : class =>
        ServiceResolver.Resolve<TInterceptor>(serviceProvider, "command interceptor");

    private static TMatcher ResolveSuggestionMatcher<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TMatcher>(
        IServiceProvider? serviceProvider)
        where TMatcher : class, ISuggestionMatcher =>
        ServiceResolver.Resolve<TMatcher>(serviceProvider, "suggestion matcher");

    private static TCommand ResolveCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand>(
        IServiceProvider? serviceProvider)
        where TCommand : class =>
        ServiceResolver.Resolve<TCommand>(serviceProvider, "command");
}
