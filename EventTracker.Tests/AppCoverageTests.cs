using System.Collections;
using EventTracker.Models;
using EventTracker.Models.Interfaces;
using EventTracker.Repositories;
using EventTracker.ViewModels;
using Repositories;

namespace EventTracker.Tests;

public sealed class AppCoverageTests
{
    [Fact]
    public async Task MainWindowInitializesEveryFeatureViewModel()
    {
        var datasource = new FakeDatasource();
        var viewModel = new MainWindowViewModel(datasource);

        await viewModel.InitializeAsync();
        await Task.Delay(10);

        Assert.NotNull(viewModel.MoviesViewModel);
        Assert.NotNull(viewModel.StandupViewModel);
        Assert.NotNull(viewModel.TheatreViewModel);
        Assert.NotNull(viewModel.MusicViewModel);
        Assert.NotNull(viewModel.WorkViewModel);
        Assert.NotNull(viewModel.BooksViewModel);
        Assert.NotNull(viewModel.ComicsViewModel);
        Assert.NotNull(viewModel.GamesViewModel);
        Assert.NotNull(viewModel.TVShowsViewModel);
        Assert.NotNull(viewModel.ClipsViewModel);
        Assert.NotNull(viewModel.SongsViewModel);
        Assert.NotNull(viewModel.ZooViewModel);
        Assert.NotNull(viewModel.MagazinesViewModel);
        Assert.NotNull(viewModel.BoardgamesViewModel);
        Assert.NotNull(viewModel.DnDViewModel);
        Assert.NotNull(viewModel.ClassicalViewModel);
        Assert.NotNull(viewModel.PaintingsViewModel);
        Assert.NotNull(viewModel.PinballViewModel);
        Assert.NotNull(viewModel.PeopleViewModel);
        Assert.NotNull(viewModel.ConcertsViewModel);
        Assert.NotNull(viewModel.LocationsViewModel);
        Assert.NotNull(viewModel.AdventuresViewModel);
        Assert.NotNull(viewModel.TimelineViewModel);
        Assert.NotNull(viewModel.CurrentWeekViewModel);
        Assert.NotNull(viewModel.CurrentMonthViewModel);
        Assert.NotNull(viewModel.CurrentYearViewModel);
        Assert.NotNull(viewModel.MemoriesViewModel);
        Assert.NotNull(viewModel.YearlyTrendsViewModel);
        Assert.NotNull(viewModel.YearlyTrendsSettingsViewModel);
        Assert.NotNull(viewModel.ItemCategoriesSettingsViewModel);
        Assert.NotNull(viewModel.ApiIntegrationsSettingsViewModel);
        Assert.Equal(100, viewModel.LoadingProgress);
        Assert.True(viewModel.LoadingMessage == "Master cache ready." || viewModel.LoadingMessage == "Ready");
    }

    [Fact]
    public async Task GridFilterReloadsThroughDataGridAndReportsCount()
    {
        var dataGrid = new StubDataGrid();
        var filter = new GridFilterViewModel(dataGrid);

        filter.SearchText = "new";

        await Task.Delay(10);
        Assert.Equal(1, dataGrid.ReloadCount);
        Assert.Equal(3, filter.GridCountItems);
    }

    [Fact]
    public void PeopleSelectionLoadsFiltersAndTracksSelectedPeople()
    {
        var datasource = new FakeDatasource();
        datasource.SetItems(
        [
            new Person { ID = 1, FirstName = "Ada", LastName = "Lovelace", Nickname = "Enchantress" },
            new Person { ID = 2, FirstName = "Alan", LastName = "Turing", Nickname = "Cryptanalyst" }
        ]);
        PeopleManager.Initialize(datasource);
        var selection = new PeopleSelectionViewModel();

        selection.LoadData();
        selection.SearchText = "ada";

        Assert.Single(selection.FilteredItems);
        Assert.Equal("Ada Lovelace Enchantress", selection.FilteredItems[0].FullName);

        selection.Items[0].IsSelected = true;
        Assert.Empty(selection.FilteredItems);
        Assert.Single(selection.SelectedPeople);
        Assert.Equal("1", selection.GetPeople());

        selection.SetPeople("2");
        Assert.Equal("2", selection.GetPeople());
        Assert.Single(selection.SelectedPeople);

        selection.RemovePerson.Execute(selection.SelectedPeople[0]).Subscribe();
        Assert.Empty(selection.SelectedPeople);
    }

