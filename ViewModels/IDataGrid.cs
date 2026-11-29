using System.Threading.Tasks;

namespace EventTracker.ViewModels;

public interface IDataGrid : ILoadOnSelection
{
    public Task<int> ReloadDataAsync();
    public void SelectFirstItem();
}

public interface ILoadOnSelection
{
    public Task LoadOnSelectionAsync();
}

public interface ILoadGridOnSelection
{
    public Task LoadGridOnSelectionAsync(string? tabHeader);
    public Task LoadDefaultGridOnSelectionAsync();
}