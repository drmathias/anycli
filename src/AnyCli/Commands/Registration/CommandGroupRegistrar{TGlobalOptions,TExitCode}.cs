// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Diagnostics.CodeAnalysis;

namespace AnyCli.Commands.Registration;

/// <summary>
/// Registers commands inside a command group whose parameters derive from the configured global
/// options type and that return a custom exit code.
/// </summary>
/// <typeparam name="TGlobalOptions">The global options type.</typeparam>
/// <typeparam name="TExitCode">The exit code enum type.</typeparam>
public sealed class CommandGroupRegistrar<TGlobalOptions, TExitCode>
    where TGlobalOptions : class
    where TExitCode : struct, Enum
{
    private readonly CommandRegistrar<TGlobalOptions, TExitCode> _commands;

    internal CommandGroupRegistrar(CommandRegistrar<TGlobalOptions, TExitCode> commands)
    {
        _commands = commands;
    }

    /// <summary>
    /// Registers a synchronous command that does not use parameters.
    /// </summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <param name="name">The command name.</param>
    /// <param name="description">A short description shown in help output.</param>
    /// <returns>The current configurator.</returns>
    public CommandGroupRegistrar<TGlobalOptions, TExitCode> AddCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand>(
        string name,
        HelpText description = default)
        where TCommand : NoParametersCommand<TExitCode>
    {
        _commands.AddCommand<TCommand>(name, description);
        return this;
    }

    /// <summary>
    /// Registers an asynchronous command that does not use parameters.
    /// </summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <param name="name">The command name.</param>
    /// <param name="description">A short description shown in help output.</param>
    /// <returns>The current configurator.</returns>
    public CommandGroupRegistrar<TGlobalOptions, TExitCode> AddAsyncCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand>(
        string name,
        HelpText description = default)
        where TCommand : NoParametersAsyncCommand<TExitCode>
    {
        _commands.AddAsyncCommand<TCommand>(name, description);
        return this;
    }

    /// <summary>
    /// Registers a synchronous command without parameters that also has subcommands.
    /// </summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <param name="name">The command name.</param>
    /// <param name="description">A short description shown in help output.</param>
    /// <param name="configureChildren">The subcommand configuration callback.</param>
    /// <returns>The current configurator.</returns>
    public CommandGroupRegistrar<TGlobalOptions, TExitCode> AddCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand>(
        string name,
        HelpText description,
        Action<CommandGroupRegistrar<TGlobalOptions, TExitCode>> configureChildren)
        where TCommand : NoParametersCommand<TExitCode>
    {
        _commands.AddCommand<TCommand>(name, description, configureChildren);
        return this;
    }

    /// <summary>
    /// Registers an asynchronous command without parameters that also has subcommands.
    /// </summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <param name="name">The command name.</param>
    /// <param name="description">A short description shown in help output.</param>
    /// <param name="configureChildren">The subcommand configuration callback.</param>
    /// <returns>The current configurator.</returns>
    public CommandGroupRegistrar<TGlobalOptions, TExitCode> AddAsyncCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand>(
        string name,
        HelpText description,
        Action<CommandGroupRegistrar<TGlobalOptions, TExitCode>> configureChildren)
        where TCommand : NoParametersAsyncCommand<TExitCode>
    {
        _commands.AddAsyncCommand<TCommand>(name, description, configureChildren);
        return this;
    }

    /// <summary>
    /// Registers a synchronous command that uses typed parameters.
    /// </summary>
    public CommandGroupRegistrar<TGlobalOptions, TExitCode> AddCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand,
        TParameters>(string name, HelpText description = default)
        where TCommand : class, ICommand<TParameters, TExitCode>
        where TParameters : class, TGlobalOptions, ICommandParameters<TParameters>
    {
        _commands.AddCommand<TCommand, TParameters>(name, description);
        return this;
    }

    /// <summary>
    /// Registers an asynchronous command that uses typed parameters.
    /// </summary>
    public CommandGroupRegistrar<TGlobalOptions, TExitCode> AddAsyncCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand,
        TParameters>(string name, HelpText description = default)
        where TCommand : class, IAsyncCommand<TParameters, TExitCode>
        where TParameters : class, TGlobalOptions, ICommandParameters<TParameters>
    {
        _commands.AddAsyncCommand<TCommand, TParameters>(name, description);
        return this;
    }

    /// <summary>
    /// Registers a synchronous command with typed parameters that also has subcommands.
    /// </summary>
    public CommandGroupRegistrar<TGlobalOptions, TExitCode> AddCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand,
        TParameters>(
        string name,
        HelpText description,
        Action<CommandGroupRegistrar<TGlobalOptions, TExitCode>> configureChildren)
        where TCommand : class, ICommand<TParameters, TExitCode>
        where TParameters : class, TGlobalOptions, ICommandParameters<TParameters>
    {
        _commands.AddCommand<TCommand, TParameters>(name, description, configureChildren);
        return this;
    }

    /// <summary>
    /// Registers an asynchronous command with typed parameters that also has subcommands.
    /// </summary>
    public CommandGroupRegistrar<TGlobalOptions, TExitCode> AddAsyncCommand<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TCommand,
        TParameters>(
        string name,
        HelpText description,
        Action<CommandGroupRegistrar<TGlobalOptions, TExitCode>> configureChildren)
        where TCommand : class, IAsyncCommand<TParameters, TExitCode>
        where TParameters : class, TGlobalOptions, ICommandParameters<TParameters>
    {
        _commands.AddAsyncCommand<TCommand, TParameters>(name, description, configureChildren);
        return this;
    }

    /// <summary>
    /// Registers a nested command group.
    /// </summary>
    public CommandGroupRegistrar<TGlobalOptions, TExitCode> AddGroup(
        string name,
        HelpText description,
        Action<CommandGroupRegistrar<TGlobalOptions, TExitCode>> configure)
    {
        _commands.AddGroup(name, description, configure);
        return this;
    }
}