    [Fact]
    public async Task TimelineLoadsItemsAndOrdersEventsNewestFirst()
    {
        var oldDate = DateTime.Today.AddDays(-2);
        var newDate = DateTime.Today;
        var datasource = new FakeDatasource();
        datasource.SetItems([new Movie { ID = 7, Title = "Arrival" }]);
        datasource.SetEvents("Movie",
        [
            new Event { ID = 1, ItemID = 7, DateEnd = oldDate, Comment = "Old" },
            new Event { ID = 2, ItemID = 7, DateEnd = newDate, Comment = "New" }
        ]);
        var viewModel = new TimelineViewModel(datasource);

        await viewModel.LoadOnSelectionAsync();

        Assert.Equal(2, viewModel.Events.Count);
        Assert.Equal("New", viewModel.Events[0].Comment);
        Assert.Equal("Arrival", viewModel.Events[0].Title);
    }

    [Fact]
    public async Task CurrentWeekLoadsEventsAndTotalsMinutes()
    {
        var datasource = new FakeDatasource();
        var today = DateTime.Today;
        datasource.SetItems([new Book { ID = 3, Title = "Test Book" }]);
        datasource.SetEvents("Book",
        [
            new Event { ID = 1, ItemID = 3, DateEnd = today, Amount = 60, Comment = "Read" }
        ]);
        var viewModel = new CurrentWeekViewModel(datasource);

        await viewModel.LoadOnSelectionAsync();

        Assert.Single(viewModel.Events);
        Assert.True(viewModel.TotalMinutes >= 60);
        Assert.Contains("hours total", viewModel.TotalHoursText);
    }

    [Fact]
    public async Task CurrentMonthFiltersToSelectedPeriod()
    {
        var datasource = new FakeDatasource();
        var selected = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 10);
        datasource.SetItems([new Movie { ID = 4, Title = "Inside" }]);
        datasource.SetEvents("Movie",
        [
            new Event { ID = 1, ItemID = 4, DateEnd = selected, Comment = "Included" },
            new Event { ID = 2, ItemID = 4, DateEnd = selected.AddMonths(-1), Comment = "Excluded" }
        ]);
        var viewModel = new CurrentMonthViewModel(datasource);

        await viewModel.LoadOnSelectionAsync();

