// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Commands.Execution;

internal enum CommandResolutionKind
{
    ExecuteCommand,
    RootHelp,
    CommandHelp,
    Version,
    NoCommandSpecified,
    UnknownCommand,
    MissingSubcommand,
}

internal readonly record struct CommandResolution(
    CommandResolutionKind Kind,
    CommandNode? Node,
    IReadOnlyList<string> Path,
    int ArgumentStartIndex,
    IReadOnlyList<string>? AttemptedPath,
    IReadOnlyList<string>? ChildPaths)
{
    public static CommandResolution Execute(
        CommandNode node,
        IReadOnlyList<string> path,
        int argumentStartIndex) =>
        new(CommandResolutionKind.ExecuteCommand, node, path, argumentStartIndex, null, null);

    public static CommandResolution RootHelp(CommandNode root) =>
        new(CommandResolutionKind.RootHelp, root, [], 0, null, null);

    public static CommandResolution CommandHelp(
        CommandNode node,
        IReadOnlyList<string> path) =>
        new(CommandResolutionKind.CommandHelp, node, path, 0, null, null);

    public static CommandResolution Version() =>
        new(CommandResolutionKind.Version, null, [], 0, null, null);

    public static CommandResolution NoCommandSpecified() =>
        new(CommandResolutionKind.NoCommandSpecified, null, [], 0, null, null);

    public static CommandResolution UnknownCommand(
        IReadOnlyList<string> attemptedPath,
        IReadOnlyList<string> childPaths) =>
        new(
            CommandResolutionKind.UnknownCommand,
            null,
            [],
            0,
            attemptedPath,
            childPaths);

    public static CommandResolution MissingSubcommand(
        IReadOnlyList<string> path,
        IReadOnlyList<string> childPaths) =>
        new(CommandResolutionKind.MissingSubcommand, null, path, 0, null, childPaths);
}

internal static class CommandResolver
{
    public static CommandResolution Resolve(
        CommandNode root,
        string[] args,
        OptionLookup globalOptionLookup,
        bool hasVersion,
        OptionValue[]? globalOptionValues,
        CancellationToken cancellationToken)
    {
        var current = root;
        List<string>? path = null;
        var index = 0;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (current.Command is not null && current.Children.Count == 0)
            {
                return CommandResolution.Execute(current, path ?? [], index);
            }

            var nextIndex = CommandParameterParser.ParseGlobalOptions(
                globalOptionLookup,
                args.AsSpan(index),
                globalOptionValues,
                true,
                hasVersion,
                stopAtCommandOption: current.Command is not null,
                out var helpRequested,
                out var versionRequested);
            if (nextIndex >= 0) nextIndex += index;

            if (versionRequested) return CommandResolution.Version();
            if (helpRequested)
            {
                return path is null || path.Count == 0
                    ? CommandResolution.RootHelp(root)
                    : CommandResolution.CommandHelp(current, path);
            }

            if (nextIndex < 0)
            {
                return current.Command is not null
                    ? CommandResolution.Execute(current, path ?? [], args.Length)
                    : path is null || path.Count == 0
                        ? CommandResolution.NoCommandSpecified()
                        : CommandResolution.MissingSubcommand(
                            path,
                            GetChildPaths(current, path));
            }

            var token = args[nextIndex];
            if (current.TryGetChild(token, out var child))
            {
                path ??= new List<string>(1);
                path.Add(token);
                index = nextIndex + 1;
                current = child;
                continue;
            }

            if (current.Command is not null &&
                (token.Length == 0 || token[0] == '-'))
            {
                return CommandResolution.Execute(current, path ?? [], nextIndex);
            }

            var attemptedPath = path is null
                ? new List<string>(1) { token }
                : new List<string>(path) { token };
            return CommandResolution.UnknownCommand(
                attemptedPath,
                GetChildPaths(current, path ?? []));
        }
    }

    private static IReadOnlyList<string> GetChildPaths(
        CommandNode node,
        IReadOnlyList<string> parentPath) =>
        [.. node.Children.Select(child => string.Join(' ', parentPath.Append(child.Name)))];
}
