namespace Kingsland.ParseFx.Text;

/// <summary>
/// Denotes the start position, end position and text of a section of source code.
/// </summary>
public sealed class SourceExtent
{

    #region Constructors

    public SourceExtent(string? text)
        : this(null, null, text)
    {
    }

    public SourceExtent(SourcePosition? startPosition, SourcePosition? endPosition, string? text)
    {
        this.StartPosition = startPosition;
        this.EndPosition = endPosition;
        this.Text = text;
    }

    #endregion

    #region Properties

    [PublicAPI]
    public SourcePosition? StartPosition
    {
        get;
    }

    [PublicAPI]
    public SourcePosition? EndPosition
    {
        get;
    }

    [PublicAPI]
    public string? Text
    {
        get;
    }

    #endregion

    #region Object Overrides

    public override string ToString()
    {
        var start = this.StartPosition;
        var end = this.EndPosition;
        return $"StartPosition=[{start?.Position},{start?.LineNumber},{start?.ColumnNumber}]," +
               $"EndPosition=[{end?.Position},{end?.LineNumber},{end?.ColumnNumber}]," +
               $"Text=\"{this.Text}\"";
    }

    #endregion

}
