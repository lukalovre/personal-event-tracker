using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Window = Avalonia.Controls.Window;
using Avalonia.Media.Imaging;
using EventTracker.Models;
using EventTracker.Models.Interfaces;
using EventTracker.Repositories;
using DynamicData;
using LiveChartsCore;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using ReactiveUI;
using Repositories;
using SkiaSharp;

namespace EventTracker.ViewModels;

public partial class PersonEventsViewModel : ViewModelBase, IImagePickerViewModel
{

    private PersonEventGridItem _selectedGridItem = null!;
    private Bitmap? _itemImage;
    private string _comment = string.Empty;
    private int _loadVersion;
    private List<ISeries> _stats = [];
    private List<Axis> _statsXAxes = [];

    public ObservableCollection<PersonEventGridItem> Events { get; set; } = [];

    public List<ISeries> Stats
    {
        get => _stats;
        private set => this.RaiseAndSetIfChanged(ref _stats, value);
    }

    public List<Axis> StatsXAxes
    {
        get => _statsXAxes;
        private set => this.RaiseAndSetIfChanged(ref _statsXAxes, value);
    }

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

    private readonly IDatasource _datasource;

    public PersonEventsViewModel(IDatasource datasource, ObservableCollection<string> platformTypes)
    {
        _datasource = datasource;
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

    private object getclass()
    {
        return typeof(Movie);
    }

    private void SelectedItemChanged()
    {
        Image = null;
        Comment = string.Empty;

        if (SelectedGridItem == null)
        {
            return;
        }

        Image = FileRepository.GetImage(SelectedGridItem.Type, SelectedGridItem.ID);
        Comment = SelectedGridItem.Comment;

    }

    public async Task PickImageAsync(Window window, bool isNewImage = false)
    {
        if (Image is not null || SelectedGridItem is null)
        {
            return;
        }

        Image = await global::Repositories.ImagePicker.PickAndSaveAsync(
            window,
            Paths.GetImagePath(SelectedGridItem.Type, SelectedGridItem.ID));
    }

    private List<PersonEventGridItem> LoadEvents(int id, out Dictionary<int, double> yearlyHours)
    {
        yearlyHours = [];
        var peopleEventGridList = new List<PersonEventGridItem>();
        peopleEventGridList.AddRange(GetEvents<Boardgame>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Book>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Clip>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Comic>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Concert>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<DnD>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Game>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Location>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Magazine>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Movie>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Music>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Painting>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Pinball>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Song>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Standup>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Theatre>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<TVShow>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Work>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Zoo>(id, yearlyHours));
        peopleEventGridList.AddRange(GetEvents<Adventure>(id, yearlyHours));

        return peopleEventGridList.OrderByDescending(o => o.Date).ToList();
    }

    private List<PersonEventGridItem> GetEvents<T>(int id, Dictionary<int, double> yearlyHours) where T : IItem
    {
        var peopleEventGridList = new List<PersonEventGridItem>();

        var type = Helpers.GetClassName<T>();
        var eventList = _datasource.GetEventList(type);
        var itemList = _datasource.GetList<T>(type);
        var amountToMinutesModifier = Settings.Instance.GetItemSettigns<T>().AmountToMinutesModifier;

        foreach (var e in eventList)
        {
            if (string.IsNullOrWhiteSpace(e.People))
            {
                continue;
            }

            var item = itemList.First(o => o.ID == e.ItemID);
            var peopleIDList = e.People.Split(',').Select(o => int.Parse(o));
            var isPersonInvolved = false;

            foreach (var perosnID in peopleIDList)
            {
                if (perosnID != id)
                {
                    continue;
                }

                var gridItem = new PersonEventGridItem(item.ID, type, item.Title, e.DateEnd, e.Comment);
                peopleEventGridList.Add(gridItem);
                isPersonInvolved = true;
            }

            if (isPersonInvolved && e.DateEnd.HasValue)
            {
                var year = e.DateEnd.Value.Year;
                yearlyHours[year] = yearlyHours.GetValueOrDefault(year)
                    + e.Amount * amountToMinutesModifier / 60d;
            }
        }

        return peopleEventGridList;
    }

    private static (List<ISeries> Series, List<Axis> XAxes) BuildStats(Dictionary<int, double> yearlyHours)
    {
        if (yearlyHours.Count == 0)
        {
            return ([], []);
        }

        var years = Enumerable.Range(yearlyHours.Keys.Min(), yearlyHours.Keys.Max() - yearlyHours.Keys.Min() + 1).ToList();
        var color = ChartColors.GetColor("All");
        var xAxes = new List<Axis>
        {
            new()
            {
                Labels = years.Select(year => year.ToString()).ToList(),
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
                Values = years.Select(year => yearlyHours.GetValueOrDefault(year)).ToList(),
                Name = "Hours",
                Fill = new SolidColorPaint(new SKColor(color.R, color.G, color.B)),
                DataLabelsPosition = DataLabelsPosition.Top,
                DataLabelsFormatter = point => point.Coordinate.PrimaryValue.ToString("F1"),
                YToolTipLabelFormatter = point => $"{point.Coordinate.PrimaryValue:F1} hours"
            }
        };

        return (series, xAxes);
    }

    internal async Task LoadDataAsync(int id)
    {
        var loadVersion = Interlocked.Increment(ref _loadVersion);
        var result = await Task.Run(() =>
        {
            var events = LoadEvents(id, out var yearlyHours);
            return (events, Stats: BuildStats(yearlyHours));
        });
        if (loadVersion != _loadVersion)
        {
            return;
        }

        Events.Clear();
        Events.AddRange(result.events);
        Stats = result.Stats.Series;
        StatsXAxes = result.Stats.XAxes;
    }
}
