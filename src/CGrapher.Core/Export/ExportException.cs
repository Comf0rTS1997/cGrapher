namespace CGrapher.Core.Export;

/// <summary>Thrown when export settings are invalid or there is nothing to export; the message says what to change.</summary>
public sealed class ExportException : Exception
{
    public ExportException(string message)
        : base(message)
    {
        Problems = [message];
        Details = [new ExportProblemOther(message)];
    }

    public ExportException(string message, Exception innerException)
        : base(message, innerException)
    {
        Problems = [message];
        Details = [new ExportProblemOther(message)];
    }

    public ExportException(IReadOnlyList<string> problems)
        : base(Describe(problems))
    {
        Problems = problems;
        Details = problems.Select(problem => new ExportProblemOther(problem)).ToArray();
    }

    public ExportException(ExportProblem problem)
        : this([problem])
    {
    }

    public ExportException(IReadOnlyList<ExportProblem> problems)
        : base(Describe(MessagesOf(problems)))
    {
        Problems = Array.AsReadOnly(MessagesOf(problems));
        Details = Array.AsReadOnly(problems.ToArray());
    }

    /// <summary>Each problem as its own English sentence, for logs and as a fallback wording.</summary>
    public IReadOnlyList<string> Problems { get; }

    /// <summary>Each problem with its kind and typed details, in the order of <see cref="Problems"/>, for localised wording.</summary>
    public IReadOnlyList<ExportProblem> Details { get; }

    private static string[] MessagesOf(IReadOnlyList<ExportProblem> problems)
    {
        ArgumentNullException.ThrowIfNull(problems);
        return problems.Select(problem => problem.Message).ToArray();
    }

    private static string Describe(IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(problems);
        if (problems.Count == 0)
        {
            throw new ArgumentException("At least one problem is required.", nameof(problems));
        }

        return problems.Count == 1 ? problems[0] : "The export settings are not valid: " + string.Join(" ", problems);
    }
}
