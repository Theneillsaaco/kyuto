using Qt.Bridge.Models;

namespace Kyuto.App.Models;

/// <summary>A list of rows for QML that is replaced as a whole. Only used on the Qt thread.</summary>
public abstract class RowListModel<TRow> : ListModel<TRow> where TRow : class, new()
{
    private static readonly TRow Empty = new();

    private TRow[] _rows = [];

    public override int ItemCount() => _rows.Length;

    public override TRow Data(int index) => index >= 0 && index < _rows.Length ? _rows[index] : Empty;

    [Qt.Ignore]
    public void Replace(IEnumerable<TRow> rows)
    {
        BeginResetModel();
        try { _rows = [.. rows]; }
        finally { EndResetModel(); }
    }
}
