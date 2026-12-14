// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Errors;

/// <summary>
/// Ranks candidates by their edit distance from the mistyped token.
/// </summary>
/// <remarks>
/// Matching ignores case and leading dashes, so <c>--verbsoe</c> matches <c>--verbose</c>.
/// Transpositions count as a single edit, and candidates are returned in registration order when
/// their scores are equal.
/// </remarks>
public sealed class DefaultSuggestionMatcher : ISuggestionMatcher
{
    /// <inheritdoc/>
    public IReadOnlyList<string> Match(string typo, IReadOnlyList<string> candidates)
    {
        ArgumentNullException.ThrowIfNull(typo);
        ArgumentNullException.ThrowIfNull(candidates);

        if (candidates.Count == 0) return [];

        var normalizedTypo = Normalize(typo);
        if (normalizedTypo.Length == 0) return [];

        List<ScoredCandidate>? matches = null;

        for (var index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];
            if (string.IsNullOrWhiteSpace(candidate)) continue;

            var normalizedCandidate = Normalize(candidate);
            if (normalizedCandidate.Length == 0) continue;

            var distance = ComputeDistance(normalizedTypo, normalizedCandidate);
            if (!IsMatch(normalizedTypo, normalizedCandidate, distance)) continue;

            matches ??= [];
            matches.Add(new ScoredCandidate(distance, index, candidate));
        }

        if (matches is null) return [];

        matches.Sort(static (left, right) =>
        {
            var comparison = left.Distance.CompareTo(right.Distance);
            return comparison != 0 ? comparison : left.Index.CompareTo(right.Index);
        });

        var result = new string[matches.Count];
        for (var index = 0; index < matches.Count; index++) result[index] = matches[index].Value;

        return result;
    }

    private static bool IsMatch(string typo, string candidate, int distance)
    {
        if (distance == 0) return true;

        var threshold = typo.Length switch
        {
            <= 3 => 1,
            <= 6 => 2,
            _ => 3,
        };

        return distance <= threshold && (typo.Length > 2 || distance < candidate.Length);
    }

    private static string Normalize(string value)
    {
        var span = value.AsSpan().Trim();

        var start = 0;
        while (start < span.Length && span[start] == '-') start++;

        var trimmed = start > 0 ? span[start..] : span;
        return trimmed.ToString().ToLowerInvariant();
    }

    private static int ComputeDistance(string left, string right)
    {
        if (left.Length == 0) return right.Length;
        if (right.Length == 0) return left.Length;

        var previousPrevious = new int[right.Length + 1];
        var previous = new int[right.Length + 1];
        var current = new int[right.Length + 1];

        for (var index = 0; index <= right.Length; index++) previous[index] = index;

        for (var leftIndex = 1; leftIndex <= left.Length; leftIndex++)
        {
            current[0] = leftIndex;

            for (var rightIndex = 1; rightIndex <= right.Length; rightIndex++)
            {
                var cost = left[leftIndex - 1] == right[rightIndex - 1] ? 0 : 1;
                var value = Math.Min(
                    Math.Min(
                        current[rightIndex - 1] + 1,
                        previous[rightIndex] + 1),
                    previous[rightIndex - 1] + cost);

                if (leftIndex > 1 &&
                    rightIndex > 1 &&
                    left[leftIndex - 1] == right[rightIndex - 2] &&
                    left[leftIndex - 2] == right[rightIndex - 1])
                {
                    value = Math.Min(value, previousPrevious[rightIndex - 2] + 1);
                }

                current[rightIndex] = value;
            }

            var scratch = previousPrevious;
            previousPrevious = previous;
            previous = current;
            current = scratch;
        }

        return previous[right.Length];
    }

    private readonly record struct ScoredCandidate(int Distance, int Index, string Value);
}
