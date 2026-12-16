// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Buffers;

namespace AnyCli.Parameters.Parsing;

internal static class CommandParameterParser
{
    public static int ParseGlobalOptions(
        OptionLookup optionLookup,
        ReadOnlySpan<string> tokens,
        OptionValue[]? globalValues,
        bool hasHelp,
        bool hasVersion,
        bool stopAtCommandOption,
        out bool helpRequested,
        out bool versionRequested)
    {
        helpRequested = false;
        versionRequested = false;

        for (var index = 0; index < tokens.Length; index++)
        {
            var token = tokens[index];

            if (token == "--")
            {
                return stopAtCommandOption
                    ? index
                    : index + 1 < tokens.Length ? index + 1 : -1;
            }

            if (hasHelp && IsHelpFlag(token))
            {
                helpRequested = true;
                continue;
            }

            if (hasVersion && IsVersionFlag(token))
            {
                versionRequested = true;
                continue;
            }

            if (token.Length > 1 && token[0] == '-' && token[1] != '-')
            {
                if (stopAtCommandOption && !IsShortGlobalOption(token, optionLookup))
                {
                    return index;
                }

                index = ParseShortOption(
                    token,
                    tokens,
                    index,
                    optionLookup,
                    commandValues: null,
                    globalValues);
                continue;
            }

            if (token.Length > 2 && token[0] == '-' && token[1] == '-')
            {
                if (stopAtCommandOption && !IsLongGlobalOption(token, optionLookup))
                {
                    return index;
                }

                ParseLongOption(
                    token,
                    tokens,
                    ref index,
                    optionLookup,
                    commandValues: null,
                    globalValues);
                continue;
            }

            return index;
        }

        return -1;
    }

    public static ParsedCommandParameters? Parse(
        IReadOnlyList<ArgumentDefinition> definitions,
        IReadOnlyList<OptionDefinition> optionDefinitions,
        OptionLookup optionLookup,
        ReadOnlySpan<string> tokens,
        OptionValue[]? globalValues,
        bool hasHelp,
        bool hasVersion,
        out bool helpRequested,
        out bool versionRequested)
    {
        var commandOptionValues = optionDefinitions.Count == 0
            ? []
            : new OptionValue[optionDefinitions.Count];
        var positionalValues = tokens.Length == 0
            ? null
            : ArrayPool<string>.Shared.Rent(tokens.Length);
        var positionalCount = 0;
        var endOfOptions = false;

        helpRequested = false;
        versionRequested = false;

        try
        {
            for (var index = 0; index < tokens.Length; index++)
            {
                var token = tokens[index];

                if (endOfOptions)
                {
                    positionalValues![positionalCount++] = token;
                    continue;
                }

                if (token == "--")
                {
                    endOfOptions = true;
                    continue;
                }

                if (hasHelp && IsHelpFlag(token))
                {
                    helpRequested = true;
                    return null;
                }

                if (hasVersion && IsVersionFlag(token))
                {
                    versionRequested = true;
                    return null;
                }

                if (token.Length > 1 && token[0] == '-' && token[1] != '-')
                {
                    index = ParseShortOption(
                        token,
                        tokens,
                        index,
                        optionLookup,
                        commandOptionValues,
                        globalValues);
                    continue;
                }

                if (token.Length > 2 && token[0] == '-' && token[1] == '-')
                {
                    ParseLongOption(
                        token,
                        tokens,
                        ref index,
                        optionLookup,
                        commandOptionValues,
                        globalValues);
                    continue;
                }

                positionalValues![positionalCount++] = token;
            }

            foreach (var option in optionDefinitions)
            {
                if (option.Required && !commandOptionValues[option.Index].IsSupplied)
                {
                    throw new CommandErrorException(
                        new CommandError.MissingRequiredOption(option.Name, isGlobal: false));
                }
            }

            var values = definitions.Count == 0
                ? []
                : new object?[definitions.Count];
            bool[]? supplied = null;
            var position = 0;

            for (var definitionIndex = 0; definitionIndex < definitions.Count; definitionIndex++)
            {
                var definition = definitions[definitionIndex];
                var available = positionalCount - position;

                var usesDefault = available == 0 && definition.HasDefaultValueSource;
                if (definition.Arity.IsVariadic)
                {
                    if (available < definition.Arity.Minimum && !usesDefault)
                    {
                        throw new CommandErrorException(
                            new CommandError.TooFewVariadicValues(
                                definition.Name,
                                definition.Arity.Minimum,
                                available));
                    }

                    if (definition.Arity.Maximum != int.MaxValue &&
                        available > definition.Arity.Maximum)
                    {
                        throw new CommandErrorException(
                            new CommandError.TooManyVariadicValues(
                                definition.Name,
                                definition.Arity.Maximum,
                                available));
                    }
                }

                var count = definition.Arity.Maximum == int.MaxValue
                    ? available
                    : Math.Min(definition.Arity.Maximum, available);

                if (count < definition.Arity.Minimum && !usesDefault)
                {
                    throw new CommandErrorException(
                        new CommandError.MissingRequiredArgument(definition.Name));
                }

                if (definition.Arity.IsVariadic)
                {
                    var items = new List<string>(count);
                    for (var itemIndex = 0; itemIndex < count; itemIndex++)
                    {
                        items.Add(positionalValues![position++]);
                    }

                    values[definitionIndex] = items;
                }
                else if (count > 0)
                {
                    values[definitionIndex] = positionalValues![position++];
                    if (definition.Arity.Minimum == 0)
                    {
                        supplied ??= new bool[definitions.Count];
                        supplied[definitionIndex] = true;
                    }
                }
                else
                {
                    values[definitionIndex] = definition.DefaultFactory();
                }
            }

            if (position < positionalCount)
            {
                throw new CommandErrorException(
                    new CommandError.UnexpectedArgument(positionalValues![position]));
            }

            return new ParsedCommandParameters(
                new CommandArgumentValues(definitions, values, supplied),
                new CommandOptionValues(optionDefinitions, commandOptionValues));
        }
        finally
        {
            if (positionalValues is not null)
            {
                ArrayPool<string>.Shared.Return(positionalValues, clearArray: true);
            }
        }
    }