        Assert.Single(viewModel.Events);
        Assert.Equal("Included", viewModel.Events[0].Comment);
        Assert.Equal(viewModel.MonthNames[DateTime.Today.Month - 1], viewModel.MonthName);
    }

    [Fact]
    public async Task CurrentYearFiltersToSelectedYear()
    {
        var year = DateTime.Today.Year;
        var datasource = new FakeDatasource();
        datasource.SetItems([new Game { ID = 5, Title = "Chess" }]);
        datasource.SetEvents("Game",
        [
            new Event { ID = 1, ItemID = 5, DateEnd = new DateTime(year, 3, 1), Amount = 30 },
            new Event { ID = 2, ItemID = 5, DateEnd = new DateTime(year - 1, 3, 1), Amount = 30 }
        ]);
        var viewModel = new CurrentYearViewModel(datasource);

        await viewModel.LoadOnSelectionAsync();

        Assert.Single(viewModel.Events);
        Assert.Equal(year.ToString(), viewModel.YearName);
    }

    [Fact]
    public async Task BooksViewGroupsPagesByAuthor()
    {
        var datasource = new FakeDatasource();
        datasource.SetItems(
        [
            new Book { ID = 1, Title = "One", Author = "Author A" },
            new Book { ID = 2, Title = "Two", Author = "Author A" },
            new Book { ID = 3, Title = "Three", Author = "Author B" }
        ]);
        datasource.SetEvents("Book",
        [
            new Event { ID = 1, ItemID = 1, Amount = 100 },
            new Event { ID = 2, ItemID = 2, Amount = 150 },
            new Event { ID = 3, ItemID = 3, Amount = 50 }
        ]);
        var viewModel = new BooksViewModel(datasource, new StubExternal<Book>());

        await viewModel.LoadGridOnSelectionAsync("Authors");

        Assert.Equal(2, viewModel.BookAuthorList.Count);
        Assert.Equal("Author A", viewModel.BookAuthorList[0].Author);
        Assert.Equal(250, viewModel.BookAuthorList[0].Pages);
    }

    [Fact]
    public async Task MoviesViewGroupsMinutesAndDirectors()
    {
        var datasource = new FakeDatasource();
        datasource.SetItems(
        [
            new Movie { ID = 1, Title = "A", Director = "Director A" },
            new Movie { ID = 2, Title = "B", Director = "Director A" }
        ]);
        datasource.SetEvents("Movie",
        [
            new Event { ID = 1, ItemID = 1, Amount = 120 },
            new Event { ID = 2, ItemID = 2, Amount = 90 }
        ]);
        var viewModel = new MoviesViewModel(datasource, new StubExternal<Movie>());

        await viewModel.LoadGridOnSelectionAsync("Directors");

        Assert.Single(viewModel.DirectorGridList);
        Assert.Equal("Director A", viewModel.DirectorGridList[0].Director);
        Assert.Equal(210, viewModel.DirectorGridList[0].Minutes);
    }

    [Fact]
    public void SettingsEditorsConvertDateFiltersAndCategoryNames()
    {
        var settings = new ItemSettingsJson();
        var editor = new ItemCategorySettingsEditor("Book", settings);

        editor.DateTimeFilter = "Earliest date";
        Assert.Equal("min", settings.DateTimeFilter);
        Assert.Equal("Earliest date", editor.DateTimeFilter);

        editor.DateTimeFilter = "Last 24 hours";
        Assert.Equal("-24", settings.DateTimeFilter);
        Assert.Equal("Last 24 hours", editor.DateTimeFilter);

        editor.DateTimeFilter = "No filter";
        Assert.Equal(string.Empty, settings.DateTimeFilter);
        Assert.Equal("No filter", editor.DateTimeFilter);

        var viewModel = new ItemCategoriesSettingsViewModel();
        Assert.NotEmpty(viewModel.Categories);
        Assert.Contains(viewModel.Categories, category => category.Name == "Person");
        Assert.Equal(["No filter", "Earliest date", "Last 24 hours"], viewModel.DateTimeFilterOptions);
    }

    [Fact]
    public void HelpersAndGridRecordsExposeExpectedValues()
    {
        Assert.Equal("Person", Helpers.GetClassName<Person>());
        Assert.Equal("Movie", Helpers.GetClassName<Movie>());

        var person = new PersonGridItem(1, "Ada", "Lovelace", "Enchantress", "12/10/1815", "Active");
        Assert.Equal(1, person.ID);
        Assert.Equal("Ada", person.FirstName);

        var birthday = new BirthdayGridItem(1, "Ada", "Lovelace", "December, 10", 210);
        Assert.Equal(210, birthday.Age);
    }

    private sealed class StubDataGrid : IDataGrid
    {
        public int ReloadCount { get; private set; }

        public Task<int> ReloadDataAsync()
        {
            ReloadCount++;
            return Task.FromResult(3);
        }

        public void SelectFirstItem()
        {
        }

        public Task LoadOnSelectionAsync()
        {
            return Task.CompletedTask;
        }
    }

    private sealed class StubExternal<T> : IExternal<T> where T : IItem
    {
        public Task<T> GetItem(string url)
        {
            return Task.FromResult((T)Activator.CreateInstance(typeof(T))!);
        }
    }

    private sealed class FakeDatasource : IDatasource
    {
        private readonly Dictionary<string, object> _items = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<Event>> _events = new(StringComparer.Ordinal);

        public Task InitializeAsync(IProgress<MasterCacheLoadProgress> progress)
        {
            progress.Report(new MasterCacheLoadProgress("Ready", 0, 0, _items.Count, _events.Values.Sum(list => list.Count)));
            return Task.CompletedTask;
        }

        public void SetItems<T>(IEnumerable<T> items) where T : IItem
        {
            _items[typeof(T).Name] = items.ToList();
        }

        public void SetEvents(string type, IEnumerable<Event> events)
        {
            _events[type] = events.ToList();
        }

        public void Add<T>(T item, Event e) where T : IItem
        {
        }

        public Task AddAsync<T>(T item, Event e) where T : IItem
        {
            return Task.CompletedTask;
        }

        public List<T> GetList<T>(string type) where T : IItem
        {
            if (_items.TryGetValue(type, out var value))
            {
                return ((IEnumerable)value).Cast<T>().ToList();
            }

            return [];
        }

        public List<Event> GetEventList(string type)
        {
            return _events.TryGetValue(type, out var events) ? events.ToList() : [];
        }

        public List<Event> GetEventListConvert<T>() where T : IItem
        {
            return GetEventList(Helpers.GetClassName<T>());
        }

        public void MakeBackup(string path)
        {
        }

        public void Update<T>(T item) where T : IItem
        {
        }

        public Task UpdateAsync<T>(T item) where T : IItem
        {
            return Task.CompletedTask;
        }
    }
}
