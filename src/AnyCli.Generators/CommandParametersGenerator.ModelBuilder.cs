// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnyCli.Generators;

public sealed partial class CommandParametersGenerator
{
    private static ParametersModel? GetModel(
        GeneratorSyntaxContext context,
        CancellationToken cancellationToken)
    {
        var declaration = (TypeDeclarationSyntax)context.Node;
        var symbol = context.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken);
        if (symbol is not INamedTypeSymbol type)
        {
            return null;
        }

        var isGlobalOptions = HasGlobalOptionsAttribute(type);
        if (type.TypeKind != TypeKind.Class ||
            type.IsStatic ||
            (type.IsAbstract && !isGlobalOptions) ||
            type.Arity > 0)
        {
            return null;
        }

        if (!TryGetContainingTypes(type, out var containingTypes, out _))
        {
            return null;
        }

        var compilation = context.SemanticModel.Compilation;
        if (!isGlobalOptions && ImplementsGlobalOptionsInterface(type))
        {
            return null;
        }

        var globalOptionsBase = isGlobalOptions ? null : GetGlobalOptionsBase(type);
        var hidesBaseBindings = isGlobalOptions
            ? HasGeneratedGlobalOptionsBase(type)
            : HasGeneratedParameterBase(type);
        var registrations = GetParameterParserRegistrations(
            compilation,
            cancellationToken);
        var arguments = new List<ArgumentModel>();
        var argumentPositions = new List<(int Position, Location Location, string PropertyName)>();
        var options = new List<OptionModel>();
        var globalOptions = new List<OptionModel>();
        var optionNames = new HashSet<string>(StringComparer.Ordinal);
        var diagnostics = new List<DiagnosticModel>();
        var parameterlessConstructors = type.InstanceConstructors
            .Where(constructor =>
                constructor.Parameters.Length == 0 &&
                !constructor.IsStatic &&
                compilation.IsSymbolAccessibleWithin(constructor, type, type))
            .ToArray();
        var hasParameterlessConstructor = parameterlessConstructors.Length > 0;
        var hasRequiredMembers = HasRequiredMembers(type);
        var hasSetsRequiredMembersConstructor = parameterlessConstructors.Any(
            HasSetsRequiredMembersAttribute);
        var hasExplicitParameterlessConstructor = parameterlessConstructors.Any(
            constructor => !constructor.IsImplicitlyDeclared);
        var needsSetsRequiredMembersConstructor =
            !isGlobalOptions &&
            hasRequiredMembers &&
            !hasSetsRequiredMembersConstructor &&
            !hasExplicitParameterlessConstructor;
        if (!isGlobalOptions &&
            hasRequiredMembers &&
            (!hasParameterlessConstructor ||
             (hasExplicitParameterlessConstructor && !hasSetsRequiredMembersConstructor)))
        {
            return null;
        }

        var supportsInitOnly = isGlobalOptions || hasParameterlessConstructor;
        if (isGlobalOptions && ImplementsParametersInterface(type))
        {
            diagnostics.Add(new DiagnosticModel(
                ConflictingParametersKindDiagnostic,
                type.Locations.FirstOrDefault() ?? Location.None,
                type.Name));
        }

