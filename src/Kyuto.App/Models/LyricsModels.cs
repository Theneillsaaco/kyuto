namespace Kyuto.App.Models;

/// <summary>One line in the lyrics panel. Start is in seconds, -1 for plain lyrics.</summary>
public class LyricRow
{
    public string Text { get; set; } = "";

    public double Start { get; set; } = -1;

    /// <summary>Romaji and/or translation shown under the line.</summary>
    public string Sub { get; set; } = "";
}

public class LyricsListModel : RowListModel<LyricRow>;
