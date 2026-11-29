// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace AnyCli.Generators;

public sealed partial class CommandParametersGenerator
{
    private static bool TryGetVariadicCollection(
        ITypeSymbol type,
        out ITypeSymbol elementType,
        out VariadicCollectionKind collectionKind)
    {
        if (type is IArrayTypeSymbol { Rank: 1 } array)
        {
            elementType = array.ElementType;
            collectionKind = VariadicCollectionKind.Array;
            return true;
        }

        if (type is INamedTypeSymbol named && named.TypeArguments.Length == 1)
        {
            var definition = named.OriginalDefinition;
            var collectionNamespace = definition.ContainingNamespace.ToDisplayString();
            var kind = (collectionNamespace, definition.MetadataName) switch
            {
                ("System.Collections.Generic", "IReadOnlyList`1") =>
                    (VariadicCollectionKind?)VariadicCollectionKind.ReadOnlyList,
                ("System.Collections.Generic", "IReadOnlyCollection`1") =>
                    VariadicCollectionKind.ReadOnlyCollection,
                ("System.Collections.Generic", "IReadOnlySet`1") =>
                    VariadicCollectionKind.ReadOnlySet,
                ("System.Collections.Generic", "IList`1") => VariadicCollectionKind.List,
                ("System.Collections.Generic", "List`1") => VariadicCollectionKind.List,
                ("System.Collections.Generic", "ICollection`1") => VariadicCollectionKind.Collection,
                ("System.Collections.Generic", "IEnumerable`1") => VariadicCollectionKind.Enumerable,
                ("System.Collections.Generic", "HashSet`1") => VariadicCollectionKind.HashSet,
                ("System.Collections.Generic", "ISet`1") => VariadicCollectionKind.Set,
                ("System.Collections.Generic", "LinkedList`1") => VariadicCollectionKind.LinkedList,
                ("System.Collections.Frozen", "FrozenSet`1") => VariadicCollectionKind.FrozenSet,
                ("System.Collections.ObjectModel", "ReadOnlyCollection`1") =>
                    VariadicCollectionKind.ReadOnlyCollectionConcrete,
                ("System.Collections.ObjectModel", "Collection`1") =>
                    VariadicCollectionKind.CollectionConcrete,
                ("System.Collections.Immutable", "ImmutableArray`1") =>
                    VariadicCollectionKind.ImmutableArray,
                ("System.Collections.Immutable", "ImmutableList`1") =>
                    VariadicCollectionKind.ImmutableList,
                ("System.Collections.Immutable", "ImmutableHashSet`1") =>
                    VariadicCollectionKind.ImmutableHashSet,
                _ => null,
            };

            if (kind is not null)
            {
                elementType = named.TypeArguments[0];
                collectionKind = kind.Value;
                return true;
            }
        }

        elementType = null!;
        collectionKind = default;
        return false;
    }

