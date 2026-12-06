namespace CGrapher.App.Properties;

/// <summary>Entry in a swatch row.</summary>
public enum PropertiesSwatchKind
{
    /// <summary>The "A" swatch that resets the font colour to automatic.</summary>
    Automatic,

    /// <summary>A palette or custom colour.</summary>
    Color,

    /// <summary>The trailing "+" that opens the custom colour picker.</summary>
    Add,
}
