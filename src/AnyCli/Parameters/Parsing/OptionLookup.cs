// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Parameters.Parsing;

internal readonly record struct OptionBinding(OptionDefinition Definition, bool IsGlobal);

internal sealed class OptionLookup
{
    private static readonly string[] HelpSuggestionNames = ["-h", "--help"];
    private static readonly string[] HelpAndVersionSuggestionNames = ["-h", "--help", "-v", "--version"];
    private static readonly string[] EmptyNames = [];
    private static readonly OptionBinding[] EmptyBindings = [];

    private readonly string[] _bindingNames;
    private readonly OptionBinding[] _bindings;
    private readonly int _bindingCount;

    private OptionLookup(
        string[] bindingNames,
        OptionBinding[] bindings,
        int bindingCount,
        IReadOnlyList<string> names)
    {
        _bindingNames = bindingNames;
        _bindings = bindings;
        _bindingCount = bindingCount;
        Names = names;
    }

    public static OptionLookup Empty { get; } = new(EmptyNames, EmptyBindings, 0, EmptyNames);

    /// <summary>
    /// Gets the option names known at this level, including names that are only used for
    /// suggestions and cannot be bound (such as framework options).
    /// </summary>
    public IReadOnlyList<string> Names { get; }

    public bool ContainsKey(string name)
    {
        var bindingNames = _bindingNames;
        for (var index = 0; index < _bindingCount; index++)
        {
            if (string.Equals(bindingNames[index], name, StringComparison.Ordinal)) return true;
        }

        return false;
    }

    public bool TryGetValue(string name, out OptionBinding binding)
    {
        var bindingNames = _bindingNames;
        for (var index = 0; index < _bindingCount; index++)
        {
            if (string.Equals(bindingNames[index], name, StringComparison.Ordinal))
            {
                binding = _bindings[index];
                return true;
            }
        }

        binding = default;
        return false;
    }

    /// <summary>
    /// Gets the framework option names that can be suggested but are not part of the binding
    /// lookup.
    /// </summary>
    public static IReadOnlyList<string> FrameworkSuggestionNames(bool hasVersion) =>
        hasVersion ? HelpAndVersionSuggestionNames : HelpSuggestionNames;

    public static OptionLookup Create(
        IReadOnlyList<OptionDefinition> optionDefinitions,
        IReadOnlyList<OptionDefinition> globalOptionDefinitions,
        IReadOnlyList<string>? additionalNames = null)
    {
        var additionalCount = additionalNames?.Count ?? 0;
        if (optionDefinitions.Count == 0 &&
            globalOptionDefinitions.Count == 0 &&
            additionalCount == 0) return Empty;

        var capacity = 0;
        for (var index = 0; index < globalOptionDefinitions.Count; index++)
        {
            capacity += globalOptionDefinitions[index].Names.Count;
        }

        for (var index = 0; index < optionDefinitions.Count; index++)
        {
            capacity += optionDefinitions[index].Names.Count;
        }

        var bindingNames = capacity == 0 ? EmptyNames : new string[capacity];
        var bindings = capacity == 0 ? EmptyBindings : new OptionBinding[capacity];
        var bindingCount = 0;
        var names = new List<string>(capacity + additionalCount);

        for (var index = 0; index < globalOptionDefinitions.Count; index++)
        {
            var option = globalOptionDefinitions[index];
            var optionNames = option.Names;
            for (var nameIndex = 0; nameIndex < optionNames.Count; nameIndex++)
            {
                var name = optionNames[nameIndex];
                AddBinding(bindingNames, bindings, ref bindingCount, name, new OptionBinding(option, IsGlobal: true));
                AddSuggestionName(names, name);
            }
        }

        for (var index = 0; index < optionDefinitions.Count; index++)
        {
            var option = optionDefinitions[index];
            var optionNames = option.Names;
            for (var nameIndex = 0; nameIndex < optionNames.Count; nameIndex++)
            {
                var name = optionNames[nameIndex];
                AddBinding(bindingNames, bindings, ref bindingCount, name, new OptionBinding(option, IsGlobal: false));
                AddSuggestionName(names, name);
            }
        }

        if (additionalNames is not null)
        {
            for (var index = 0; index < additionalNames.Count; index++)
            {
                AddSuggestionName(names, additionalNames[index]);
            }
        }

        return new OptionLookup(bindingNames, bindings, bindingCount, names);
    }

    private static void AddBinding(
        string[] names,
        OptionBinding[] bindings,
        ref int count,
        string name,
        OptionBinding binding)
    {
        for (var index = 0; index < count; index++)
        {
            if (string.Equals(names[index], name, StringComparison.Ordinal))
            {
                bindings[index] = binding;
                return;
            }
        }

        names[count] = name;
        bindings[count] = binding;
        count++;
    }

    private static void AddSuggestionName(List<string> names, string name)
    {
        for (var index = 0; index < names.Count; index++)
        {
            if (string.Equals(names[index], name, StringComparison.Ordinal)) return;
        }

        names.Add(name);
    }
}
