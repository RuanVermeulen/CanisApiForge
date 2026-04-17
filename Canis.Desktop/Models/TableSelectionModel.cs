using CommunityToolkit.Mvvm.ComponentModel;

namespace Canis.Desktop.Models;

public partial class TableSelectionModel : ObservableObject
{
    public string TableName { get; }

    [ObservableProperty]
    private bool _isSearchable;

    [ObservableProperty]
    private bool _isExcluded;

    public TableSelectionModel(string tableName, bool isSearchable, bool isExcluded = false)
    {
        TableName = tableName;
        _isSearchable = isSearchable;
        _isExcluded = isExcluded;
    }
}
