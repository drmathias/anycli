// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Text;

using Microsoft.CodeAnalysis;

namespace AnyCli.Generators;

public sealed partial class CommandParametersGenerator
{
    private static (IReadOnlyList<string> Values, bool IsExhaustive) GetHintValues(
        IPropertySymbol property,
        ITypeSymbol valueType)
    {
        for (var current = property; current is not null; current = current.OverriddenProperty)
        {
            foreach (var attribute in current.GetAttributes())
            {
                if (attribute.AttributeClass?.ToDisplayString() == HintValuesAttributeName)
                {
                    return GetAttributeHintValues(attribute);
                }
            }
        }

        return GetEnumHintValues(valueType);
    }

    private static (IReadOnlyList<string> Values, bool IsExhaustive) GetAttributeHintValues(
        AttributeData attribute)
    {
        var values = new List<string>();
        if (attribute.ConstructorArguments.Length > 0)
        {
            var argument = attribute.ConstructorArguments[0];
            if (argument.Kind == TypedConstantKind.Array)
            {
                foreach (var value in argument.Values)
                {
                    if (value.Value is string stringValue)
                    {
                        values.Add(stringValue);
                    }
                }
            }
            else if (argument.Value is string stringValue)
            {
                values.Add(stringValue);
            }
        }

        var isExhaustive = false;
        foreach (var namedArgument in attribute.NamedArguments)
        {
            if (namedArgument.Key == "IsExhaustive" &&
                namedArgument.Value.Value is bool boolValue)
            {
                isExhaustive = boolValue;
            }
        }

        return (values, isExhaustive);
    }

    private static (IReadOnlyList<string> Values, bool IsExhaustive) GetEnumHintValues(
        ITypeSymbol valueType)
    {
        if (valueType.TypeKind != TypeKind.Enum)
        {
            return ([], false);
        }

        var values = new List<string>();
        foreach (var member in valueType.GetMembers().OfType<IFieldSymbol>())
        {
            if (!member.IsConst || !member.IsStatic || !member.HasConstantValue)
            {
                continue;
            }

            values.Add(ToEnumValueKebabCase(member.Name));
        }

        return (values, true);
    }

    private static string ToEnumValueKebabCase(string value)
    {
        if (value.Length == 0) return value;

        var builder = new StringBuilder(value.Length + 4);
        for (var index = 0; index < value.Length; index++)
        {
            var current = value[index];
            if (index == 0)
            {
                builder.Append(char.ToLowerInvariant(current));
                continue;
            }

            if (!char.IsUpper(current))
            {
                builder.Append(current);
                continue;
            }

            var previous = value[index - 1];
            var nextIsLower = index + 1 < value.Length && char.IsLower(value[index + 1]);
            if (char.IsLower(previous) ||
                char.IsDigit(previous) ||
                (char.IsUpper(previous) && nextIsLower))
            {
                builder.Append('-');
            }

            builder.Append(char.ToLowerInvariant(current));
        }

        return builder.ToString();
    }
}
