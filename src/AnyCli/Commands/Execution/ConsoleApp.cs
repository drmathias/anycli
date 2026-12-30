// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.DependencyInjection;

namespace AnyCli.Commands.Execution;

/// <summary>
/// A configured command-line application.
/// </summary>
/// <remarks>
/// Instances are created with <see cref="ConsoleAppBuilder.Build"/>.
/// </remarks>
public sealed class ConsoleApp
{
    private static readonly Task<int> ZeroTask = Task.FromResult(0);

    private ApplicationInfo? _application;
    private object? _applicationLock;
    private bool _applicationInitialized;
    private readonly ApplicationFeatures _applicationFeatures;
    private readonly IGlobalOptionsDefinition? _globalOptionsDefinition;
    private readonly IReadOnlyList<OptionDefinition> _globalOptions;
    private readonly OptionLookup _globalOptionLookup;
    private readonly Func<IServiceProvider?, IHelpRenderer> _helpRendererFactory;
    private readonly Func<CommandError, int> _errorExitCodeProvider;
    private readonly Func<IServiceProvider?, ICommandErrorHandler> _errorHandlerFactory;
    private readonly IReadOnlyList<Func<IServiceProvider?, ICommandInterceptor>> _interceptorFactories;
    private readonly string? _name;
    private readonly CommandNode _root;
    private readonly IServiceProvider? _serviceProvider;
    private readonly IServiceScopeFactory? _serviceScopeFactory;
    private readonly string? _version;

    internal ConsoleApp(
        string? name,
        string? version,
        CommandNode root,
        IReadOnlyList<OptionDefinition> globalOptions,
        IGlobalOptionsDefinition? globalOptionsDefinition,
        IServiceProvider? serviceProvider,
        Func<IServiceProvider?, IHelpRenderer> helpRendererFactory,
        Func<IServiceProvider?, ICommandErrorHandler> errorHandlerFactory,
        Func<CommandError, int> errorExitCodeProvider,
        IReadOnlyList<Func<IServiceProvider?, ICommandInterceptor>> interceptorFactories,
        ApplicationFeatures applicationFeatures)
    {
        _name = name;
        _version = version;
        _root = root;
        _globalOptions = globalOptions;
        _globalOptionLookup = OptionLookup.Create(
            [],
            globalOptions,
            OptionLookup.FrameworkSuggestionNames(version is not null));
        _globalOptionsDefinition = globalOptionsDefinition;
        _serviceProvider = serviceProvider;
        _serviceScopeFactory = serviceProvider as IServiceScopeFactory
            ?? serviceProvider?.GetService(typeof(IServiceScopeFactory)) as IServiceScopeFactory;
        _helpRendererFactory = helpRendererFactory;
        _errorHandlerFactory = errorHandlerFactory;
        _errorExitCodeProvider = errorExitCodeProvider;
        _interceptorFactories = interceptorFactories;
        _applicationFeatures = applicationFeatures;
    }

    internal ApplicationInfo Application => LazyInitializer.EnsureInitialized(
        ref _application,
        ref _applicationInitialized,
        ref _applicationLock,
        CreateApplicationInfo)!;

    private ApplicationInfo CreateApplicationInfo() =>
        new(_name ?? string.Empty,
            GetGlobalOptions(),
            GetFrameworkOptions(),
            [.. _root.Children.Select(child => CreateCommandInfo(child, []))])
        {
            Features = _applicationFeatures,
        };

    /// <summary>
    /// Runs the application using the system console.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="cancellationToken">The cancellation token for the command.</param>
    /// <returns>The process exit code.</returns>
    public Task<int> RunAsync(
        string[] args,
        CancellationToken cancellationToken = default) =>
        RunAsync(
            args,
            new TextConsole(System.Console.In, System.Console.Out, System.Console.Error),
            cancellationToken);