        foreach (var property in GetParameterProperties(type, compilation))
        {
            var parameterAttributes = GetParameterAttributes(property);
            if (parameterAttributes.Count == 0) continue;

            if (property.SetMethod is null ||
                (property.SetMethod.IsInitOnly && !supportsInitOnly)) return null;

            var isGlobalOptionProperty = globalOptionsBase is not null &&
                IsDeclaredInTypeOrBase(globalOptionsBase, property.ContainingType);

            foreach (var attribute in parameterAttributes)
            {
                var attributeName = attribute.AttributeClass?.ToDisplayString();
                if (attributeName == OptionAttributeName ||
                    attributeName == RequiredOptionAttributeName)
                {
                    var option = CreateOptionModel(
                        property,
                        attribute,
                        attributeName == RequiredOptionAttributeName,
                        registrations,
                        compilation,
                        diagnostics);
                    if (option is not null)
                    {
                        if (isGlobalOptionProperty)
                        {
                            globalOptions.Add(option);
                        }
                        else
                        {
                            options.Add(option);
                            foreach (var optionName in option.Names)
                            {
                                if (!optionNames.Add(optionName))
                                {
                                    diagnostics.Add(new DiagnosticModel(
                                        DuplicateOptionNameDiagnostic,
                                        GetLocation(property),
                                        property.Name,
                                        optionName));
                                }
                            }
                        }
                    }

                    continue;
                }

                if (isGlobalOptionProperty)
                {
                    continue;
                }

                var isOptionalArgument = attributeName == OptionalArgumentAttributeName;
                var isVariadic = attributeName == VariadicArgumentAttributeName;
                if (!isVariadic && !isOptionalArgument && attributeName != ArgumentAttributeName)
                {
                    continue;
                }

                if (isGlobalOptions)
                {
                    diagnostics.Add(new DiagnosticModel(
                        GlobalOptionCannotBeArgumentDiagnostic,
                        GetLocation(property),
                        property.Name));
                    continue;
                }

                if (attribute.ConstructorArguments.Length == 0 ||
                    attribute.ConstructorArguments[0].Value is not int position)
                {
                    return null;
                }

                var location = GetLocation(property);
                if (position < 0 ||
                    argumentPositions.Any(existing => existing.Position == position))
                {
                    diagnostics.Add(new DiagnosticModel(
                        InvalidArgumentPositionDiagnostic,
                        location,
                        property.Name,
                        position));
                    continue;
                }

                argumentPositions.Add((position, location, property.Name));

                var name = ToCamelCase(property.Name);
                if (attribute.ConstructorArguments.Length > 1 &&
                    attribute.ConstructorArguments[1].Value is string customArgumentName) name = customArgumentName;

                var helpText = GetHelpDescription(property);
                var optional = isOptionalArgument;
                var minimumCount = 0;
                var maximumCount = int.MaxValue;
                ITypeSymbol? parserType = null;
                foreach (var namedArgument in attribute.NamedArguments)
                {
                    if (namedArgument.Key == "Parser" &&
                        namedArgument.Value.Value is ITypeSymbol customParserType) parserType = customParserType;
                    else if (namedArgument.Key == "MinimumCount" &&
                             namedArgument.Value.Value is int customMinimumCount) minimumCount = customMinimumCount;
                    else if (namedArgument.Key == "MaximumCount" &&
                             namedArgument.Value.Value is int customMaximumCount) maximumCount = customMaximumCount;
                }

                ITypeSymbol argumentType;
                ITypeSymbol valueType;
                string elementTypeFullName;
                string collectionTypeFullName;
                var collectionKind = VariadicCollectionKind.Array;
                if (isVariadic)
                {
                    if (!TryGetVariadicCollection(property.Type, out var elementType, out collectionKind))
                    {
                        diagnostics.Add(new DiagnosticModel(
                            InvalidVariadicArgumentDiagnostic,
                            GetLocation(property),
                            property.Name,
                            property.Type.ToDisplayString()));
                        continue;
                    }

                    if (minimumCount < 0)
                    {
                        diagnostics.Add(new DiagnosticModel(
                            InvalidVariadicMinimumCountDiagnostic,
                            GetLocation(property),
                            property.Name,
                            minimumCount));
                        continue;
                    }

                    if (maximumCount <= 1 || maximumCount < minimumCount)
                    {
                        diagnostics.Add(new DiagnosticModel(
                            InvalidVariadicMaximumCountDiagnostic,
                            GetLocation(property),
                            property.Name,
                            maximumCount,
                            minimumCount));
                        continue;
                    }

                    argumentType = elementType;
                    valueType = UnwrapNullable(elementType);
                    elementTypeFullName = GetTypeName(elementType);
                    collectionTypeFullName = GetTypeName(property.Type);
                    optional = false;
                }
                else
                {
                    argumentType = property.Type;
                    valueType = UnwrapNullable(property.Type);
                    elementTypeFullName = GetTypeName(property.Type);
                    collectionTypeFullName = GetTypeName(property.Type);
                }

                string? defaultProviderTypeName = null;
                var defaultProviderKind = DefaultValueProviderKind.Sync;
                if (isOptionalArgument && !TryGetDefaultValueProvider(
                        property,
                        attribute,
                        property.Type,
                        diagnostics,
                        out defaultProviderTypeName,
                        out defaultProviderKind))
                {
                    continue;
                }

                if (isVariadic && !TryGetDefaultValueProvider(
                        property,
                        attribute,
                        property.Type,
                        diagnostics,
                        out defaultProviderTypeName,
                        out defaultProviderKind))
                {
                    continue;
                }

                var hasInitializer = HasPropertyInitializer(property) &&
                    (isOptionalArgument || isVariadic);
                string? defaultFallbackExpression = null;
                if ((isOptionalArgument || isVariadic) &&
                    defaultProviderTypeName is null)
                {
                    _ = TryGetDefaultValueFallback(
                        property,
                        compilation,
                        out defaultFallbackExpression);
                }

                var hasDefaultSource = defaultFallbackExpression is not null ||
                    defaultProviderTypeName is not null ||
                    hasInitializer;
                var isRequiredArgument = !isOptionalArgument &&
                    (!isVariadic || (minimumCount > 0 && !hasDefaultSource));
                var defaultDisplay = GetDefaultValueDisplay(property);
                if (!ShouldUseDefaultValueDisplay(
                        property,
                        defaultDisplay,
                        isRequiredArgument,
                        hasDefaultSource,
                        diagnostics))
                {
                    defaultDisplay = new HelpTextModel(null, null);
                }

                if (!TryCreateParsePlan(
                    argumentType,
                    valueType,
                    parserType,
                    registrations.Parsers,
                    registrations.EnumParser,
                    out var parsePlan,
                    out var failingParserType,
                    out var parsePlanFailure))
                {
                    diagnostics.Add(CreateParsePlanDiagnostic(
                        property,
                        argumentType,
                        valueType,
                        failingParserType,
                        parsePlanFailure));
                    continue;
                }

                if (parsePlan.IsAmbiguous)
                {
                    diagnostics.Add(CreateAmbiguousParserDiagnostic(property, parsePlan));
                }

                var (hintValues, hintValuesAreExhaustive) = GetHintValues(property, valueType);
                arguments.Add(new ArgumentModel(
                    name,
                    helpText,
                    property.Name,
                    property.SetMethod!.IsInitOnly,
                    position,
                    optional,
                    isVariadic,
                    elementTypeFullName,
                    collectionTypeFullName,
                    collectionKind,
                    minimumCount,
                    maximumCount,
                    defaultFallbackExpression,
                    defaultProviderTypeName,
                    defaultProviderKind,
                    hasInitializer,
                    defaultDisplay,
                    hintValues,
                    hintValuesAreExhaustive,
                    parsePlan));
            }
        }

