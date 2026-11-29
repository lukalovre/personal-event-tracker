using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using DynamicData;
using EventTracker.Models;
using EventTracker.Models.Interfaces;
using EventTracker.Repositories;
using LiveChartsCore;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Repositories;
using SkiaSharp;

namespace EventTracker.ViewModels;

public sealed class YearlyChartReport
{
    public YearlyChartReport(string name, string unit, List<ISeries> series, List<Axis> xAxes)
    {
        Name = name;
        Unit = unit;
        Series = series;
        XAxes = xAxes;
    }

    public string Name { get; }
    public string Unit { get; }
    public List<ISeries> Series { get; }
    public List<Axis> XAxes { get; }
}

public class YearlyTrendsViewModel : ViewModelBase, ILoadOnSelection
{
    private const int StartYear = 2010;
    private readonly IDatasource _datasource;
    private readonly List<int> _years;
    private readonly HashSet<string> _showingActualValues = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _showingActualValuesLock = new();
    private bool _hasLoaded;
    private int _reportRefreshVersion;
    private int _chartRefreshVersion;

    public YearlyTrendsViewModel(IDatasource datasource)
    {
        _datasource = datasource;
        _years = Enumerable.Range(StartYear, DateTime.Today.Year - StartYear + 1).ToList();
        Reports = [];
        Settings.Saved += SettingsSaved;
    }

    public async Task LoadOnSelectionAsync()
    {
        if (_hasLoaded)
        {
            return;
        }

        var reports = await Task.Run(BuildReports);
        Reports.Clear();
        Reports.AddRange(reports);
        _hasLoaded = true;
    }

    public ObservableCollection<YearlyChartReport> Reports { get; }

    public async Task RefreshReportsAsync()
    {
        var refreshVersion = ++_reportRefreshVersion;
        var reports = await Task.Run(BuildReports);
        if (refreshVersion != _reportRefreshVersion)
        {
            return;
        }

        Reports.Clear();
        Reports.AddRange(reports);
    }

    private List<YearlyChartReport> BuildReports()
    {
        var categoryReports = new Dictionary<string, YearlyChartReport>(StringComparer.OrdinalIgnoreCase);
        var combinedHours = Enumerable.Repeat(0d, _years.Count).ToList();

        AddReport<Boardgame>(categoryReports, combinedHours);
        AddReport<Book>(categoryReports, combinedHours);
        AddReport<Clip>(categoryReports, combinedHours);
        AddReport<Comic>(categoryReports, combinedHours);
        AddReport<Concert>(categoryReports, combinedHours);
        AddReport<DnD>(categoryReports, combinedHours);
        AddReport<Game>(categoryReports, combinedHours);
        AddReport<Location>(categoryReports, combinedHours);
        AddReport<Magazine>(categoryReports, combinedHours);
        AddReport<Movie>(categoryReports, combinedHours);
        AddReport<Music>(categoryReports, combinedHours);
        AddReport<Painting>(categoryReports, combinedHours);
        AddReport<Pinball>(categoryReports, combinedHours);
        AddReport<Song>(categoryReports, combinedHours);
        AddReport<Standup>(categoryReports, combinedHours);
        AddReport<Theatre>(categoryReports, combinedHours);
        AddReport<TVShow>(categoryReports, combinedHours);
        AddReport<Work>(categoryReports, combinedHours);
        AddReport<Zoo>(categoryReports, combinedHours);
        AddReport<Adventure>(categoryReports, combinedHours);

        var reports = new List<YearlyChartReport>
        {
            CreateReport("All Items", combinedHours, "All")
        };

        foreach (var category in Settings.Instance.YearlyTrends.Categories.Where(category => category.IsVisible))
        {
            if (categoryReports.TryGetValue(category.Name, out var report))
            {
                reports.Add(report);
            }
        }

        return reports;
    }

    private async void SettingsSaved()
    {
        if (_hasLoaded)
        {
            await RefreshReportsAsync();
        }
    }

    public async Task ToggleChartUnitsAsync(string? category)
    {
        if (string.IsNullOrWhiteSpace(category) || category == "All Items")
        {
            return;
        }

        var showActualValues = false;
        lock (_showingActualValuesLock)
        {
            if (!_showingActualValues.Add(category))
            {
                _showingActualValues.Remove(category);
            }

            showActualValues = _showingActualValues.Contains(category);
        }

        var reportIndex = -1;
        for (var index = 0; index < Reports.Count; index++)
        {
            if (string.Equals(Reports[index].Name, category, StringComparison.OrdinalIgnoreCase))
            {
                reportIndex = index;
                break;
            }
        }

        if (reportIndex < 0)
        {
            return;
        }

        var refreshVersion = ++_chartRefreshVersion;
        var report = await Task.Run(() => CreateCategoryReport(category, showActualValues));
        if (refreshVersion == _chartRefreshVersion)
        {
            for (var index = 0; index < Reports.Count; index++)
            {
                if (string.Equals(Reports[index].Name, category, StringComparison.OrdinalIgnoreCase))
                {
                    Reports[index] = report;
                    break;
                }
            }
        }
    }

