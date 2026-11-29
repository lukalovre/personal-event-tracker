using System;
using System.Reactive;
using System.Reactive.Linq;
using ReactiveUI;

namespace EventTracker.ViewModels;

public class GridFilterViewModel : ViewModelBase
{
    public GridFilterViewModel(IDataGrid dataGrid)
    {
        _dataGrid = dataGrid;
        Search = ReactiveCommand.Create(SearchAction);
        Reload = ReactiveCommand.CreateFromTask(_dataGrid.ReloadDataAsync);
        Reload.Subscribe(count => GridCountItems = count);
        Reload.ThrownExceptions.Subscribe(exception => ReloadError = exception.Message);
        Reload.IsExecuting.Subscribe(isExecuting => IsReloading = isExecuting);
    }

    private IDataGrid _dataGrid;

    public ReactiveCommand<Unit, Unit> Search { get; }
    public ReactiveCommand<Unit, int> Reload { get; }
    private int _gridCountItems;

    public bool ShowYearFilter { get; set; } = true;

    private string _reloadError = string.Empty;
    private bool _isReloading;

    public string ReloadError
    {
        get => _reloadError;
        private set => this.RaiseAndSetIfChanged(ref _reloadError, value);
    }

    public bool IsReloading
    {
        get => _isReloading;
        private set => this.RaiseAndSetIfChanged(ref _isReloading, value);
    }

    public int GridCountItems
    {
        get => _gridCountItems;
        set => this.RaiseAndSetIfChanged(ref _gridCountItems, value);
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            var searchText = value ?? string.Empty;
            if (_searchText == searchText)
            {
                return;
            }

            this.RaiseAndSetIfChanged(ref _searchText, searchText);
            ReloadGrid();
        }
    }

    private int _yearFilter = DateTime.Now.Year;
    private string _searchText = string.Empty;
    private bool _isYearFilterEnabled = true;

    public bool IsYearFilterEnabled
    {
        get => _isYearFilterEnabled;
        set
        {
            this.RaiseAndSetIfChanged(ref _isYearFilterEnabled, value);
            ReloadGrid();
        }
    }

    public int YearFilter
    {
        get => _yearFilter;
        set
        {
            this.RaiseAndSetIfChanged(ref _yearFilter, value);
            YearFilterChanged();
        }
    }

    private void YearFilterChanged()
    {
        ReloadGrid();
    }

    private void SearchAction()
    {
        SearchText = SearchText?.Trim() ?? string.Empty;
    }

    private void ReloadAction()
    {
        SearchText = string.Empty;
        ReloadGrid();
    }

    private void ReloadGrid()
    {
        ReloadError = string.Empty;
        Reload.Execute().Subscribe();
    }
}