    private static bool IsShortGlobalOption(
        string token,
        OptionLookup optionLookup)
    {
        var equalsIndex = token.IndexOf('=');
        if (equalsIndex >= 0)
        {
            var name = token[..equalsIndex];
            return name.Length == 2 && optionLookup.ContainsKey(name);
        }

        if (token.Length == 2) return optionLookup.ContainsKey(token);

        for (var index = 1; index < token.Length; index++)
        {
            if (!optionLookup.TryGetValue("-" + token[index], out var option) ||
                option.Definition.ValueKind is not OptionValueKind.Flag) return false;
        }

        return true;
    }

    private static bool IsLongGlobalOption(
        string token,
        OptionLookup optionLookup)
    {
        var equalsIndex = token.IndexOf('=');
        var name = equalsIndex >= 0 ? token[..equalsIndex] : token;
        return optionLookup.ContainsKey(name);
    }

    private static bool IsHelpFlag(string token) => token is "-h" or "--help";

    private static bool IsVersionFlag(string token) => token is "-v" or "--version";

    private static int ParseShortOption(
        string token,
        ReadOnlySpan<string> tokens,
        int index,
        OptionLookup optionLookup,
        OptionValue[]? commandValues,
        OptionValue[]? globalValues)
    {
        var equalsIndex = token.IndexOf('=');
        if (equalsIndex >= 0)
        {
            var name = token[..equalsIndex];
            if (name.Length != 2)
            {
                throw new CommandErrorException(
                    new CommandError.MalformedOption(name) { ValidCandidates = optionLookup.Names });
            }

            if (!optionLookup.TryGetValue(name, out var binding))
            {
                throw new CommandErrorException(
                    new CommandError.UnknownOption(name) { ValidCandidates = optionLookup.Names });
            }

            AddOptionValue(
                commandValues,
                globalValues,
                binding,
                token[(equalsIndex + 1)..]);
            return index;
        }

        if (token.Length == 2)
        {
            if (!optionLookup.TryGetValue(token, out var binding))
            {
                throw new CommandErrorException(
                    new CommandError.UnknownOption(token) { ValidCandidates = optionLookup.Names });
            }

            if (binding.Definition.ValueKind is not OptionValueKind.Flag)
            {
                if (index + 1 >= tokens.Length || tokens[index + 1] == "--")
                {
                    throw new CommandErrorException(new CommandError.MissingOptionValue(token));
                }

                AddOptionValue(commandValues, globalValues, binding, tokens[++index]);
            }
            else AddOptionValue(commandValues, globalValues, binding, null);

            return index;
        }

        for (var characterIndex = 1; characterIndex < token.Length; characterIndex++)
        {
            var name = "-" + token[characterIndex];
            if (!optionLookup.TryGetValue(name, out var binding))
            {
                throw new CommandErrorException(
                    new CommandError.UnknownOption(name) { ValidCandidates = optionLookup.Names });
            }

            if (binding.Definition.ValueKind is not OptionValueKind.Flag)
            {
                throw new CommandErrorException(new CommandError.OptionRequiresSeparateValue(name));
            }

            AddOptionValue(commandValues, globalValues, binding, null);
        }

        return index;
    }

    private static void ParseLongOption(
        string token,
        ReadOnlySpan<string> tokens,
        ref int index,
        OptionLookup optionLookup,
        OptionValue[]? commandValues,
        OptionValue[]? globalValues)
    {
        var equalsIndex = token.IndexOf('=');
        var name = equalsIndex >= 0 ? token[..equalsIndex] : token;
        if (!optionLookup.TryGetValue(name, out var binding))
        {
            throw new CommandErrorException(
                new CommandError.UnknownOption(name) { ValidCandidates = optionLookup.Names });
        }

        if (binding.Definition.ValueKind is not OptionValueKind.Flag)
        {
            if (equalsIndex >= 0)
            {
                AddOptionValue(
                    commandValues,
                    globalValues,
                    binding,
                    token[(equalsIndex + 1)..]);
                return;
            }

            if (index + 1 >= tokens.Length || tokens[index + 1] == "--")
            {
                throw new CommandErrorException(new CommandError.MissingOptionValue(name));
            }

            AddOptionValue(commandValues, globalValues, binding, tokens[++index]);
            return;
        }

        AddOptionValue(
            commandValues,
            globalValues,
            binding,
            equalsIndex >= 0 ? token[(equalsIndex + 1)..] : null);
    }

    private static void AddOptionValue(
        OptionValue[]? commandValues,
        OptionValue[]? globalValues,
        OptionBinding binding,
        string? value)
    {
        var optionValues = binding.IsGlobal
            ? globalValues ?? throw new InvalidOperationException(
                "Global options are not configured.")
            : commandValues ?? throw new InvalidOperationException(
                "Command options are not supported during global option parsing.");
        ref var optionValue = ref optionValues[binding.Definition.Index];
        if (optionValue.IsSupplied)
        {
            if (binding.Definition.ValueKind is not OptionValueKind.Collection)
            {
                throw new CommandErrorException(
                    new CommandError.RepeatedOption(binding.Definition.Name));
            }
        }

        optionValue.Add(value!, binding.Definition.ValueKind is OptionValueKind.Collection);
    }
}
