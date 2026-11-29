// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AnyCli.Generators;

public sealed partial class CommandParametersGenerator
{
    private static HelpTextModel GetHelpDescription(IPropertySymbol property) =>
        GetHelpText(property, HelpDescriptionAttributeName);

    private static HelpTextModel GetDefaultValueDisplay(IPropertySymbol property) =>
        GetHelpText(property, HelpDefaultValueAttributeName);

    private static HelpTextModel GetHelpText(
        IPropertySymbol property,
        string attributeName)
    {
        for (var current = property; current is not null; current = current.OverriddenProperty)
        {
            foreach (var attribute in current.GetAttributes())
            {
                if (attribute.AttributeClass?.ToDisplayString() != attributeName)
                {
                    continue;
                }

                var helpText = GetHelpText(attribute);
                if (!helpText.IsEmpty)
                {
                    return helpText;
                }
            }
        }

        return new HelpTextModel(null, null);
    }

    private static HelpTextModel GetHelpText(AttributeData attribute)
    {
        string? text = null;
        string? resourceKey = null;

        if (attribute.ConstructorArguments.Length > 0 &&
            attribute.ConstructorArguments[0].Value is string constructorText)
        {
            text = constructorText;
        }

        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Value.Value is not string stringValue)
            {
                continue;
            }

            if (argument.Key == "Text")
            {
                text = stringValue;
            }
            else if (argument.Key == "ResourceKey")
            {
                resourceKey = stringValue;
            }
        }

        if (string.IsNullOrWhiteSpace(resourceKey))
        {
            resourceKey = null;
        }

        return new HelpTextModel(text, resourceKey);
    }

    private static bool ShouldUseDefaultValueDisplay(
        IPropertySymbol property,
        HelpTextModel display,
        bool required,
        bool hasDefaultValue,
        List<DiagnosticModel> diagnostics)
    {
        if (display.IsEmpty)
        {
            return true;
        }

        if (required)
        {
            diagnostics.Add(new DiagnosticModel(
                DefaultValueDisplayOnRequiredParameterDiagnostic,
                GetLocation(property),
                property.Name));
            return false;
        }

        if (!hasDefaultValue)
        {
            diagnostics.Add(new DiagnosticModel(
                DefaultValueDisplayWithoutDefaultDiagnostic,
                GetLocation(property),
                property.Name));
            return false;
        }

        return true;
    }

    private static string GetHelpTextExpression(HelpTextModel helpText) =>
        $"new global::AnyCli.Help.HelpText({FormatNullableLiteral(helpText.Text)}, " +
        $"{FormatNullableLiteral(helpText.ResourceKey)})";

    private static string FormatNullableLiteral(string? value) =>
        value is null ? "null" : SymbolDisplay.FormatLiteral(value, true);
}
