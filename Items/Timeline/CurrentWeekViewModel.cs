using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using DynamicData;
using EventTracker.Models;
using EventTracker.Models.Interfaces;
using EventTracker.Repositories;
using LiveChartsCore;
using LiveChartsCore.Kernel;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using ReactiveUI;
using Repositories;
using SkiaSharp;

namespace EventTracker.ViewModels;

public class CurrentWeekViewModel : ViewModelBase, ILoadOnSelection
{
    private readonly IDatasource _datasource;
    private bool _hasLoaded;
    private PersonEventGridItem _selectedGridItem = null!;
    private Bitmap? _itemImage;
    private string _comment = string.Empty;
    private string _weekName = string.Empty;
    private string _totalHoursText = string.Empty;
    private string? _selectedCategory;
    private bool _excludeMusic = true;
    private List<ISeries> _amountByType = [];
    private List<ISeries> _yearProgress = [];
    private List<Axis> _yearProgressXAxes = [];
    private int _selectedWeek = ISOWeek.GetWeekOfYear(DateTime.Today);
    private int _refreshVersion;

    public CurrentWeekViewModel(IDatasource datasource)
    {
        _datasource = datasource;
    }

    public async Task LoadOnSelectionAsync()
    {
        if (_hasLoaded)
        {
            return;
        }

        await RefreshReportAsync();
        _hasLoaded = true;
    }

    public ObservableCollection<PersonEventGridItem> Events { get; } = [];

    public List<ISeries> AmountByType
    {
        get => _amountByType;
        private set => this.RaiseAndSetIfChanged(ref _amountByType, value);
    }

    public List<ISeries> YearProgress
    {
        get => _yearProgress;
        private set => this.RaiseAndSetIfChanged(ref _yearProgress, value);
    }

    public List<Axis> YearProgressXAxes
    {
        get => _yearProgressXAxes;
        private set => this.RaiseAndSetIfChanged(ref _yearProgressXAxes, value);
    }

    public string WeekName
    {
        get => _weekName;
        private set => this.RaiseAndSetIfChanged(ref _weekName, value);
    }

    public int SelectedWeek
    {
        get => _selectedWeek;
        set
        {
            if (_selectedWeek == value)
            {
                return;
            }

            this.RaiseAndSetIfChanged(ref _selectedWeek, value);
            RefreshReport();
        }
    }

    public int MinimumWeek => 1;
    public int MaximumWeek => ISOWeek.GetWeeksInYear(CurrentWeekYear);

    public string TotalHoursText
    {
        get => _totalHoursText;
        private set => this.RaiseAndSetIfChanged(ref _totalHoursText, value);
    }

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
            if (value
                && (string.Equals(_selectedCategory, Helpers.GetClassName<Music>(), StringComparison.OrdinalIgnoreCase)
                    || string.Equals(_selectedCategory, Helpers.GetClassName<Song>(), StringComparison.OrdinalIgnoreCase)))
            {
                _selectedCategory = null;
            }