    private static bool TryCreateParsePlan(
        ITypeSymbol argumentType,
        ITypeSymbol valueType,
        ITypeSymbol? parserType,
        IReadOnlyDictionary<ITypeSymbol, ITypeSymbol> registeredParsers,
        ITypeSymbol? enumParser,
        out ParsePlan parsePlan,
        out ITypeSymbol? failingParserType,
        out ParsePlanFailure failure)
    {
        parsePlan = null!;
        failingParserType = null;
        failure = ParsePlanFailure.None;

        if (parserType is not null)
        {
            return TryCreateCustomParsePlan(
                parserType,
                valueType,
                out parsePlan,
                out failingParserType,
                out failure);
        }

        if (registeredParsers.TryGetValue(valueType, out var registeredParser))
        {
            return TryCreateCustomParsePlan(
                registeredParser,
                valueType,
                out parsePlan,
                out failingParserType,
                out failure);
        }

        if (argumentType.SpecialType == SpecialType.System_String)
        {
            parsePlan = new ParsePlan(
                ParseKind.String,
                argumentType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                null);
            return true;
        }

        if (valueType.TypeKind == TypeKind.Enum)
        {
            if (enumParser is null)
            {
                parsePlan = new ParsePlan(
                    ParseKind.Enum,
                    valueType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    null);
                return true;
            }

            var enumParserKind = GetEnumParserKind(enumParser);
            if (enumParserKind == ParserKind.None)
            {
                failingParserType = enumParser;
                failure = ParsePlanFailure.InvalidParser;
                return false;
            }

            var useAsyncEnumParser = enumParserKind == ParserKind.Async ||
                (enumParserKind == ParserKind.Ambiguous &&
                 enumParser is INamedTypeSymbol enumParserType &&
                 IsInstantiableClass(enumParserType));
            parsePlan = new ParsePlan(
                useAsyncEnumParser
                    ? ParseKind.EnumCustomAsync
                    : ParseKind.EnumCustom,
                valueType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                enumParser.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
            {
                IsAmbiguous = enumParserKind == ParserKind.Ambiguous,
            };
            return true;
        }

        if (ImplementsGenericInterface(valueType, SpanParsableInterfaceName))
        {
            parsePlan = new ParsePlan(
                ParseKind.SpanParsable,
                valueType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                null);
            return true;
        }

        if (ImplementsGenericInterface(valueType, ParsableInterfaceName))
        {
            parsePlan = new ParsePlan(
                ParseKind.Parsable,
                valueType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                null);
            return true;
        }

        failure = ParsePlanFailure.Unsupported;
        return false;
    }

    private static bool TryCreateCustomParsePlan(
        ITypeSymbol parserType,
        ITypeSymbol valueType,
        out ParsePlan parsePlan,
        out ITypeSymbol? failingParserType,
        out ParsePlanFailure failure)
    {
        parsePlan = null!;
        failingParserType = null;
        failure = ParsePlanFailure.None;

        var parserKind = GetParameterParserKind(parserType, valueType);
        if (parserKind == ParserKind.None)
        {
            failingParserType = parserType;
            failure = ParsePlanFailure.InvalidParser;
            return false;
        }

        var useAsyncParser = parserKind == ParserKind.Async ||
            (parserKind == ParserKind.Ambiguous &&
             parserType is INamedTypeSymbol parser &&
             IsInstantiableClass(parser));
        parsePlan = new ParsePlan(
            useAsyncParser
                ? ParseKind.CustomAsync
                : ParseKind.Custom,
            valueType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            parserType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
        {
            IsAmbiguous = parserKind == ParserKind.Ambiguous,
        };
        return true;
    }

    private static ParserKind GetParameterParserKind(ITypeSymbol parserType, ITypeSymbol valueType)
    {
        if (parserType is not INamedTypeSymbol { IsStatic: false, IsUnboundGenericType: false } parser)
        {
            return ParserKind.None;
        }

        var isSync = parser.AllInterfaces.Any(
            currentInterface =>
                currentInterface.OriginalDefinition.MetadataName == ParameterParserInterfaceName &&
                currentInterface.OriginalDefinition.ContainingNamespace.ToDisplayString() == "AnyCli.Parameters.Parsing" &&
                currentInterface.TypeArguments.Length == 1 &&
                SymbolEqualityComparer.Default.Equals(currentInterface.TypeArguments[0], valueType));
        var isAsync = parser.AllInterfaces.Any(
            currentInterface =>
                currentInterface.OriginalDefinition.MetadataName == AsyncParameterParserInterfaceName &&
                currentInterface.OriginalDefinition.ContainingNamespace.ToDisplayString() == "AnyCli.Parameters.Parsing" &&
                currentInterface.TypeArguments.Length == 1 &&
                SymbolEqualityComparer.Default.Equals(currentInterface.TypeArguments[0], valueType));

        var kind = (isSync, isAsync) switch
        {
            (true, true) => ParserKind.Ambiguous,
            (true, false) => ParserKind.Sync,
            (false, true) => ParserKind.Async,
            _ => ParserKind.None,
        };

        return kind == ParserKind.Async && !IsInstantiableClass(parser)
            ? ParserKind.None
            : kind;
    }

    private static ParserKind GetEnumParserKind(ITypeSymbol parserType)
    {
        if (parserType is not INamedTypeSymbol parser)
        {
            return ParserKind.None;
        }

        var isSync = parser.AllInterfaces.Any(
            currentInterface =>
                currentInterface.OriginalDefinition.MetadataName == EnumParameterParserInterfaceName &&
                currentInterface.OriginalDefinition.ContainingNamespace.ToDisplayString() == "AnyCli.Parameters.Parsing");
        var isAsync = parser.AllInterfaces.Any(
            currentInterface =>
                currentInterface.OriginalDefinition.MetadataName == AsyncEnumParameterParserInterfaceName &&
                currentInterface.OriginalDefinition.ContainingNamespace.ToDisplayString() == "AnyCli.Parameters.Parsing");

        var kind = (isSync, isAsync) switch
        {
            (true, true) => ParserKind.Ambiguous,
            (true, false) => ParserKind.Sync,
            (false, true) => ParserKind.Async,
            _ => ParserKind.None,
        };

        return kind == ParserKind.Async && !IsInstantiableClass(parser)
            ? ParserKind.None
            : kind;
    }

    private static bool IsInstantiableClass(INamedTypeSymbol parser) =>
        parser.TypeKind == TypeKind.Class &&
        !parser.IsAbstract &&
        !parser.IsStatic;

    private static bool ImplementsGenericInterface(ITypeSymbol type, string metadataName) =>
        type.AllInterfaces.Any(
            currentInterface =>
                currentInterface.OriginalDefinition.MetadataName == metadataName &&
                currentInterface.OriginalDefinition.ContainingNamespace.ToDisplayString() == "System" &&
                currentInterface.TypeArguments.Length == 1 &&
                SymbolEqualityComparer.Default.Equals(currentInterface.TypeArguments[0], type));

    private static RegistrationSet GetParameterParserRegistrations(
        Compilation compilation,
        CancellationToken cancellationToken)
    {
        var parsers = new Dictionary<ITypeSymbol, ITypeSymbol>(SymbolEqualityComparer.Default);
        var diagnostics = new List<DiagnosticModel>();
        ITypeSymbol? enumParser = null;

        foreach (var attribute in compilation.Assembly.GetAttributes())
        {
            cancellationToken.ThrowIfCancellationRequested();

            var attributeClass = attribute.AttributeClass;
            if (attributeClass is null ||
                !attributeClass.IsGenericType ||
                attributeClass.OriginalDefinition.ContainingNamespace.ToDisplayString() != "AnyCli.Parameters.Parsing")
            {
                continue;
            }

            if (attributeClass.OriginalDefinition.MetadataName == EnumParameterParserAttributeName &&
                attributeClass.TypeArguments.Length == 1)
            {
                enumParser = attributeClass.TypeArguments[0];
                continue;
            }

            if (attributeClass.OriginalDefinition.MetadataName != ParameterValueParserAttributeName ||
                attributeClass.TypeArguments.Length != 2)
            {
                continue;
            }

            var valueType = attributeClass.TypeArguments[0];
            var parserType = attributeClass.TypeArguments[1];
            if (parsers.ContainsKey(valueType))
            {
                diagnostics.Add(new DiagnosticModel(
                    DuplicateParameterParserDiagnostic,
                    GetLocation(attribute, cancellationToken),
                    valueType.ToDisplayString()));
            }

            parsers[valueType] = parserType;
        }

        return new RegistrationSet(parsers, enumParser, diagnostics);
    }

    private static DiagnosticModel CreateParsePlanDiagnostic(
        IPropertySymbol property,
        ITypeSymbol argumentType,
        ITypeSymbol valueType,
        ITypeSymbol? parserType,
        ParsePlanFailure failure) =>
        failure switch
        {
            ParsePlanFailure.Unsupported => new DiagnosticModel(
                UnsupportedParameterTypeDiagnostic,
                GetLocation(property),
                property.Name,
                argumentType.ToDisplayString()),
            _ => new DiagnosticModel(
                InvalidParameterParserDiagnostic,
                GetLocation(property),
                property.Name,
                parserType?.ToDisplayString() ?? "<null>",
                valueType.ToDisplayString()),
        };

    private static DiagnosticModel CreateAmbiguousParserDiagnostic(
        IPropertySymbol property,
        ParsePlan parsePlan) =>
        new(
            AmbiguousParameterParserDiagnostic,
            GetLocation(property),
            property.Name,
            parsePlan.ParserTypeFullName ?? "<null>",
            parsePlan.ValueTypeFullName);

    private static void ReportRegistrationDiagnostics(
        SourceProductionContext context,
        RegistrationSet registrations)
    {
        foreach (var diagnostic in registrations.Diagnostics)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                diagnostic.Descriptor,
                diagnostic.Location,
                diagnostic.MessageArgs));
        }
    }
}
