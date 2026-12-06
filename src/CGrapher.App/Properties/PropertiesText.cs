using CGrapher.App.Common;
using CGrapher.Core.Model;

namespace CGrapher.App.Properties;

/// <summary>Wording shared by the pane headers and notes.</summary>
public sealed class PropertiesText
{
    public const string Separator = " · ";

    private const string SingleLineSeparator = " ";
    private const string SectionFallbackNameKey = "PropertiesSectionFallbackName";

    private readonly AppStrings strings;

    public PropertiesText(AppStrings strings)
    {
        this.strings = strings;
    }

    /// <summary>The node's label on one line, or its kind name when it has no label.</summary>
    public static string NodeName(DiagramNode node) =>
        string.IsNullOrWhiteSpace(node.Label) ? DiagramNodeKinds.Get(node.Kind).DisplayName : SingleLine(node.Label);

    /// <summary>The section's name on one line, or "Section" when it has none.</summary>
    public string SectionName(DiagramNode section) =>
        string.IsNullOrWhiteSpace(section.Label) ? strings.Get(SectionFallbackNameKey) : SingleLine(section.Label);

    private static string SingleLine(string text) => text.Trim().ReplaceLineEndings(SingleLineSeparator);
}
