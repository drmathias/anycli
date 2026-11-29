// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnyCli.Generators;

public sealed partial class CommandParametersGenerator
{
    private static bool TryGetContainingTypes(
        INamedTypeSymbol type,
        out IReadOnlyList<ContainingTypeModel> containingTypes,
        out string? nonPartialContainingType)
    {
        var stack = new List<INamedTypeSymbol>();
        var current = type.ContainingType;
        while (current is not null)
        {
            stack.Add(current);
            current = current.ContainingType;
        }

        containingTypes = [];
        nonPartialContainingType = null;
        if (stack.Count == 0) return true;

        stack.Reverse();
        var models = new List<ContainingTypeModel>(stack.Count);
        foreach (var containingType in stack)
        {
            if (!IsPartialType(containingType))
            {
                nonPartialContainingType = containingType.ToDisplayString();
                return false;
            }

            models.Add(new ContainingTypeModel(
                GetAccessibility(containingType.DeclaredAccessibility),
                GetContainingTypeKeyword(containingType),
                containingType.Name,
                containingType.TypeParameters.Length == 0
                    ? string.Empty
                    : "<" + string.Join(
                        ", ",
                        containingType.TypeParameters.Select(parameter => parameter.Name)) + ">"));
        }

        containingTypes = models;
        return true;
    }

    private static bool IsPartialType(INamedTypeSymbol type) =>
        type.DeclaringSyntaxReferences.Length > 0 &&
        type.DeclaringSyntaxReferences.All(reference =>
            reference.GetSyntax() is TypeDeclarationSyntax declaration &&
            declaration.Modifiers.Any(SyntaxKind.PartialKeyword));

    private static string GetContainingTypeKeyword(INamedTypeSymbol type) =>
        type.TypeKind switch
        {
            TypeKind.Interface => "interface",
            TypeKind.Struct => type.IsRecord ? "record struct" : "struct",
            TypeKind.Class => type.IsRecord ? "record" : "class",
            _ => "class",
        };

    private static Location GetLocation(IPropertySymbol property) =>
        property.Locations.FirstOrDefault() ?? Location.None;

    private static string GetTypeName(ITypeSymbol type) =>
        type.WithNullableAnnotation(NullableAnnotation.NotAnnotated)
            .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    private static ITypeSymbol UnwrapNullable(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol named &&
            named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
            named.TypeArguments.Length == 1)
        {
            return named.TypeArguments[0];
        }

        return type;
    }

    private static Location GetLocation(AttributeData attribute, CancellationToken cancellationToken) =>
        attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ?? Location.None;

    private static bool ImplementsParametersInterface(INamedTypeSymbol type) =>
        type.AllInterfaces.Any(
            currentInterface =>
                currentInterface.OriginalDefinition.MetadataName == ParametersInterfaceName &&
                currentInterface.OriginalDefinition.ContainingNamespace.ToDisplayString() == "AnyCli.Parameters.Binding" &&
                currentInterface.TypeArguments.Length == 1 &&
                SymbolEqualityComparer.Default.Equals(currentInterface.TypeArguments[0], type));

    private static bool ImplementsGlobalOptionsInterface(INamedTypeSymbol type) =>
        type.AllInterfaces.Any(
            currentInterface =>
                currentInterface.OriginalDefinition.MetadataName == GlobalOptionsInterfaceName &&
                currentInterface.OriginalDefinition.ContainingNamespace.ToDisplayString() == "AnyCli.Parameters.Options" &&
                currentInterface.TypeArguments.Length == 1 &&
                SymbolEqualityComparer.Default.Equals(currentInterface.TypeArguments[0], type));

    private static bool HasRequiredMembers(INamedTypeSymbol type)
    {
        for (var current = type;
             current is not null && current.SpecialType != SpecialType.System_Object;
             current = current.BaseType)
        {
            if (current.GetMembers().Any(member =>
                    member is IPropertySymbol { IsRequired: true } ||
                    member is IFieldSymbol { IsRequired: true }))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasSetsRequiredMembersAttribute(IMethodSymbol constructor) =>
        constructor.GetAttributes().Any(attribute =>
            attribute.AttributeClass?.ToDisplayString() == SetsRequiredMembersAttributeName);

    private static bool HasGlobalOptionsAttribute(INamedTypeSymbol type) =>
        type.GetAttributes().Any(
            attribute => attribute.AttributeClass?.ToDisplayString() == GlobalOptionsAttributeName);

    private static INamedTypeSymbol? GetGlobalOptionsBase(INamedTypeSymbol type)
    {
        for (var current = type.BaseType;
             current is not null && current.SpecialType != SpecialType.System_Object;
             current = current.BaseType)
        {
            if (HasGlobalOptionsAttribute(current))
            {
                return current;
            }
        }

        return null;
    }

    private static bool HasGeneratedParameterBase(INamedTypeSymbol type)
    {
        for (var current = type.BaseType;
             current is not null && current.SpecialType != SpecialType.System_Object;
             current = current.BaseType)
        {
            if (HasGlobalOptionsAttribute(current) ||
                current.TypeKind != TypeKind.Class ||
                current.IsStatic ||
                current.IsAbstract ||
                current.Arity > 0 ||
                !IsPartialType(current))
            {
                continue;
            }

            if (HasParameterAttributes(current) || GetGlobalOptionsBase(current) is not null)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasGeneratedGlobalOptionsBase(INamedTypeSymbol type)
    {
        for (var current = type.BaseType;
             current is not null && current.SpecialType != SpecialType.System_Object;
             current = current.BaseType)
        {
            if (HasGlobalOptionsAttribute(current) &&
                current.TypeKind == TypeKind.Class &&
                !current.IsStatic &&
                !current.IsAbstract &&
                current.Arity == 0 &&
                IsPartialType(current)) return true;
        }

        return false;
    }

    private static bool HasParameterAttributes(INamedTypeSymbol type)
    {
        for (var current = type;
             current is not null && current.SpecialType != SpecialType.System_Object;
             current = current.BaseType)
        {
            foreach (var property in current.GetMembers().OfType<IPropertySymbol>())
            {
                foreach (var attribute in property.GetAttributes())
                {
                    var name = attribute.AttributeClass?.ToDisplayString();
                    if (name == ArgumentAttributeName ||
                        name == OptionalArgumentAttributeName ||
                        name == VariadicArgumentAttributeName ||
                        name == OptionAttributeName ||
                        name == RequiredOptionAttributeName)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool IsDeclaredInTypeOrBase(
        INamedTypeSymbol baseType,
        INamedTypeSymbol containingType)
    {
        for (var current = baseType;
             current is not null && current.SpecialType != SpecialType.System_Object;
             current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, containingType))
            {
                return true;
            }
        }

        return false;
    }

    private static string GetAccessibility(Accessibility accessibility) =>
        accessibility switch
        {
            Accessibility.Public => "public",
            Accessibility.Private => "private",
            Accessibility.Protected => "protected",
            Accessibility.ProtectedOrInternal => "protected internal",
            Accessibility.ProtectedAndInternal => "private protected",
            _ => "internal",
        };
}
