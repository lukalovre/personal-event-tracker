using EventTracker.Models;
using EventTracker.Models.Interfaces;
using EventTracker.ViewModels;
using Repositories;

namespace EventTracker.Tests;

public sealed class PeopleViewModelTests
{
    [Fact]
    public async Task LoadBirthdays_ReturnsUpcomingBirthdaysSortedByMonthAndDay()
    {
        var today = DateTime.Today;
        var datasource = new FakeDatasource(
        [
            new Person
            {
                ID = 1,
                FirstName = "Later",
                Birthday = today.AddMonths(2).ToString("MM/dd/yyyy")
            },
            new Person
            {
                ID = 2,
                FirstName = "Soon",
                Birthday = today.AddDays(1).ToString("MM/dd/yyyy")
            },
            new Person
            {
                ID = 3,
                FirstName = "Past",
                Birthday = today.AddDays(-1).ToString("MM/dd/yyyy")
            }
        ]);
        var viewModel = CreateViewModel(datasource);

        await viewModel.LoadGridOnSelectionAsync("Birthdays");

        Assert.Equal(["Soon", "Later"], viewModel.BirthdaysGrid.Select(item => item.FirstName));
        Assert.All(viewModel.BirthdaysGrid, item => Assert.NotNull(item.Birthday));
    }

    [Fact]
    public async Task LoadAll_FiltersPeopleByFirstLastOrNickname()
    {
        var datasource = new FakeDatasource(
        [
            new Person { ID = 1, FirstName = "Anna", LastName = "Smith", Nickname = "Annie" },
            new Person { ID = 2, FirstName = "Bob", LastName = "Johnson", Nickname = "Bobby" },
            new Person { ID = 3, FirstName = "Carol", LastName = "Annsworth", Nickname = "Caz" }
        ]);
        var viewModel = CreateViewModel(datasource);
        await viewModel.LoadGridOnSelectionAsync("All");
        viewModel.GridFilterViewModel.SearchText = "bobby";

        Assert.Equal([2], viewModel.PeopleGrid.Select(item => item.ID));
    }

    [Fact]
    public async Task LoadMissingActiveAndAddressTabs_FilterCollections()
    {
        var datasource = new FakeDatasource(
        [
            new Person { ID = 1, FirstName = "One", Birthday = "", Tags = "Active, Friend", Address = "1 Main Street" },
            new Person { ID = 2, FirstName = "Two", Birthday = "01/20/1990", Tags = "Friend", Address = "" },
            new Person { ID = 3, FirstName = "Three", Birthday = "", Tags = "active", Address = "3 Main Street" }
        ]);
        var viewModel = CreateViewModel(datasource);

        await viewModel.LoadGridOnSelectionAsync("Missing BDay");
        await viewModel.LoadGridOnSelectionAsync("Active");
        await viewModel.LoadGridOnSelectionAsync("Address");

        Assert.Equal([1, 3], viewModel.MissingBirthdaysGrid.Select(item => item.ID));
        Assert.Equal([1, 3], viewModel.ActivePeopleGrid.Select(item => item.ID));
        Assert.Equal([1, 3], viewModel.AddressPeopleGrid.Select(item => item.ID));
    }

    [Fact]
    public async Task AddTag_AddsTagToNewPersonWithoutDuplicates()
    {
        var viewModel = CreateViewModel(new FakeDatasource([]));
        viewModel.SelectedExistingTag = " Friend ";
        viewModel.NewItem = new Person { ID = 1, Tags = "Family, friend" };

        viewModel.AddTag.Execute("New").Subscribe();

        Assert.Equal("Family, friend", ((Person)viewModel.NewItem).Tags);

        viewModel.SelectedExistingTag = " Colleague ";
        viewModel.AddTag.Execute("New").Subscribe();

        Assert.Equal("Family, friend, Colleague", ((Person)viewModel.NewItem).Tags);
    }

    [Fact]
    public async Task AddTag_ReplacesTagsOnSelectedPerson()
    {
        var viewModel = CreateViewModel(new FakeDatasource([]));
        viewModel.SelectedItem = new Person { ID = 1, Tags = "Family" };
        viewModel.SelectedExistingTag = "Friend";

        viewModel.AddTag.Execute("Selected").Subscribe();

        Assert.Equal("Family, Friend", viewModel.SelectedItem.Tags);
    }

    [Fact]
    public async Task SelectedAddressPerson_SetsMatchingSelectedGridItem()
    {
        var viewModel = CreateViewModel(new FakeDatasource(
        [
            new Person
            {
                ID = 42,
                FirstName = "Ada",
                LastName = "Lovelace",
                Nickname = "Enchantress",
                Birthday = "12/10/1815",
                Tags = "Active",
                Address = "42 Main Street"
            }
        ]));

        await viewModel.LoadGridOnSelectionAsync("Address");
        viewModel.SelectedAddressPerson = new Person
        {
            ID = 42,
            FirstName = "Ada",
            LastName = "Lovelace",
            Nickname = "Enchantress",
            Birthday = "12/10/1815",
            Tags = "Active"
        };

        Assert.Equal(42, viewModel.SelectedPersonGridItem.ID);
        Assert.Equal("Ada", viewModel.SelectedPersonGridItem.FirstName);
    }

    [Fact]
    public async Task DataGridReload_ReturnsFilteredPeopleCount()
    {
        var viewModel = CreateViewModel(new FakeDatasource(
        [
            new Person { ID = 1, FirstName = "Anna" },
            new Person { ID = 2, FirstName = "Bob" }
        ]));
        viewModel.GridFilterViewModel.SearchText = "ann";

        var count = await ((IDataGrid)viewModel).ReloadDataAsync();

        Assert.Equal(1, count);
        Assert.Single(viewModel.PeopleGrid);
    }

    private static PeopleViewModel CreateViewModel(FakeDatasource datasource)
    {
        PeopleManager.Initialize(datasource);
        return new PeopleViewModel(datasource);
    }

    private sealed class FakeDatasource(IEnumerable<Person> people) : IDatasource
    {
        private readonly List<Person> _people = people.ToList();

        public Task InitializeAsync(IProgress<MasterCacheLoadProgress> progress)
        {
            progress.Report(new MasterCacheLoadProgress("Ready", 0, 0, _people.Count, 0));
            return Task.CompletedTask;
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
            if (typeof(T) == typeof(Person))
            {
                return (List<T>)(object)_people.ToList();
            }

            return [];
        }

        public List<Event> GetEventList(string type)
        {
            return [];
        }

        public List<Event> GetEventListConvert<T>() where T : IItem
        {
            return [];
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
