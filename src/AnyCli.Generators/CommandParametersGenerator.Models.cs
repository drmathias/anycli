// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace AnyCli.Generators;

public sealed partial class CommandParametersGenerator
{
    private sealed class HelpTextModel(string? text, string? resourceKey)
    {
        public string? Text { get; } = text;

        public string? ResourceKey { get; } = resourceKey;

        public bool IsEmpty =>
            string.IsNullOrEmpty(Text) && string.IsNullOrEmpty(ResourceKey);
    }

    private sealed class OptionModel(
        string name,
        IReadOnlyList<string> aliases,
        HelpTextModel helpText,
        string propertyName,
        bool isInitOnly,
        bool required,
        bool isFlag,
        bool isCollection,
        string elementTypeFullName,
        VariadicCollectionKind collectionKind,
        string? defaultValueFallbackExpression,
        string? defaultValueProviderTypeName,
        DefaultValueProviderKind defaultValueProviderKind,
        bool hasInitializer,
        HelpTextModel defaultValueDisplay,
        IReadOnlyList<string> hintValues,
        bool hintValuesAreExhaustive,
        ParsePlan parsePlan)
    {
        public string Name { get; } = name;

        public IReadOnlyList<string> Aliases { get; } = aliases;

        public IReadOnlyList<string> Names { get; } = [name, .. aliases];

        public HelpTextModel HelpText { get; } = helpText;

        public string PropertyName { get; } = propertyName;

        public bool IsInitOnly { get; } = isInitOnly;

        public bool Required { get; } = required;

        public bool IsFlag { get; } = isFlag;

        public bool IsCollection { get; } = isCollection;

        public string ElementTypeFullName { get; } = elementTypeFullName;

        public VariadicCollectionKind CollectionKind { get; } = collectionKind;

        public string? DefaultValueFallbackExpression { get; } = defaultValueFallbackExpression;

        public string? DefaultValueProviderTypeName { get; } = defaultValueProviderTypeName;

        public DefaultValueProviderKind DefaultValueProviderKind { get; } = defaultValueProviderKind;

        public bool HasInitializer { get; } = hasInitializer;

        public HelpTextModel DefaultValueDisplay { get; } = defaultValueDisplay;

        public IReadOnlyList<string> HintValues { get; } = hintValues;

        public bool HintValuesAreExhaustive { get; } = hintValuesAreExhaustive;

        public ParsePlan ParsePlan { get; } = parsePlan;
    }

    private sealed class ContainingTypeModel(
        string accessibility,
        string keyword,
        string name,
        string typeParameterList)
    {
        public string Accessibility { get; } = accessibility;

        public string Keyword { get; } = keyword;

        public string Name { get; } = name;

        public string TypeParameterList { get; } = typeParameterList;
    }

    private sealed class ParametersModel
    {
        public ParametersModel(
            string @namespace,
            string typeName,
            string fullTypeName,
            string accessibility,
            bool isSealed,
            bool isRecord,
            bool needsSetsRequiredMembersConstructor,
            bool isGlobalOptions,
            bool implementsGlobalOptionsInterface,
            bool implementsParametersInterface,
            IReadOnlyList<ContainingTypeModel> containingTypes,
            bool hidesBaseBindings,
            IReadOnlyList<ArgumentModel> arguments,
            IReadOnlyList<OptionModel> options,
            IReadOnlyList<OptionModel> globalOptions,
            IReadOnlyList<DiagnosticModel> diagnostics)
        {
            Namespace = @namespace;
            TypeName = typeName;
            FullTypeName = fullTypeName;
            Accessibility = accessibility;
            IsSealed = isSealed;
            IsRecord = isRecord;
            NeedsSetsRequiredMembersConstructor = needsSetsRequiredMembersConstructor;
            IsGlobalOptions = isGlobalOptions;
            ImplementsGlobalOptionsInterface = implementsGlobalOptionsInterface;
            ImplementsParametersInterface = implementsParametersInterface;
            ContainingTypes = containingTypes;
            HidesBaseBindings = hidesBaseBindings;
            Arguments = arguments;
            Options = options;
            GlobalOptions = globalOptions;
            Diagnostics = diagnostics;
        }

        public string Namespace { get; }

        public string TypeName { get; }

        public string FullTypeName { get; }

        public string Accessibility { get; }

        public bool IsSealed { get; }

        public bool IsRecord { get; }

        public bool NeedsSetsRequiredMembersConstructor { get; }

        public bool IsGlobalOptions { get; }

        public bool ImplementsGlobalOptionsInterface { get; }

        public bool ImplementsParametersInterface { get; }

        public IReadOnlyList<ContainingTypeModel> ContainingTypes { get; }

        public bool HidesBaseBindings { get; }

        public IReadOnlyList<ArgumentModel> Arguments { get; }

        public IReadOnlyList<OptionModel> Options { get; }

        public IReadOnlyList<OptionModel> GlobalOptions { get; }

