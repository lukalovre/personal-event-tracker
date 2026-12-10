using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Reactive;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using DynamicData;
using EventTracker.Models;
using EventTracker.Models.Interfaces;
using EventTracker.Repositories;
using ReactiveUI;
using Repositories;

namespace EventTracker.ViewModels;

public record MemoryGridItem(int ID, string Type, string Title, Event Event, ItemSettings Settings);

public class MemoriesViewModel : ViewModelBase, ILoadOnSelection
{
    private readonly IDatasource _datasource;
    private bool _hasLoaded;
    private bool _excludeMusic = true;
    private int _yearsAgo = 1;
    private int _refreshVersion;
    private EventViewModel? _selectedEventViewModel;
    private Bitmap? _image;

    public MemoriesViewModel(IDatasource datasource)
    {
        _datasource = datasource;
        MoveOlderCommand = ReactiveCommand.Create(MoveOneYearOlder);
        MoveNewerCommand = ReactiveCommand.Create(MoveOneYearNewer);
    }

    public ObservableCollection<MemoryGridItem> OneYearAgoEvents { get; } = [];
    public ObservableCollection<MemoryGridItem> TwoYearsAgoEvents { get; } = [];

    public string OneYearAgoLabel => GetYearAgoLabel(_yearsAgo);
    public string TwoYearsAgoLabel => GetYearAgoLabel(_yearsAgo + 1);
    public bool CanMoveYearsOlder => _yearsAgo < ISOWeek.GetYear(DateTime.Today) - 2;
    public bool CanMoveYearsNewer => _yearsAgo > 0;
    public ReactiveCommand<Unit, Unit> MoveOlderCommand { get; }
    public ReactiveCommand<Unit, Unit> MoveNewerCommand { get; }

    public bool ExcludeMusic
    {
        get => _excludeMusic;
        set
        {
            if (_excludeMusic == value)
            {
                return;
            }

            this.RaiseAndSetIfChanged(ref _excludeMusic, value);
            RefreshMemories();
        }
    }

    public EventViewModel? SelectedEventViewModel
    {
        get => _selectedEventViewModel;
        private set => this.RaiseAndSetIfChanged(ref _selectedEventViewModel, value);
    }

    public Bitmap? Image
    {
        get => _image;
        private set => this.RaiseAndSetIfChanged(ref _image, value);
    }

    public async Task LoadOnSelectionAsync()
    {
        if (_hasLoaded)
        {
            return;
        }

        await RefreshMemoriesAsync();
        _hasLoaded = true;
    }

    private void MoveOneYearOlder()
    {
        _yearsAgo++;
        RaisePeriodLabelsChanged();
        RefreshMemories();
    }

    private void MoveOneYearNewer()
    {
        if (_yearsAgo == 0)
        {
            return;
        }

        _yearsAgo--;
        RaisePeriodLabelsChanged();
        RefreshMemories();
    }

    private void RaisePeriodLabelsChanged()
    {
        this.RaisePropertyChanged(nameof(OneYearAgoLabel));
        this.RaisePropertyChanged(nameof(TwoYearsAgoLabel));
        this.RaisePropertyChanged(nameof(CanMoveYearsOlder));
        this.RaisePropertyChanged(nameof(CanMoveYearsNewer));
    }

    private async void RefreshMemories()
    {
        await RefreshMemoriesAsync();
    }

    private async Task RefreshMemoriesAsync()
    {
        var refreshVersion = ++_refreshVersion;
        Image = null;
        SelectedEventViewModel = null;

        var today = DateTime.Today;
        var currentIsoYear = ISOWeek.GetYear(today);
        var currentWeek = ISOWeek.GetWeekOfYear(today);
        var memories = await Task.Run(() => (
            FirstYear: LoadEvents(currentIsoYear - _yearsAgo, currentWeek),
            SecondYear: LoadEvents(currentIsoYear - _yearsAgo - 1, currentWeek)));

        if (refreshVersion != _refreshVersion)
        {
            return;
        }

        OneYearAgoEvents.Clear();
        OneYearAgoEvents.AddRange(memories.FirstYear);
        TwoYearsAgoEvents.Clear();
        TwoYearsAgoEvents.AddRange(memories.SecondYear);
    }

