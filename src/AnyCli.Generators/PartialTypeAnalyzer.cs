// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnyCli.Generators;

/// <summary>
/// Validates that types used for generated command parameter and global option bindings are
/// declared <c>partial</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PartialTypeAnalyzer : DiagnosticAnalyzer
{
    private const string BindingNamespace = "AnyCli.Parameters.Binding";
    private const string OptionsNamespace = "AnyCli.Parameters.Options";
    private const string ArgumentAttributeName = "AnyCli.Parameters.Arguments.ArgumentAttribute";
    private const string OptionalArgumentAttributeName = "AnyCli.Parameters.Arguments.OptionalArgumentAttribute";
    private const string VariadicArgumentAttributeName = "AnyCli.Parameters.Arguments.VariadicArgumentAttribute";
    private const string OptionAttributeName = "AnyCli.Parameters.Options.OptionAttribute";
    private const string RequiredOptionAttributeName = "AnyCli.Parameters.Options.RequiredOptionAttribute";
    private const string GlobalOptionsAttributeName = "AnyCli.Parameters.Options.GlobalOptionsAttribute";

    private static readonly DiagnosticDescriptor NestedTypeRequiresPartialContainingTypeDiagnostic = new(
        id: "ANYCLI027",
        title: "Nested parameter type requires partial containing types",
        messageFormat:
            "Parameter type '{0}' is nested inside '{1}', which must be declared partial",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI027"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ParameterTypeMustBePartialDiagnostic = new(
        id: "ANYCLI028",
        title: "Parameter type must be partial",
        messageFormat:
            "Command parameter type '{0}' must be declared partial or implement ICommandParameters<{0}>",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI028"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor GlobalOptionsTypeMustBePartialDiagnostic = new(
        id: "ANYCLI029",
        title: "Global options type must be partial",
        messageFormat:
            "Global options type '{0}' must be declared partial or implement IGlobalOptions<{0}>",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI029"),
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [
            NestedTypeRequiresPartialContainingTypeDiagnostic,
            ParameterTypeMustBePartialDiagnostic,
            GlobalOptionsTypeMustBePartialDiagnostic,
        ];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(compilationContext =>
        {
            var reported = new ConcurrentDictionary<INamedTypeSymbol, byte>(
                SymbolEqualityComparer.Default);
            compilationContext.RegisterSymbolAction(
                symbolContext => AnalyzeNamedType(symbolContext, reported),
                SymbolKind.NamedType);
        });
    }

    private static void AnalyzeNamedType(
        SymbolAnalysisContext context,
        ConcurrentDictionary<INamedTypeSymbol, byte> reported)
    {
        if (context.Symbol is not INamedTypeSymbol type ||
            type.TypeKind != TypeKind.Class ||
            type.IsStatic ||
            type.Arity > 0 ||
            !type.Locations.Any(location => location.IsInSource))
        {
            return;
        }

        var isGlobalOptions = HasAttribute(type, GlobalOptionsAttributeName);
        if (!isGlobalOptions && !NeedsGeneratedParameters(type)) return;

        if (isGlobalOptions)
        {
            if (ImplementsInterface(type, OptionsNamespace, "IGlobalOptions")) return;
        }
        else if (ImplementsInterface(type, BindingNamespace, "ICommandParameters")) return;

        if (!reported.TryAdd(type, 0)) return;

        var location = type.Locations.First(location => location.IsInSource);
        var typeName = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        if (!IsPartial(type))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                isGlobalOptions
                    ? GlobalOptionsTypeMustBePartialDiagnostic
                    : ParameterTypeMustBePartialDiagnostic,
                location,
                typeName));
        }

        for (var containingType = type.ContainingType;
             containingType is not null;
             containingType = containingType.ContainingType)
        {
            if (IsPartial(containingType)) continue;

            context.ReportDiagnostic(Diagnostic.Create(
                NestedTypeRequiresPartialContainingTypeDiagnostic,
                location,
                typeName,
                containingType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
        }
    }

    private static bool NeedsGeneratedParameters(INamedTypeSymbol type) =>
        HasParameterAttributes(type) || InheritsGlobalOptions(type);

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
                        name == RequiredOptionAttributeName) return true;
                }
            }
        }

        return false;
    }

    private static bool InheritsGlobalOptions(INamedTypeSymbol type)
    {
        for (var current = type.BaseType;
             current is not null && current.SpecialType != SpecialType.System_Object;
             current = current.BaseType)
        {
            if (HasAttribute(current, GlobalOptionsAttributeName)) return true;
        }

        return false;
    }

    private static bool HasAttribute(INamedTypeSymbol type, string attributeName) =>
        type.GetAttributes().Any(attribute =>
            attribute.AttributeClass?.ToDisplayString() == attributeName);

    private static bool ImplementsInterface(
        INamedTypeSymbol type,
        string @namespace,
        string interfaceName) =>
        type.AllInterfaces.Any(@interface =>
            @interface.Arity == 1 &&
            @interface.Name == interfaceName &&
            @interface.ContainingNamespace.ToDisplayString() == @namespace &&
            SymbolEqualityComparer.Default.Equals(@interface.TypeArguments[0], type));

    private static bool IsPartial(INamedTypeSymbol type) =>
        type.DeclaringSyntaxReferences.Length > 0 &&
        type.DeclaringSyntaxReferences.All(reference =>
            reference.GetSyntax() is TypeDeclarationSyntax declaration &&
            declaration.Modifiers.Any(SyntaxKind.PartialKeyword));
}