        public IReadOnlyList<DiagnosticModel> Diagnostics { get; }
    }

    private sealed class ArgumentModel
    {
        public ArgumentModel(
            string name,
            HelpTextModel helpText,
            string propertyName,
            bool isInitOnly,
            int position,
            bool optional,
            bool variadic,
            string elementTypeFullName,
            string collectionTypeFullName,
            VariadicCollectionKind collectionKind,
            int minimumCount,
            int maximumCount,
            string? defaultValueFallbackExpression,
            string? defaultValueProviderTypeName,
            DefaultValueProviderKind defaultValueProviderKind,
            bool hasInitializer,
            HelpTextModel defaultValueDisplay,
            IReadOnlyList<string> hintValues,
            bool hintValuesAreExhaustive,
            ParsePlan parsePlan)
        {
            Name = name;
            HelpText = helpText;
            PropertyName = propertyName;
            IsInitOnly = isInitOnly;
            Position = position;
            Optional = optional;
            Variadic = variadic;
            ElementTypeFullName = elementTypeFullName;
            CollectionTypeFullName = collectionTypeFullName;
            CollectionKind = collectionKind;
            MinimumCount = minimumCount;
            MaximumCount = maximumCount;
            DefaultValueFallbackExpression = defaultValueFallbackExpression;
            DefaultValueProviderTypeName = defaultValueProviderTypeName;
            DefaultValueProviderKind = defaultValueProviderKind;
            HasInitializer = hasInitializer;
            DefaultValueDisplay = defaultValueDisplay;
            HintValues = hintValues;
            HintValuesAreExhaustive = hintValuesAreExhaustive;
            ParsePlan = parsePlan;
        }

        public string Name { get; }

        public HelpTextModel HelpText { get; }

        public string PropertyName { get; }

        public bool IsInitOnly { get; }

        public int Position { get; }

        public bool Optional { get; }

        public bool Variadic { get; }

        public string ElementTypeFullName { get; }

        public string CollectionTypeFullName { get; }

        public VariadicCollectionKind CollectionKind { get; }

        public int MinimumCount { get; }

        public int MaximumCount { get; }

        public string? DefaultValueFallbackExpression { get; }

        public string? DefaultValueProviderTypeName { get; }

        public DefaultValueProviderKind DefaultValueProviderKind { get; }

        public bool HasInitializer { get; }

        public HelpTextModel DefaultValueDisplay { get; }

        public IReadOnlyList<string> HintValues { get; }

        public bool HintValuesAreExhaustive { get; }

        public ParsePlan ParsePlan { get; }
    }

    private sealed class RegistrationSet(
        IReadOnlyDictionary<ITypeSymbol, ITypeSymbol> parsers,
        ITypeSymbol? enumParser,
        IReadOnlyList<DiagnosticModel> diagnostics)
    {
        public IReadOnlyDictionary<ITypeSymbol, ITypeSymbol> Parsers { get; } = parsers;

        public ITypeSymbol? EnumParser { get; } = enumParser;

        public IReadOnlyList<DiagnosticModel> Diagnostics { get; } = diagnostics;
    }

    private sealed class ParsePlan(
        ParseKind kind,
        string valueTypeFullName,
        string? parserTypeFullName)
    {
        public ParseKind Kind { get; } = kind;

        public string ValueTypeFullName { get; } = valueTypeFullName;

        public string? ParserTypeFullName { get; } = parserTypeFullName;

        public bool IsAsync => Kind is ParseKind.CustomAsync or ParseKind.EnumCustomAsync;

        public bool IsAmbiguous { get; set; }
    }

    private sealed class DiagnosticModel(
        DiagnosticDescriptor descriptor,
        Location location,
        params object?[] messageArgs)
    {
        public DiagnosticDescriptor Descriptor { get; } = descriptor;

        public Location Location { get; } = location;

        public object?[] MessageArgs { get; } = messageArgs;
    }

    private enum VariadicCollectionKind
    {
        Array,
        ReadOnlyList,
        ReadOnlyCollection,
        ReadOnlySet,
        List,
        Collection,
        Enumerable,
        HashSet,
        Set,
        FrozenSet,
        LinkedList,
        ReadOnlyCollectionConcrete,
        CollectionConcrete,
        ImmutableArray,
        ImmutableList,
        ImmutableHashSet,
    }

    private enum DefaultValueProviderKind
    {
        Sync,
        Async,
    }

    private enum DefaultValueProviderValidation
    {
        Invalid,
        Sync,
        Async,
        Ambiguous,
    }

    private enum ParseKind
    {
        String,
        Enum,
        EnumCustom,
        EnumCustomAsync,
        SpanParsable,
        Parsable,
        Custom,
        CustomAsync,
    }

    private enum ParserKind
    {
        None,
        Sync,
        Async,
        Ambiguous,
    }

    private enum ParsePlanFailure
    {
        None,
        InvalidParser,
        Unsupported,
    }
}