    /// <summary>
    /// Runs the application using the specified writers and the system input.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="output">The writer for standard output.</param>
    /// <param name="error">The writer for error output.</param>
    /// <param name="cancellationToken">The cancellation token for the command.</param>
    /// <returns>The process exit code.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="output"/> or <paramref name="error"/> is <see langword="null"/>.
    /// </exception>
    public Task<int> RunAsync(
        string[] args,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        return RunAsync(
            args,
            new TextConsole(System.Console.In, output, error),
            cancellationToken);
    }

    /// <summary>
    /// Runs the application using the specified console.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="console">The console used for input, output, and errors.</param>
    /// <param name="cancellationToken">The cancellation token for the command.</param>
    /// <returns>The process exit code.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="args"/> or <paramref name="console"/> are <see langword="null"/>.
    /// </exception>
    public Task<int> RunAsync(
        string[] args,
        IConsole console,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(console);
        cancellationToken.ThrowIfCancellationRequested();

        return _serviceScopeFactory is null
            ? RunWithProviderAsync(args, console, _serviceProvider, cancellationToken)
            : RunWithScopeAsync(args, console, cancellationToken);
    }

    private async Task<int> RunWithScopeAsync(
        string[] args,
        IConsole console,
        CancellationToken cancellationToken)
    {
        var scope = _serviceScopeFactory!.CreateAsyncScope();
        try
        {
            return await RunWithProviderAsync(
                args,
                console,
                scope.ServiceProvider,
                cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            await scope.DisposeAsync().ConfigureAwait(false);
        }
    }

    private async Task<int> RunWithProviderAsync(
        string[] args,
        IConsole console,
        IServiceProvider? serviceProvider,
        CancellationToken cancellationToken)
    {
        try
        {
            return await RunCoreAsync(args, console, serviceProvider, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (CommandErrorException exception)
        {
            return await HandleErrorAsync(
                console,
                exception.CommandPath,
                exception.Error,
                serviceProvider,
                cancellationToken).ConfigureAwait(false);
        }
    }

    private Task<int> RunCoreAsync(
        string[] args,
        IConsole console,
        IServiceProvider? serviceProvider,
        CancellationToken cancellationToken)
    {
        var globalOptionValues = _globalOptions.Count == 0
            ? null
            : new OptionValue[_globalOptions.Count];
        var resolution = CommandResolver.Resolve(
            _root,
            args,
            _globalOptionLookup,
            _version is not null,
            globalOptionValues,
            cancellationToken);

        switch (resolution.Kind)
        {
            case CommandResolutionKind.Version:
                console.Output.WriteLine(_version);
                return ZeroTask;

            case CommandResolutionKind.RootHelp:
                return WriteRootHelpAndReturnZeroAsync(console, serviceProvider, cancellationToken);

            case CommandResolutionKind.CommandHelp:
                return WriteCommandHelpAndReturnZeroAsync(
                    console,
                    resolution.Node!,
                    resolution.Path,
                    serviceProvider,
                    cancellationToken);

            case CommandResolutionKind.NoCommandSpecified:
                return HandleNoCommandSpecifiedAsync(console, serviceProvider, cancellationToken);

            case CommandResolutionKind.UnknownCommand:
                return HandleUnknownCommandAsync(
                    console,
                    resolution.AttemptedPath!,
                    resolution.ChildPaths!,
                    serviceProvider,
                    cancellationToken);

            case CommandResolutionKind.MissingSubcommand:
                return HandleMissingSubcommandAsync(
                    console,
                    resolution.Path,
                    resolution.ChildPaths!,
                    serviceProvider,
                    cancellationToken);

            case CommandResolutionKind.ExecuteCommand:
                return ExecuteCommandAsync(
                    resolution.Node!,
                    resolution.Path,
                    args,
                    resolution.ArgumentStartIndex,
                    console,
                    globalOptionValues,
                    serviceProvider,
                    cancellationToken);

            default:
                throw new InvalidOperationException("Unknown command resolution.");
        }
    }

    private Task<int> HandleNoCommandSpecifiedAsync(
        IConsole console,
        IServiceProvider? serviceProvider,
        CancellationToken cancellationToken) =>
        HandleErrorAsync(
            console,
            [],
            new CommandError.NoCommandSpecified(),
            serviceProvider,
            cancellationToken);

    private Task<int> HandleUnknownCommandAsync(
        IConsole console,
        IReadOnlyList<string> attemptedPath,
        IReadOnlyList<string> childPaths,
        IServiceProvider? serviceProvider,
        CancellationToken cancellationToken) =>
        HandleErrorAsync(
            console,
            attemptedPath,
            new CommandError.UnknownCommand(string.Join(' ', attemptedPath), childPaths),
            serviceProvider,
            cancellationToken);

    private Task<int> HandleMissingSubcommandAsync(
        IConsole console,
        IReadOnlyList<string> path,
        IReadOnlyList<string> childPaths,
        IServiceProvider? serviceProvider,
        CancellationToken cancellationToken) =>
        HandleErrorAsync(
            console,
            path,
            new CommandError.MissingSubcommand(string.Join(' ', path), childPaths),
            serviceProvider,
            cancellationToken);

    private async Task<int> ExecuteCommandAsync(
        CommandNode node,
        IReadOnlyList<string> path,
        string[] args,
        int startIndex,
        IConsole console,
        OptionValue[]? globalOptionValues,
        IServiceProvider? serviceProvider,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = node.Command!;
            var arguments = CommandParameterParser.Parse(
                command.Arguments,
                command.Options,
                command.OptionLookup,
                args.AsSpan(startIndex),
                globalOptionValues,
                true,
                _version is not null,
                out var helpRequested,
                out var versionRequested);

            if (versionRequested)
            {
                console.Output.WriteLine(_version);
                return 0;
            }

            if (helpRequested)
            {
                return await WriteCommandHelpAndReturnZeroAsync(
                        console,
                        node,
                        path,
                        serviceProvider,
                        cancellationToken)
                    .ConfigureAwait(false);
            }

            ValidateRequiredGlobalOptions(globalOptionValues);

            var suppliedGlobalOptionValues = _globalOptions.Count == 0
                ? CommandOptionValues.Empty
                : new CommandOptionValues(_globalOptions, globalOptionValues!);
            var boundParameters = command.BindParameters is null
                ? null
                : await command.BindParameters(
                        serviceProvider,
                        arguments!,
                        suppliedGlobalOptionValues,
                        cancellationToken)
                    .ConfigureAwait(false);

            var context = _globalOptionsDefinition is null
                ? new CommandContext(path, console, this)
                : _globalOptionsDefinition.CreateContext(
                    path,
                    console,
                    boundParameters!,
                    this);

            cancellationToken.ThrowIfCancellationRequested();

            if (_interceptorFactories.Count != 0)
            {
                return await ExecuteWithInterceptorsPreparedAsync(
                        command,
                        args,
                        context,
                        boundParameters,
                        arguments!,
                        serviceProvider,
                        cancellationToken)
                    .ConfigureAwait(false);
            }

            return await command.Execute.Invoke(
                serviceProvider,
                context,
                boundParameters,
                cancellationToken).ConfigureAwait(false);
        }
        catch (CommandErrorException exception)
        {
            throw new CommandErrorException(exception.Error, path);
        }
    }

    private async Task<int> ExecuteWithInterceptorsPreparedAsync(
        CommandRegistration command,
        string[] args,
        CommandContext context,
        object? boundParameters,
        ParsedCommandParameters arguments,
        IServiceProvider? serviceProvider,
        CancellationToken cancellationToken)
    {
        var interceptorContext = CreateInterceptorContext(
            context,
            arguments,
            CreateRawCommand(args));

        return await ExecuteWithInterceptorsAsync(
                interceptorContext,
                token => command.Execute.Invoke(
                    serviceProvider,
                    context,
                    boundParameters,
                    token),
                serviceProvider,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private CommandInterceptorContext CreateInterceptorContext(
        CommandContext context,
        ParsedCommandParameters parameters,
        string rawCommand)
    {
        var parsedArguments = ToParsedValues(parameters.Arguments.ToDictionary());
        var parsedOptions = ToParsedValues(parameters.Options.ToDictionary());

        return _globalOptionsDefinition is null
            ? new CommandInterceptorContext(
                context,
                rawCommand,
                parsedArguments,
                parsedOptions)
            : _globalOptionsDefinition.CreateInterceptorContext(
                context,
                rawCommand,
                parsedArguments,
                parsedOptions);
    }

    private static Dictionary<string, ParsedValue> ToParsedValues(IReadOnlyDictionary<string, object?> values)
    {
        var parsedValues = new Dictionary<string, ParsedValue>(values.Count, StringComparer.Ordinal);
        foreach (var (name, value) in values) parsedValues[name] = ParsedValue.From(value);
        return parsedValues;
    }

    private string CreateRawCommand(string[] args)
    {
        var parts = new List<string>(args.Length + 1);

        if (!string.IsNullOrEmpty(_name)) parts.Add(_name);

        foreach (var arg in args) parts.Add(QuoteRawCommandArgument(arg));

        return string.Join(' ', parts);
    }

    private static string QuoteRawCommandArgument(string value)
    {
        return value.Length > 0 &&
            !value.Any(char.IsWhiteSpace) &&
            !value.Contains('"') &&
            !value.Contains('\\')
            ? value
            : $"\"{value.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";
    }

    private ValueTask<int> ExecuteWithInterceptorsAsync(
        CommandInterceptorContext context,
        Func<CancellationToken, ValueTask<int>> next,
        IServiceProvider? serviceProvider,
        CancellationToken cancellationToken)
    {
        if (_interceptorFactories.Count == 0) return next.Invoke(cancellationToken);

        var interceptors = new ICommandInterceptor[_interceptorFactories.Count];
        for (var index = 0; index < interceptors.Length; index++)
        {
            interceptors[index] = _interceptorFactories[index](serviceProvider);
        }

        Func<CancellationToken, Task<int>> pipeline = async token =>
            await next(token).ConfigureAwait(false);
        for (var index = interceptors.Length - 1; index >= 0; index--)
        {
            var interceptor = interceptors[index];
            var inner = pipeline;
            pipeline = token => interceptor.InterceptAsync(context, inner, token);
        }

        return new ValueTask<int>(pipeline(cancellationToken));
    }

    private static CommandInfo CreateCommandInfo(
        CommandNode node,
        List<string> parentPath)
    {
        var path = new List<string>(parentPath.Count + 1);
        path.AddRange(parentPath);
        path.Add(node.Name);

        var command = node.Command;
        return new CommandInfo(node.Name, node.Description)
        {
            Path = path,
            IsExecutable = command is not null,
            Arguments = command is null
                ? []
                : [.. command.Arguments
                    .Select(argument => new ArgumentInfo(
                        argument.Name,
                        argument.Description,
                        argument.DeclaredType,
                        argument.Arity)
                    {
                        DefaultValue = argument.GetDefaultValueInfo(),
                        HintValues = argument.HintValues,
                    })],
            Options = command is null
                ? []
                : [.. command.Options
                    .Select(option => new OptionInfo(
                        option.Names,
                        option.Description,
                        option.Required,
                        option.ValueKind,
                        option.DeclaredType)
                    {
                        DefaultValue = option.GetDefaultValueInfo(),
                        HintValues = option.HintValues,
                    })],
            Children = [.. node.Children.Select(child => CreateCommandInfo(child, path))],
        };
    }

    private async Task<int> HandleErrorAsync(
        IConsole console,
        IReadOnlyList<string> commandPath,
        CommandError error,
        IServiceProvider? serviceProvider,
        CancellationToken cancellationToken)
    {
        var context = new CommandErrorContext(
            Application,
            commandPath,
            error,
            console);

        await _errorHandlerFactory(serviceProvider)
            .HandleAsync(context, cancellationToken)
            .ConfigureAwait(false);

        return _errorExitCodeProvider(error);
    }

    private async Task<int> WriteRootHelpAndReturnZeroAsync(
        IConsole console,
        IServiceProvider? serviceProvider,
        CancellationToken cancellationToken)
    {
        await WriteRootHelpAsync(console, serviceProvider, cancellationToken).ConfigureAwait(false);
        return 0;
    }

    private async Task<int> WriteCommandHelpAndReturnZeroAsync(
        IConsole console,
        CommandNode command,
        IReadOnlyList<string> commandPath,
        IServiceProvider? serviceProvider,
        CancellationToken cancellationToken)
    {
        await WriteCommandHelpAsync(
                console,
                command,
                commandPath,
                serviceProvider,
                cancellationToken)
            .ConfigureAwait(false);
        return 0;
    }

    private Task WriteRootHelpAsync(
        IConsole console,
        IServiceProvider? serviceProvider,
        CancellationToken cancellationToken)
    {
        return _helpRendererFactory(serviceProvider).WriteRootHelpAsync(
            new RootHelpContext(console, Application),
            cancellationToken).AsTask();
    }

    private Task WriteCommandHelpAsync(
        IConsole console,
        CommandNode command,
        IReadOnlyList<string> commandPath,
        IServiceProvider? serviceProvider,
        CancellationToken cancellationToken)
    {
        return _helpRendererFactory(serviceProvider).WriteCommandHelpAsync(
            new CommandHelpContext(
                console,
                Application,
                FindCommandInfo(commandPath, command)),
            cancellationToken).AsTask();
    }

    private CommandInfo FindCommandInfo(
        IReadOnlyList<string> commandPath,
        CommandNode command)
    {
        var current = Application.Commands;
        CommandInfo? currentInfo = null;

        foreach (var segment in commandPath)
        {
            currentInfo = null;
            foreach (var child in current)
            {
                if (child.Name != segment) continue;

                currentInfo = child;
                break;
            }

            if (currentInfo is null) break;
            current = currentInfo.Children;
        }

        return currentInfo is not null
            ? currentInfo
            : CreateCommandInfo(command, [.. commandPath.Take(commandPath.Count - 1)]);
    }

    private void ValidateRequiredGlobalOptions(OptionValue[]? globalOptionValues)
    {
        if (_globalOptions.Count == 0) return;

        for (var index = 0; index < _globalOptions.Count; index++)
        {
            var option = _globalOptions[index];
            if (option.Required &&
                (globalOptionValues is null || !globalOptionValues[index].IsSupplied))
            {
                throw new CommandErrorException(
                    new CommandError.MissingRequiredOption(option.Name, isGlobal: true));
            }
        }
    }

    private List<OptionInfo> GetGlobalOptions()
    {
        var options = new List<OptionInfo>(_globalOptions.Count);

        foreach (var option in _globalOptions)
        {
            options.Add(new OptionInfo(
                option.Names,
                option.Description,
                option.Required,
                option.ValueKind,
                option.DeclaredType)
            {
                DefaultValue = option.GetDefaultValueInfo(),
                HintValues = option.HintValues,
            });
        }

        return options;
    }

    private List<FrameworkOptionInfo> GetFrameworkOptions()
    {
        var options = new List<FrameworkOptionInfo>(2)
        {
            new(
                FrameworkOptionKind.Help,
                ["-h", "--help"],
                new HelpText(
                    "Prints help information",
                    HelpTextResourceKeys.HelpOptionDescription)),
        };

        if (_version is not null)
        {
            options.Add(new FrameworkOptionInfo(
                FrameworkOptionKind.Version,
                ["-v", "--version"],
                new HelpText(
                    "Prints version information",
                    HelpTextResourceKeys.VersionOptionDescription)));
        }

        return options;
    }
}