    private void AddReport<T>(Dictionary<string, YearlyChartReport> categoryReports, List<double> combinedHours) where T : IItem
    {
        var category = Helpers.GetClassName<T>();
        var yearlyHours = GetYearlyHours<T>();

        if (typeof(T) != typeof(Music) && typeof(T) != typeof(Song))
        {
            for (var index = 0; index < yearlyHours.Count; index++)
            {
                combinedHours[index] += yearlyHours[index];
            }
        }

        categoryReports[category] = CreateCategoryReport<T>(yearlyHours);
    }

    private YearlyChartReport CreateCategoryReport(string category, bool showActualValues)
    {
        return category switch
        {
            "Boardgame" => CreateCategoryReport<Boardgame>(showActualValues),
            "Book" => CreateCategoryReport<Book>(showActualValues),
            "Clip" => CreateCategoryReport<Clip>(showActualValues),
            "Comic" => CreateCategoryReport<Comic>(showActualValues),
            "Concert" => CreateCategoryReport<Concert>(showActualValues),
            "DnD" => CreateCategoryReport<DnD>(showActualValues),
            "Game" => CreateCategoryReport<Game>(showActualValues),
            "Location" => CreateCategoryReport<Location>(showActualValues),
            "Magazine" => CreateCategoryReport<Magazine>(showActualValues),
            "Movie" => CreateCategoryReport<Movie>(showActualValues),
            "Music" => CreateCategoryReport<Music>(showActualValues),
            "Painting" => CreateCategoryReport<Painting>(showActualValues),
            "Pinball" => CreateCategoryReport<Pinball>(showActualValues),
            "Song" => CreateCategoryReport<Song>(showActualValues),
            "Standup" => CreateCategoryReport<Standup>(showActualValues),
            "Theatre" => CreateCategoryReport<Theatre>(showActualValues),
            "TVShow" => CreateCategoryReport<TVShow>(showActualValues),
            "Work" => CreateCategoryReport<Work>(showActualValues),
            "Zoo" => CreateCategoryReport<Zoo>(showActualValues),
            "Adventure" => CreateCategoryReport<Adventure>(showActualValues),
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown yearly trends category.")
        };
    }

    private YearlyChartReport CreateCategoryReport<T>(bool showActualValues) where T : IItem
    {
        var category = Helpers.GetClassName<T>();
        var values = showActualValues ? GetYearlyAmounts<T>() : GetYearlyHours<T>();
        var unit = showActualValues ? Settings.Instance.GetItemSettigns<T>().AmountVerb : "hours";
        return CreateReport(category, values, category, unit);
    }

    private YearlyChartReport CreateCategoryReport<T>(List<double> yearlyHours) where T : IItem
    {
        var category = Helpers.GetClassName<T>();
        bool showActualValues;
        lock (_showingActualValuesLock)
        {
            showActualValues = _showingActualValues.Contains(category);
        }
        var values = showActualValues ? GetYearlyAmounts<T>() : yearlyHours;
        var unit = showActualValues ? Settings.Instance.GetItemSettigns<T>().AmountVerb : "hours";
        return CreateReport(category, values, category, unit);
    }

    private List<double> GetYearlyHours<T>() where T : IItem
    {
        var modifier = Settings.Instance.GetItemSettigns<T>().AmountToMinutesModifier;
        var events = _datasource.GetEventList(Helpers.GetClassName<T>());

        return _years
            .Select(year => events
                .Where(item => item.DateEnd.HasValue && item.DateEnd.Value.Year == year)
                .Sum(item => item.Amount * modifier / 60d))
            .ToList();
    }

    private List<double> GetYearlyAmounts<T>() where T : IItem
    {
        var events = _datasource.GetEventList(Helpers.GetClassName<T>());

        return _years
            .Select(year => events
                .Where(item => item.DateEnd.HasValue && item.DateEnd.Value.Year == year)
                .Sum(item => (double)item.Amount))
            .ToList();
    }

    private YearlyChartReport CreateReport(string name, List<double> values, string colorName, string unit = "hours")
    {
        var color = ChartColors.GetColor(colorName);
        var axes = new List<Axis>
        {
            new()
            {
                Labels = _years.Select(year => year.ToString()).ToList(),
                LabelsRotation = 45,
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
                Values = values,
                Name = name,
                Fill = new SolidColorPaint(new SKColor(color.R, color.G, color.B)),
                DataLabelsPosition = DataLabelsPosition.Top,
                DataLabelsFormatter = point => FormatValue(point.Coordinate.PrimaryValue, unit),
                YToolTipLabelFormatter = point => FormatValue(point.Coordinate.PrimaryValue, unit)
            }
        };

        return new YearlyChartReport(name, unit, series, axes);
    }

    private static string FormatValue(double value, string unit)
    {
        return string.Equals(unit, "hours", StringComparison.OrdinalIgnoreCase)
            ? value.ToString("F1")
            : value.ToString("F0");
    }
}
