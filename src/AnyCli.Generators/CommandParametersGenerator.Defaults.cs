// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnyCli.Generators;

public sealed partial class CommandParametersGenerator
{
    private static bool HasPropertyInitializer(IPropertySymbol property)
    {
        for (var current = property; current is not null; current = current.OverriddenProperty)
        {
            if (current.DeclaringSyntaxReferences.Any(reference =>
                    reference.GetSyntax() is PropertyDeclarationSyntax { Initializer: not null }))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryGetDefaultValueProvider(
        IPropertySymbol property,
        AttributeData attribute,
        ITypeSymbol targetType,
        List<DiagnosticModel> diagnostics,
        out string? providerTypeName,
        out DefaultValueProviderKind providerKind)
    {
        providerTypeName = null;
        providerKind = DefaultValueProviderKind.Sync;

        ITypeSymbol? providerType = null;
        foreach (var namedArgument in attribute.NamedArguments)
        {
            if (namedArgument.Key == "DefaultValueProvider" &&
                namedArgument.Value.Value is ITypeSymbol valueProviderType)
            {
                providerType = valueProviderType;
                break;
            }
        }

        if (providerType is null)
        {
            return true;
        }

        var validation = GetDefaultValueProviderValidation(providerType, targetType);
        if (validation == DefaultValueProviderValidation.Ambiguous)
        {
            diagnostics.Add(new DiagnosticModel(
                AmbiguousDefaultValueProviderDiagnostic,
                GetLocation(property),
                property.Name,
                providerType.ToDisplayString(),
                targetType.ToDisplayString()));
            providerTypeName = providerType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            providerKind = DefaultValueProviderKind.Async;
            return true;
        }

        if (validation == DefaultValueProviderValidation.Invalid)
        {
            diagnostics.Add(new DiagnosticModel(
                InvalidDefaultValueProviderDiagnostic,
                GetLocation(property),
                property.Name,
                providerType.ToDisplayString(),
                targetType.ToDisplayString()));
            return false;
        }

        providerTypeName = providerType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        providerKind = validation == DefaultValueProviderValidation.Async
            ? DefaultValueProviderKind.Async
            : DefaultValueProviderKind.Sync;
        return true;
    }

    private static DefaultValueProviderValidation GetDefaultValueProviderValidation(
        ITypeSymbol providerType,
        ITypeSymbol targetType)
    {
        if (providerType is not INamedTypeSymbol
            {
                TypeKind: TypeKind.Class,
                IsAbstract: false,
                IsStatic: false,
                IsUnboundGenericType: false,
            })
        {
            return DefaultValueProviderValidation.Invalid;
        }

        var isSync = ImplementsDefaultValueProvider(
            providerType,
            targetType,
            DefaultValueProviderInterfaceName);
        var isAsync = ImplementsDefaultValueProvider(
            providerType,
            targetType,
            AsyncDefaultValueProviderInterfaceName);

        return (isSync, isAsync) switch
        {
            (true, true) => DefaultValueProviderValidation.Ambiguous,
            (true, false) => DefaultValueProviderValidation.Sync,
            (false, true) => DefaultValueProviderValidation.Async,
            _ => DefaultValueProviderValidation.Invalid,
        };
    }

    private static bool ImplementsDefaultValueProvider(
        ITypeSymbol providerType,
        ITypeSymbol targetType,
        string interfaceName) =>
        providerType.AllInterfaces.Any(
            currentInterface =>
                currentInterface.OriginalDefinition.MetadataName == interfaceName &&
                currentInterface.OriginalDefinition.ContainingNamespace.ToDisplayString() ==
                "AnyCli.Parameters.Binding" &&
                currentInterface.TypeArguments.Length == 1 &&
                SymbolEqualityComparer.Default.Equals(
                    currentInterface.TypeArguments[0],
                    targetType));

    private static bool TryGetDefaultValueFallback(
        IPropertySymbol property,
        Compilation compilation,
        out string? expression)
    {
        expression = null;
        var initializer = GetPropertyInitializer(property);
        if (initializer is null)
        {
            return false;
        }

        var semanticModel = compilation.GetSemanticModel(initializer.SyntaxTree);
        if (TryGetConstantExpression(
                initializer,
                semanticModel,
                property.Type,
                out expression))
        {
            return true;
        }

        var elements = GetCollectionElements(initializer);
        if (elements is null ||
            !TryGetVariadicCollection(property.Type, out var elementType, out _))
        {
            return false;
        }

        var elementExpressions = new List<string>(elements.Count);
        foreach (var element in elements)
        {
            if (!TryGetConstantExpression(
                    element,
                    semanticModel,
                    elementType,
                    out var elementExpression))
            {
                expression = null;
                return false;
            }

            elementExpressions.Add(elementExpression!);
        }

        expression = $"new {GetTypeName(elementType)}[] {{ " +
            string.Join(", ", elementExpressions) + " }";
        return true;
    }

    private static ExpressionSyntax? GetPropertyInitializer(IPropertySymbol property)
    {
        for (var current = property; current is not null; current = current.OverriddenProperty)
        {
            foreach (var reference in current.DeclaringSyntaxReferences)
            {
                if (reference.GetSyntax() is PropertyDeclarationSyntax
                    {
                        Initializer.Value: { } initializer,
                    })
                {
                    return initializer;
                }
            }
        }

        return null;
    }

    private static bool TryGetConstantExpression(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        ITypeSymbol targetType,
        out string? result)
    {
        result = null;
        var constant = semanticModel.GetConstantValue(expression);
        if (!constant.HasValue)
        {
            return false;
        }

        if (constant.Value is null)
        {
            result = "null";
            return true;
        }

        var typeInfo = semanticModel.GetTypeInfo(expression);
        var expressionType = UnwrapNullable(typeInfo.ConvertedType ?? typeInfo.Type ?? targetType);
        if (expressionType.TypeKind == TypeKind.Enum)
        {
            result = $"({GetTypeName(expressionType)})({FormatPrimitiveValue(constant.Value)})";
            return true;
        }

        result = FormatPrimitiveValue(constant.Value);
        return true;
    }

    private static IReadOnlyList<ExpressionSyntax>? GetCollectionElements(
        ExpressionSyntax expression)
    {
        return expression switch
        {
            ArrayCreationExpressionSyntax { Initializer: { } initializer } =>
                [.. initializer.Expressions],
            ImplicitArrayCreationExpressionSyntax { Initializer: { } initializer } =>
                [.. initializer.Expressions],
            CollectionExpressionSyntax collection =>
                GetCollectionExpressionElements(collection),
            _ => null,
        };
    }

    private static IReadOnlyList<ExpressionSyntax>? GetCollectionExpressionElements(
        CollectionExpressionSyntax collection)
    {
        var elements = new List<ExpressionSyntax>(collection.Elements.Count);
        foreach (var element in collection.Elements)
        {
            if (element is not ExpressionElementSyntax expressionElement)
            {
                return null;
            }

            elements.Add(expressionElement.Expression);
        }

        return elements;
    }

    private static string FormatPrimitiveValue(object? value)
    {
        var actual = value;
        if (actual is not null && actual.GetType().IsEnum)
        {
            actual = Convert.ChangeType(
                actual,
                Enum.GetUnderlyingType(actual.GetType()),
                CultureInfo.InvariantCulture);
        }

        return SymbolDisplay.FormatPrimitive(
            actual!,
            quoteStrings: true,
            useHexadecimalNumbers: false)!;
    }
}
