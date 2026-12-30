using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace VeluriyamMagicNumber;

internal readonly struct IdTypeMatch
{
    public IdTypeMatch(
        ArgumentSyntax argument,
        int value,
        INamedTypeSymbol idType,
        ImmutableArray<IFieldSymbol> fields)
    {
        Argument = argument;
        Value = value;
        IdType = idType;
        Fields = fields;
    }

    public ArgumentSyntax Argument { get; }

    public int Value { get; }

    public INamedTypeSymbol IdType { get; }

    public ImmutableArray<IFieldSymbol> Fields { get; }
}

internal static class IdTypeAnalysis
{
    public const string AttributeMetadataName = "VeluriyamMagicNumber.MagicNumberAttribute";

    public static bool TryAnalyzeArgument(
        ArgumentSyntax argument,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out IdTypeMatch match)
    {
        match = default;

        if (argument.Parent is not ArgumentListSyntax { Parent: InvocationExpressionSyntax invocation })
        {
            return false;
        }

        if (!TryGetMagicNumber(argument.Expression, semanticModel, cancellationToken, out var value))
        {
            return false;
        }

        if (semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol method)
        {
            return false;
        }

        var argumentIndex = invocation.ArgumentList.Arguments.IndexOf(argument);
        var parameter = FindParameter(method, argument, argumentIndex);
        if (parameter is null || !TryGetIdType(parameter, out var idType))
        {
            return false;
        }

        var fields = FindMatchingFields(idType, value);
        if (fields.IsEmpty)
        {
            return false;
        }

        match = new IdTypeMatch(argument, value, idType, fields);
        return true;
    }

    public static string GetFieldDisplayName(IFieldSymbol field)
    {
        return field.ContainingType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
            + "."
            + EscapeIdentifier(field.Name);
    }

    public static string GetFullyQualifiedFieldAccess(IFieldSymbol field)
    {
        return field.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            + "."
            + EscapeIdentifier(field.Name);
    }

    private static IParameterSymbol? FindParameter(
        IMethodSymbol method,
        ArgumentSyntax argument,
        int argumentIndex)
    {
        var parameters = method.Parameters;
        if (parameters.IsDefaultOrEmpty)
        {
            return null;
        }

        if (argument.NameColon is not null)
        {
            var name = argument.NameColon.Name.Identifier.ValueText;
            foreach (var parameter in parameters)
            {
                if (parameter.Name == name)
                {
                    return parameter;
                }
            }

            return null;
        }

        if (argumentIndex < parameters.Length)
        {
            return parameters[argumentIndex];
        }

        var lastParameter = parameters[parameters.Length - 1];
        return lastParameter.IsParams ? lastParameter : null;
    }

    private static bool TryGetIdType(IParameterSymbol parameter, out INamedTypeSymbol idType)
    {
        foreach (var attribute in parameter.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat)
                != AttributeMetadataName)
            {
                continue;
            }

            if (attribute.ConstructorArguments.Length != 1)
            {
                continue;
            }

            if (attribute.ConstructorArguments[0].Value is INamedTypeSymbol namedType
                && namedType.TypeKind != TypeKind.Error)
            {
                idType = namedType;
                return true;
            }
        }

        idType = null!;
        return false;
    }

    private static bool TryGetMagicNumber(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out int value)
    {
        value = 0;
        expression = UnwrapParentheses(expression);

        var isCandidate = expression is LiteralExpressionSyntax literal
            && literal.IsKind(SyntaxKind.NumericLiteralExpression);

        if (!isCandidate
            && expression is PrefixUnaryExpressionSyntax prefix
            && (prefix.IsKind(SyntaxKind.UnaryMinusExpression) || prefix.IsKind(SyntaxKind.UnaryPlusExpression)))
        {
            isCandidate = UnwrapParentheses(prefix.Operand) is LiteralExpressionSyntax operand
                && operand.IsKind(SyntaxKind.NumericLiteralExpression);
        }

        if (!isCandidate)
        {
            return false;
        }

        var constant = semanticModel.GetConstantValue(expression, cancellationToken);
        if (constant.HasValue && constant.Value is int integer)
        {
            value = integer;
            return true;
        }

        return false;
    }

    private static ImmutableArray<IFieldSymbol> FindMatchingFields(INamedTypeSymbol idType, int value)
    {
        var builder = ImmutableArray.CreateBuilder<IFieldSymbol>();

        for (var current = idType; current is not null; current = current.BaseType)
        {
            foreach (var field in current.GetMembers().OfType<IFieldSymbol>())
            {
                if (!field.IsConst
                    || !field.IsStatic
                    || field.DeclaredAccessibility != Accessibility.Public
                    || !IsSupportedConstantType(field.Type)
                    || field.ConstantValue is null)
                {
                    continue;
                }

                long fieldValue;
                try
                {
                    fieldValue = Convert.ToInt64(field.ConstantValue, CultureInfo.InvariantCulture);
                }
                catch (Exception exception) when (
                    exception is InvalidCastException or FormatException or OverflowException)
                {
                    continue;
                }

                if (fieldValue == value)
                {
                    builder.Add(field);
                }
            }
        }

        return builder.ToImmutable();
    }

    private static bool IsSupportedConstantType(ITypeSymbol type)
    {
        // 这些整数类型的公开常量可隐式转换为 int 参数。uint/long 等类型不在此列。
        return type.SpecialType is SpecialType.System_SByte
            or SpecialType.System_Byte
            or SpecialType.System_Int16
            or SpecialType.System_UInt16
            or SpecialType.System_Int32;
    }

    private static string EscapeIdentifier(string name)
    {
        return SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;
    }

    private static ExpressionSyntax UnwrapParentheses(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression;
    }
}