        ValidateArgumentPositions(argumentPositions, diagnostics);

        return !isGlobalOptions &&
               arguments.Count == 0 &&
               options.Count == 0 &&
               globalOptions.Count == 0 &&
               globalOptionsBase is null &&
               diagnostics.Count == 0
            ? null
            : new ParametersModel(
                type.ContainingNamespace.IsGlobalNamespace ? string.Empty : type.ContainingNamespace.ToDisplayString(),
                type.Name,
                type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                GetAccessibility(type.DeclaredAccessibility),
                type.IsSealed,
                type.IsRecord,
                needsSetsRequiredMembersConstructor,
                isGlobalOptions,
                ImplementsGlobalOptionsInterface(type),
                ImplementsParametersInterface(type),
                containingTypes,
                hidesBaseBindings,
                [.. arguments.OrderBy(argument => argument.Position)],
                [.. options],
                [.. globalOptions],
                [.. diagnostics]);
    }

    private static void ValidateArgumentPositions(
        IReadOnlyList<(int Position, Location Location, string PropertyName)> positions,
        List<DiagnosticModel> diagnostics)
    {
        var expectedPosition = 0;
        foreach (var (position, location, propertyName) in positions.OrderBy(item => item.Position))
        {
            if (position != expectedPosition)
            {
                diagnostics.Add(new DiagnosticModel(
                    InvalidArgumentPositionDiagnostic,
                    location,
                    propertyName,
                    position));
                return;
            }

            expectedPosition++;
        }
    }

    private static IReadOnlyList<AttributeData> GetParameterAttributes(IPropertySymbol property)
    {
        for (var current = property; current is not null; current = current.OverriddenProperty)
        {
            var attributes = current.GetAttributes()
                .Where(attribute => IsParameterAttribute(attribute.AttributeClass))
                .ToArray();
            if (attributes.Length > 0)
            {
                return attributes;
            }
        }

        return [];
    }

    private static bool IsParameterAttribute(INamedTypeSymbol? attributeClass)
    {
        var attributeName = attributeClass?.ToDisplayString();
        return attributeName == OptionAttributeName ||
               attributeName == RequiredOptionAttributeName ||
               attributeName == ArgumentAttributeName ||
               attributeName == OptionalArgumentAttributeName ||
               attributeName == VariadicArgumentAttributeName;
    }

    private static IEnumerable<IPropertySymbol> GetParameterProperties(
        INamedTypeSymbol type,
        Compilation compilation)
    {
        var hierarchy = new Stack<INamedTypeSymbol>();
        for (var current = type;
             current is not null && current.SpecialType != SpecialType.System_Object;
             current = current.BaseType)
        {
            hierarchy.Push(current);
        }

        var properties = new List<IPropertySymbol>();
        var propertyIndexes = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var current in hierarchy)
        {
            foreach (var property in current.GetMembers().OfType<IPropertySymbol>())
            {
                if (property.IsStatic ||
                    property.IsIndexer ||
                    property.SetMethod is null ||
                    !compilation.IsSymbolAccessibleWithin(property, type, type) ||
                    !compilation.IsSymbolAccessibleWithin(property.SetMethod, type, type))
                {
                    continue;
                }

                if (propertyIndexes.TryGetValue(property.Name, out var existingIndex))
                {
                    properties[existingIndex] = property;
                }
                else
                {
                    propertyIndexes.Add(property.Name, properties.Count);
                    properties.Add(property);
                }
            }
        }

        return properties;
    }

    private static OptionModel? CreateOptionModel(
        IPropertySymbol property,
        AttributeData attribute,
        bool required,
        RegistrationSet registrations,
        Compilation compilation,
        List<DiagnosticModel> diagnostics)
    {
        var name = "--" + ToKebabCase(property.Name);
        if (attribute.ConstructorArguments.Length > 0)
        {
            var explicitName = attribute.ConstructorArguments[0].Value as string;
            if (!TryNormalizeOptionName(explicitName, out name))
            {
                diagnostics.Add(new DiagnosticModel(
                    InvalidOptionNameDiagnostic,
                    GetLocation(property),
                    property.Name,
                    explicitName ?? "<null>"));
                return null;
            }
        }

        var aliases = new List<string>();
        var hasInvalidAlias = false;
        for (var argumentIndex = 1; argumentIndex < attribute.ConstructorArguments.Length; argumentIndex++)
        {
            var argument = attribute.ConstructorArguments[argumentIndex];
            if (argument.Kind == TypedConstantKind.Array)
            {
                if (argument.IsNull)
                {
                    diagnostics.Add(new DiagnosticModel(
                        InvalidOptionAliasDiagnostic,
                        GetLocation(property),
                        property.Name,
                        "<null>"));
                    hasInvalidAlias = true;
                    continue;
                }

                foreach (var aliasValue in argument.Values)
                {
                    if (aliasValue.Value is string alias &&
                        TryNormalizeOptionName(alias, out var normalizedAlias))
                    {
                        aliases.Add(normalizedAlias);
                    }
                    else
                    {
                        diagnostics.Add(new DiagnosticModel(
                            InvalidOptionAliasDiagnostic,
                            GetLocation(property),
                            property.Name,
                            aliasValue.Value as string ?? "<null>"));
                        hasInvalidAlias = true;
                    }
                }
            }
            else if (argument.Value is string alias &&
                     TryNormalizeOptionName(alias, out var normalizedAlias))
            {
                aliases.Add(normalizedAlias);
            }
            else
            {
                diagnostics.Add(new DiagnosticModel(
                    InvalidOptionAliasDiagnostic,
                    GetLocation(property),
                    property.Name,
                    argument.Value as string ?? "<null>"));
                hasInvalidAlias = true;
            }
        }

        if (hasInvalidAlias)
        {
            return null;
        }

        var helpText = GetHelpDescription(property);
        ITypeSymbol? parserType = null;
        foreach (var namedArgument in attribute.NamedArguments)
        {
            if (namedArgument.Key == "Parser" &&
                namedArgument.Value.Value is ITypeSymbol customParserType)
            {
                parserType = customParserType;
            }
        }

        var isCollection = TryGetVariadicCollection(
            property.Type,
            out var elementType,
            out var collectionKind);
        ITypeSymbol argumentType;
        ITypeSymbol valueType;
        string elementTypeFullName;
        bool isFlag;

        if (isCollection)
        {
            argumentType = elementType;
            valueType = UnwrapNullable(elementType);
            elementTypeFullName = GetTypeName(elementType);
            isFlag = false;
        }
        else
        {
            argumentType = property.Type;
            valueType = UnwrapNullable(property.Type);
            elementTypeFullName = GetTypeName(property.Type);
            isFlag = valueType.SpecialType == SpecialType.System_Boolean;
        }

        string? defaultProviderTypeName = null;
        var defaultProviderKind = DefaultValueProviderKind.Sync;
        if (!required && !TryGetDefaultValueProvider(
                property,
                attribute,
                property.Type,
                diagnostics,
                out defaultProviderTypeName,
                out defaultProviderKind))
        {
            return null;
        }

        string? defaultFallbackExpression = null;
        if (!required &&
            defaultProviderTypeName is null)
        {
            _ = TryGetDefaultValueFallback(
                property,
                compilation,
                out defaultFallbackExpression);
        }

        var hasInitializer = HasPropertyInitializer(property);
        var defaultDisplay = GetDefaultValueDisplay(property);
        if (!ShouldUseDefaultValueDisplay(
                property,
                defaultDisplay,
                required,
                defaultFallbackExpression is not null ||
                defaultProviderTypeName is not null ||
                hasInitializer,
                diagnostics))
        {
            defaultDisplay = new HelpTextModel(null, null);
        }

        if (!TryCreateParsePlan(
                argumentType,
                valueType,
                parserType,
                registrations.Parsers,
                registrations.EnumParser,
                out var parsePlan,
                out var failingParserType,
                out var parsePlanFailure))
        {
            diagnostics.Add(CreateParsePlanDiagnostic(
                property,
                argumentType,
                valueType,
                failingParserType,
                parsePlanFailure));
            return null;
        }

        if (parsePlan.IsAmbiguous)
        {
            diagnostics.Add(CreateAmbiguousParserDiagnostic(property, parsePlan));
        }

        var (hintValues, hintValuesAreExhaustive) = GetHintValues(property, valueType);
        return new OptionModel(
            name,
            aliases,
            helpText,
            property.Name,
            property.SetMethod!.IsInitOnly,
            required,
            isFlag,
            isCollection,
            elementTypeFullName,
            collectionKind,
            defaultFallbackExpression,
            defaultProviderTypeName,
            defaultProviderKind,
            hasInitializer,
            defaultDisplay,
            hintValues,
            hintValuesAreExhaustive,
            parsePlan);
    }
}
