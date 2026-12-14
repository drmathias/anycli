// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Parameters.Parsing;

internal readonly record struct OptionBinding(OptionDefinition Definition, bool IsGlobal);

internal sealed class OptionLookup
{
    private readonly IReadOnlyDictionary<string, OptionBinding> _bindings;

    private OptionLookup(IReadOnlyDictionary<string, OptionBinding> bindings, IReadOnlyList<string> names)
    {
        _bindings = bindings;
        Names = names;
    }

    public static OptionLookup Empty { get; } = new(new Dictionary<string, OptionBinding>(StringComparer.Ordinal), []);

    /// <summary>
    /// Gets the option names known at this level, including names that are only used for
    /// suggestions and cannot be bound (such as framework options).
    /// </summary>
    public IReadOnlyList<string> Names { get; }

    public bool ContainsKey(string name) => _bindings.ContainsKey(name);

    public bool TryGetValue(string name, out OptionBinding binding) => _bindings.TryGetValue(name, out binding);

    /// <summary>
    /// Gets the framework option names that can be suggested but are not part of the binding
    /// lookup.
    /// </summary>
    public static IReadOnlyList<string> FrameworkSuggestionNames(bool hasVersion) =>
        hasVersion ? ["-h", "--help", "-v", "--version"] : ["-h", "--help"];

    public static OptionLookup Create(
        IReadOnlyList<OptionDefinition> optionDefinitions,
        IReadOnlyList<OptionDefinition> globalOptionDefinitions,
        IReadOnlyList<string>? additionalNames = null)
    {
        if (optionDefinitions.Count == 0 &&
            globalOptionDefinitions.Count == 0 &&
            (additionalNames is null || additionalNames.Count == 0)) return Empty;

        var capacity = 0;
        foreach (var option in globalOptionDefinitions) capacity += option.Names.Count;
        foreach (var option in optionDefinitions) capacity += option.Names.Count;

        var bindings = new Dictionary<string, OptionBinding>(capacity, StringComparer.Ordinal);
        var names = new List<string>(capacity + (additionalNames?.Count ?? 0));
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var option in globalOptionDefinitions)
        {
            foreach (var name in option.Names)
            {
                bindings[name] = new OptionBinding(option, IsGlobal: true);
                if (seen.Add(name)) names.Add(name);
            }
        }

        foreach (var option in optionDefinitions)
        {
            foreach (var name in option.Names)
            {
                bindings[name] = new OptionBinding(option, IsGlobal: false);
                if (seen.Add(name)) names.Add(name);
            }
        }

        if (additionalNames is not null)
        {
            foreach (var name in additionalNames)
            {
                if (seen.Add(name)) names.Add(name);
            }
        }

        return new OptionLookup(bindings, names);
    }
}
