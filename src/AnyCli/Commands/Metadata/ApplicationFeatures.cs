// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

namespace AnyCli.Commands.Metadata;

internal sealed class ApplicationFeatures
{
    private readonly IReadOnlyDictionary<Type, object> _features;

    internal ApplicationFeatures(IReadOnlyDictionary<Type, object> features)
    {
        ArgumentNullException.ThrowIfNull(features);
        _features = new Dictionary<Type, object>(features);
    }

    internal static ApplicationFeatures Empty { get; } = new(new Dictionary<Type, object>());

    internal static ApplicationFeatures Create(params object[] features)
    {
        ArgumentNullException.ThrowIfNull(features);

        var values = new Dictionary<Type, object>(features.Length);
        foreach (var feature in features)
        {
            ArgumentNullException.ThrowIfNull(feature);
            values[feature.GetType()] = feature;
        }

        return new ApplicationFeatures(values);
    }

    internal TFeature? Get<TFeature>()
        where TFeature : class =>
        _features.TryGetValue(typeof(TFeature), out var feature)
            ? feature as TFeature
            : null;
}
