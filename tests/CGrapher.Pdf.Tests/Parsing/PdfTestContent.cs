namespace CGrapher.Pdf.Tests.Parsing;

/// <summary>Splits a content stream into operations and checks that q/Q and BT/ET nest properly.</summary>
internal static class PdfTestContent
{
    public static IReadOnlyList<PdfTestOperation> Parse(byte[] content)
    {
        var lexer = new PdfTestLexer(content, 0);
        var operations = new List<PdfTestOperation>();
        var operands = new List<object?>();
        while (!lexer.AtEnd)
        {
            var value = lexer.ReadValue();
            if (value is PdfTestKeyword keyword)
            {
                operations.Add(new PdfTestOperation(keyword.Value, operands));
                operands = [];
                continue;
            }

            operands.Add(value);
        }

        if (operands.Count > 0)
        {
            throw new PdfTestValidationException("The content stream ends with operands but no operator.");
        }

        CheckNesting(operations);
        return operations;
    }

    /// <summary>Operators in order, for compact assertions.</summary>
    public static IReadOnlyList<string> Operators(this IReadOnlyList<PdfTestOperation> operations) => operations.Select(operation => operation.Operator).ToList();

    private static void CheckNesting(IReadOnlyList<PdfTestOperation> operations)
    {
        var depth = 0;
        var inText = false;
        foreach (var operation in operations)
        {
            switch (operation.Operator)
            {
                case "q":
                    depth++;
                    break;
                case "Q":
                    depth--;
                    if (depth < 0)
                    {
                        throw new PdfTestValidationException("Q without a matching q.");
                    }

                    break;
                case "BT":
                    inText = !inText ? true : throw new PdfTestValidationException("BT inside a text object.");
                    break;
                case "ET":
                    inText = inText ? false : throw new PdfTestValidationException("ET without BT.");
                    break;
            }
        }

        if (depth != 0 || inText)
        {
            throw new PdfTestValidationException($"The content stream leaves {depth} q open or a text object unclosed.");
        }
    }
}
