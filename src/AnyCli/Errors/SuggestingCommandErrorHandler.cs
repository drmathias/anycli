// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

internal sealed class SuggestingCommandErrorHandler(
    ICommandErrorHandler inner,
    ISuggestionMatcher matcher,
    SuggestionOptions options) : ICommandErrorHandler
{
    public ValueTask HandleAsync(
        CommandErrorContext context,
        CancellationToken cancellationToken)
    {
        var suggestion = Suggest(context);

        if (suggestion is null || suggestion.Values.Count == 0) return inner.HandleAsync(context, cancellationToken);

        var max = options.MaxSuggestions;
        if (max <= 0) return inner.HandleAsync(context, cancellationToken);

        if (suggestion.Values.Count > max) suggestion = new TypoSuggestion(Clamp(suggestion.Values, max));

        return inner.HandleAsync(
            context with { Suggestion = suggestion },
            cancellationToken);
    }

    private TypoSuggestion? Suggest(CommandErrorContext context)
    {
        if (context.Error is not ICommandErrorTypo typo) return null;
        if (context.Error is not ICommandErrorCandidateSource source) return null;
        if (source.ValidCandidates.Count == 0) return null;

        var matches = context.Error is CommandError.UnknownCommand
            ? MatchCommandPaths(typo.Typo, source.ValidCandidates)
            : matcher.Match(typo.Typo, source.ValidCandidates);

        return matches.Count == 0 ? null : new TypoSuggestion(matches);
    }

    private string[] MatchCommandPaths(string typo, IReadOnlyList<string> paths)
    {
        var pathByLeaf = new Dictionary<string, string>(paths.Count, StringComparer.Ordinal);
        var leaves = new List<string>(paths.Count);

        foreach (var path in paths)
        {
            var leaf = GetLastSegment(path);
            if (leaf.Length == 0 || pathByLeaf.ContainsKey(leaf)) continue;

            pathByLeaf[leaf] = path;
            leaves.Add(leaf);
        }

        var matchedLeaves = matcher.Match(typo, leaves);
        if (matchedLeaves.Count == 0) return [];

        var result = new string[matchedLeaves.Count];
        for (var index = 0; index < matchedLeaves.Count; index++) result[index] = pathByLeaf[matchedLeaves[index]];

        return result;
    }

    private static string GetLastSegment(string path)
    {
        var index = path.LastIndexOf(' ');
        return index < 0 ? path : path[(index + 1)..];
    }

    private static string[] Clamp(IReadOnlyList<string> values, int max)
    {
        var result = new string[max];
        for (var index = 0; index < max; index++) result[index] = values[index];
        return result;
    }
}