    public void ShowEventDetails(MemoryGridItem item)
    {
        Image = FileRepository.GetImage(item.Type, item.ID);
        SelectedEventViewModel = new EventViewModel(
            [item.Event],
            item.Settings.PlatformTypes,
            item.Settings);
    }

    private static string GetYearAgoLabel(int yearsAgo)
    {
        var targetYear = ISOWeek.GetYear(DateTime.Today) - yearsAgo;
        var period = yearsAgo == 0
            ? "this year"
            : $"{yearsAgo} {(yearsAgo == 1 ? "year" : "years")} ago";
        return $"{targetYear} ({period})";
    }

    private List<MemoryGridItem> LoadEvents(int isoYear, int week)
    {
        if (week > ISOWeek.GetWeeksInYear(isoYear))
        {
            return [];
        }

        var weekStart = ISOWeek.ToDateTime(isoYear, week, DayOfWeek.Monday);
        var weekEnd = weekStart.AddDays(7);
        var events = new List<MemoryGridItem>();
        events.AddRange(GetEvents<Boardgame>(weekStart, weekEnd));
        events.AddRange(GetEvents<Book>(weekStart, weekEnd));
        events.AddRange(GetEvents<Clip>(weekStart, weekEnd));
        events.AddRange(GetEvents<Comic>(weekStart, weekEnd));
        events.AddRange(GetEvents<Concert>(weekStart, weekEnd));
        events.AddRange(GetEvents<DnD>(weekStart, weekEnd));
        events.AddRange(GetEvents<Game>(weekStart, weekEnd));
        events.AddRange(GetEvents<Location>(weekStart, weekEnd));
        events.AddRange(GetEvents<Magazine>(weekStart, weekEnd));
        events.AddRange(GetEvents<Movie>(weekStart, weekEnd));
        events.AddRange(GetEvents<Music>(weekStart, weekEnd));
        events.AddRange(GetEvents<Painting>(weekStart, weekEnd));
        events.AddRange(GetEvents<Pinball>(weekStart, weekEnd));
        events.AddRange(GetEvents<Song>(weekStart, weekEnd));
        events.AddRange(GetEvents<Standup>(weekStart, weekEnd));
        events.AddRange(GetEvents<Theatre>(weekStart, weekEnd));
        events.AddRange(GetEvents<TVShow>(weekStart, weekEnd));
        events.AddRange(GetEvents<Work>(weekStart, weekEnd));
        events.AddRange(GetEvents<Zoo>(weekStart, weekEnd));
        events.AddRange(GetEvents<Adventure>(weekStart, weekEnd));

        return events.OrderByDescending(item => item.Event.DateEnd).ToList();
    }

    private List<MemoryGridItem> GetEvents<T>(DateTime weekStart, DateTime weekEnd) where T : IItem
    {
        var type = Helpers.GetClassName<T>();
        if (_excludeMusic
            && (type == Helpers.GetClassName<Music>() || type == Helpers.GetClassName<Song>()))
        {
            return [];
        }

        var itemsById = _datasource.GetList<T>(type).ToDictionary(item => item.ID);
        var settings = EventTracker.ViewModels.Settings.Instance.GetItemSettigns<T>();

        return _datasource.GetEventList(type)
            .Where(item => item.DateEnd.HasValue
                && item.DateEnd.Value.Date >= weekStart
                && item.DateEnd.Value.Date < weekEnd)
            .Where(item => itemsById.ContainsKey(item.ItemID))
            .Select(eventItem =>
            {
                var item = itemsById[eventItem.ItemID];
                return new MemoryGridItem(item.ID, type, item.Title, eventItem, settings);
            })
            .ToList();
    }
}