            RefreshReport();
        }
    }

    public int TotalMinutes { get; private set; }
    public string? SelectedCategory => _selectedCategory;

    public Bitmap? Image
    {
        get => _itemImage;
        private set => this.RaiseAndSetIfChanged(ref _itemImage, value);
    }

    public string Comment
    {
        get => _comment;
        private set => this.RaiseAndSetIfChanged(ref _comment, value);
    }

    public PersonEventGridItem SelectedGridItem
    {
        get => _selectedGridItem;
        set
        {
            _selectedGridItem = value;
            SelectedItemChanged();
        }
    }

    private void SelectedItemChanged()
    {
        Image = null;
        Comment = string.Empty;

        if (SelectedGridItem is null)
        {
            return;
        }

        Image = FileRepository.GetImage(SelectedGridItem.Type, SelectedGridItem.ID);
        Comment = SelectedGridItem.Comment;
    }

    private async void RefreshReport()
    {
        await RefreshReportAsync();
    }

    private async Task RefreshReportAsync()
    {
        var refreshVersion = ++_refreshVersion;
        SelectedGridItem = null!;

        var report = await Task.Run(() =>
        {
            var events = LoadEvents(out var totalMinutes);
            return (events, totalMinutes, Series: BuildPieSeries(), YearProgress: BuildYearProgressSeries());
        });

        if (refreshVersion != _refreshVersion)
        {
            return;
        }

        Events.Clear();
        Events.AddRange(report.events);
        TotalMinutes = report.totalMinutes;
        AmountByType = report.Series;
        YearProgress = report.YearProgress.Series;
        YearProgressXAxes = report.YearProgress.Axes;
        WeekName = $"Week {SelectedWeek}: {WeekStart:MMMM d} - {WeekEnd:MMMM d, yyyy}";
        TotalHoursText = $"{TotalMinutes / 60d:F1} hours total";
    }

    public void ToggleCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return;
        }

        _selectedCategory = string.Equals(_selectedCategory, category, StringComparison.OrdinalIgnoreCase)
            ? null
            : category;
        RefreshReport();
    }

    private int CurrentWeekYear => ISOWeek.GetYear(DateTime.Today);
    private DateTime WeekStart => ISOWeek.ToDateTime(CurrentWeekYear, SelectedWeek, DayOfWeek.Monday);
    private DateTime WeekEnd => WeekStart.AddDays(6);

    private bool IsInCurrentWeek(DateTime? date)
    {
        return date.HasValue
            && date.Value.Date >= WeekStart
            && date.Value.Date <= WeekEnd;
    }

    private List<PersonEventGridItem> LoadEvents(out int totalMinutes)
    {
        totalMinutes = 0;
        var events = new List<PersonEventGridItem>();
        events.AddRange(GetEvents<Boardgame>(ref totalMinutes));
        events.AddRange(GetEvents<Book>(ref totalMinutes));
        events.AddRange(GetEvents<Clip>(ref totalMinutes));
        events.AddRange(GetEvents<Comic>(ref totalMinutes));
        events.AddRange(GetEvents<Concert>(ref totalMinutes));
        events.AddRange(GetEvents<DnD>(ref totalMinutes));
        events.AddRange(GetEvents<Game>(ref totalMinutes));
        events.AddRange(GetEvents<Location>(ref totalMinutes));
        events.AddRange(GetEvents<Magazine>(ref totalMinutes));
        events.AddRange(GetEvents<Movie>(ref totalMinutes));
        events.AddRange(GetEvents<Music>(ref totalMinutes));
        events.AddRange(GetEvents<Painting>(ref totalMinutes));
        events.AddRange(GetEvents<Pinball>(ref totalMinutes));
        events.AddRange(GetEvents<Song>(ref totalMinutes));
        events.AddRange(GetEvents<Standup>(ref totalMinutes));
        events.AddRange(GetEvents<Theatre>(ref totalMinutes));
        events.AddRange(GetEvents<TVShow>(ref totalMinutes));
        events.AddRange(GetEvents<Work>(ref totalMinutes));
        events.AddRange(GetEvents<Zoo>(ref totalMinutes));
        events.AddRange(GetEvents<Adventure>(ref totalMinutes));

        return events.OrderByDescending(item => item.Date).ToList();
    }

    private List<PersonEventGridItem> GetEvents<T>(ref int totalMinutes) where T : IItem
    {
        var type = Helpers.GetClassName<T>();
        if (ExcludeMusic && (type == Helpers.GetClassName<Music>() || type == Helpers.GetClassName<Song>()))
        {
            return [];
        }

        if (_selectedCategory is not null && !string.Equals(_selectedCategory, type, StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }

        var itemList = _datasource.GetList<T>(type);
        var itemsById = itemList.ToDictionary(item => item.ID);
        var eventList = _datasource.GetEventList(type)
            .Where(item => IsInCurrentWeek(item.DateEnd))
            .ToList();

        foreach (var eventItem in eventList)
        {
            var minutes = (int)Math.Round(eventItem.Amount * Settings.Instance.GetItemSettigns<T>().AmountToMinutesModifier);
            totalMinutes += minutes;
        }

        var result = new List<PersonEventGridItem>();
        foreach (var eventItem in eventList)
        {
            if (itemsById.TryGetValue(eventItem.ItemID, out var item))
            {
                result.Add(new PersonEventGridItem(item.ID, type, item.Title, eventItem.DateEnd, eventItem.Comment));
            }
        }

        return result;
    }

    private List<ISeries> BuildPieSeries()
    {
        var series = new List<ISeries>();
        var groupedMinutes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        AddMinutes<Boardgame>(groupedMinutes);
        AddMinutes<Book>(groupedMinutes);
        AddMinutes<Clip>(groupedMinutes);
        AddMinutes<Comic>(groupedMinutes);
        AddMinutes<Concert>(groupedMinutes);
        AddMinutes<DnD>(groupedMinutes);
        AddMinutes<Game>(groupedMinutes);
        AddMinutes<Location>(groupedMinutes);
        AddMinutes<Magazine>(groupedMinutes);
        AddMinutes<Movie>(groupedMinutes);
        AddMinutes<Music>(groupedMinutes);
        AddMinutes<Painting>(groupedMinutes);
        AddMinutes<Pinball>(groupedMinutes);
        AddMinutes<Song>(groupedMinutes);
        AddMinutes<Standup>(groupedMinutes);
        AddMinutes<Theatre>(groupedMinutes);
        AddMinutes<TVShow>(groupedMinutes);
        AddMinutes<Work>(groupedMinutes);
        AddMinutes<Zoo>(groupedMinutes);
        AddMinutes<Adventure>(groupedMinutes);

        foreach (var entry in groupedMinutes.Where(entry => entry.Value > 0).OrderByDescending(entry => entry.Value))
        {
            var color = ChartColors.GetColor(entry.Key);
            series.Add(new PieSeries<double>
            {
                Values = [Math.Round(entry.Value / 60d, 1)],
                Name = entry.Key,
                Fill = new SolidColorPaint(new SKColor(color.R, color.G, color.B))
            });
        }

        return series;
    }

    private void AddMinutes<T>(Dictionary<string, int> groupedMinutes) where T : IItem
    {
        var type = Helpers.GetClassName<T>();
        if (ExcludeMusic && (type == Helpers.GetClassName<Music>() || type == Helpers.GetClassName<Song>()))
        {
            return;
        }

        if (_selectedCategory is not null && !string.Equals(_selectedCategory, type, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var modifier = Settings.Instance.GetItemSettigns<T>().AmountToMinutesModifier;
        var minutes = _datasource.GetEventList(type)
            .Where(item => IsInCurrentWeek(item.DateEnd))
            .Sum(item => (int)Math.Round(item.Amount * modifier));

        groupedMinutes[type] = minutes;
    }

    private (List<ISeries> Series, List<Axis> Axes) BuildYearProgressSeries()
    {
        var weeksInYear = ISOWeek.GetWeeksInYear(CurrentWeekYear);
        var weeklyMinutes = new double[weeksInYear];

        AddWeeklyMinutes<Boardgame>(weeklyMinutes);
        AddWeeklyMinutes<Book>(weeklyMinutes);
        AddWeeklyMinutes<Clip>(weeklyMinutes);
        AddWeeklyMinutes<Comic>(weeklyMinutes);
        AddWeeklyMinutes<Concert>(weeklyMinutes);
        AddWeeklyMinutes<DnD>(weeklyMinutes);
        AddWeeklyMinutes<Game>(weeklyMinutes);
        AddWeeklyMinutes<Location>(weeklyMinutes);
        AddWeeklyMinutes<Magazine>(weeklyMinutes);
        AddWeeklyMinutes<Movie>(weeklyMinutes);
        AddWeeklyMinutes<Music>(weeklyMinutes);
        AddWeeklyMinutes<Painting>(weeklyMinutes);
        AddWeeklyMinutes<Pinball>(weeklyMinutes);
        AddWeeklyMinutes<Song>(weeklyMinutes);
        AddWeeklyMinutes<Standup>(weeklyMinutes);
        AddWeeklyMinutes<Theatre>(weeklyMinutes);
        AddWeeklyMinutes<TVShow>(weeklyMinutes);
        AddWeeklyMinutes<Work>(weeklyMinutes);
        AddWeeklyMinutes<Zoo>(weeklyMinutes);
        AddWeeklyMinutes<Adventure>(weeklyMinutes);

        var labels = Enumerable.Range(1, weeksInYear)
            .Select(week => week.ToString())
            .ToList();
        var color = ChartColors.GetColor(_selectedCategory ?? "Year progress");
        var axes = new List<Axis>
        {
            new()
            {
                Labels = labels,
                SeparatorsPaint = new SolidColorPaint(new SKColor(200, 200, 200)),
                SeparatorsAtCenter = false,
                TicksPaint = new SolidColorPaint(new SKColor(35, 35, 35)),
                TicksAtCenter = true
            }
        };
        var series = new List<ISeries>
        {
            new ColumnSeries<double>
            {
                Name = _selectedCategory ?? "All Items",
                Values = weeklyMinutes.Select(minutes => Math.Round(minutes / 60d, 1)).ToList(),
                Fill = new SolidColorPaint(new SKColor(color.R, color.G, color.B)),
                DataLabelsPosition = LiveChartsCore.Measure.DataLabelsPosition.Top,
                DataLabelsFormatter = point => point.Coordinate.PrimaryValue.ToString("F1")
            }
        };

        return (series, axes);
    }

    private void AddWeeklyMinutes<T>(double[] weeklyMinutes) where T : IItem
    {
        var type = Helpers.GetClassName<T>();
        if ((ExcludeMusic && (type == Helpers.GetClassName<Music>() || type == Helpers.GetClassName<Song>()))
            || (_selectedCategory is not null && !string.Equals(_selectedCategory, type, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var modifier = Settings.Instance.GetItemSettigns<T>().AmountToMinutesModifier;
        foreach (var eventItem in _datasource.GetEventList(type).Where(item =>
                     item.DateEnd.HasValue && ISOWeek.GetYear(item.DateEnd.Value) == CurrentWeekYear))
        {
            var week = ISOWeek.GetWeekOfYear(eventItem.DateEnd!.Value);
            weeklyMinutes[week - 1] += Math.Round(eventItem.Amount * modifier);
        }
    }
}
