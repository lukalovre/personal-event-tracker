using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Reactive;
using System.Threading.Tasks;
using EventTracker.Models;
using EventTracker.Repositories;
using DynamicData;
using ReactiveUI;
using Repositories;

namespace EventTracker.ViewModels;

public partial class PeopleViewModel : ItemViewModel<Person, PersonGridItem>, IDataGrid
{
    protected override string DefaultGridTabHeader => "Birthdays";

    private PersonGridItem _selectedPersonGridItem = null!;
    private Person? _selectedAddressPerson;
    private BirthdayGridItem? _selectedBirthdayGridItem;
    private string _selectedExistingTag = string.Empty;
    private List<PersonGridItem> _allPeopleGrid = [];
    private bool _hasLoadedPeopleGrid;

    public PeopleViewModel(IDatasource datasource) : base(datasource, null!)
    {
        PersonEventsViewModel = new PersonEventsViewModel(datasource, []);
        AddTag = ReactiveCommand.Create<string, Unit>(AddTagAction);
    }

    public Person? SelectedAddressPerson
    {
        get => _selectedAddressPerson;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedAddressPerson, value);
            if (value is not null)
            {
                SelectedPersonGridItem = Convert(null!, value, Array.Empty<Event>());
            }
        }
    }

    public PersonEventsViewModel PersonEventsViewModel { get; }
    public ObservableCollection<PersonGridItem> PeopleGrid { get; set; } = [];
    public ObservableCollection<BirthdayGridItem> BirthdaysGrid { get; set; } = [];
    public ObservableCollection<PersonGridItem> MissingBirthdaysGrid { get; set; } = [];
    public ObservableCollection<PersonGridItem> ActivePeopleGrid { get; set; } = [];
    public ObservableCollection<Person> AddressPeopleGrid { get; set; } = [];
    public ObservableCollection<string> ExistingTags { get; set; } = [];
    public ReactiveCommand<string, Unit> AddTag { get; }

    protected override List<string> GetAlternativeOpenLinkSearchParams()
    {
        return new[] { SelectedItem.FirstName, SelectedItem.LastName, SelectedItem.Nickname }
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .SelectMany(value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToList();
    }

    public string SelectedExistingTag
    {
        get => _selectedExistingTag;
        set => this.RaiseAndSetIfChanged(ref _selectedExistingTag, value);
    }

    protected override async Task ReloadDataAsync()
    {
        await base.ReloadDataAsync();

        var (people, tags, birthdays, missingBirthdays, activePeople) = await Task.Run(() =>
        {
            _hasLoadedPeopleGrid = false;
            var loadedPeople = LoadPeople();
            return (
                loadedPeople,
                LoadExistingTags(),
                LoadBirthdays(),
                loadedPeople.Where(person => string.IsNullOrWhiteSpace(person.Birthday)).ToList(),
                loadedPeople.Where(person => HasTag(person.Tags, "Active")).ToList());
        });

        PeopleGrid.Clear();
        PeopleGrid.AddRange(people);
        ExistingTags.Clear();
        ExistingTags.AddRange(tags);
        BirthdaysGrid.Clear();
        BirthdaysGrid.AddRange(birthdays);
        MissingBirthdaysGrid.Clear();
        MissingBirthdaysGrid.AddRange(missingBirthdays);
        ActivePeopleGrid.Clear();
        ActivePeopleGrid.AddRange(activePeople);
        AddressPeopleGrid.Clear();
        AddressPeopleGrid.AddRange(await Task.Run(LoadPeopleWithAddresses));
    }

    protected override async Task LoadGridTabData(string? tabHeader)
    {
        LoadItemsAndEvents(out _, out _);

        switch (tabHeader)
        {
            case "Birthdays":
                BirthdaysGrid.AddRange(await Task.Run(LoadBirthdays));
                if (BirthdaysGrid.Count > 0)
                {
                    SelectedBirthdayGridItem = BirthdaysGrid[0];
                }

                return;
            case "All":
                var (people, tags) = await Task.Run(() => (LoadPeople(), LoadExistingTags()));
                PeopleGrid.AddRange(people);
                ExistingTags.AddRange(tags);
                if (PeopleGrid.Count > 0)
                {
                    SelectedPersonGridItem = PeopleGrid[0];
                }

                return;
            case "Missing BDay":
                MissingBirthdaysGrid.AddRange(await Task.Run(() =>
                    LoadPeople().Where(person => string.IsNullOrWhiteSpace(person.Birthday)).ToList()));
                if (MissingBirthdaysGrid.Count > 0)
                {
                    SelectedPersonGridItem = MissingBirthdaysGrid[0];
                }

                return;
            case "Active":
                ActivePeopleGrid.AddRange(await Task.Run(() =>
                    LoadPeople().Where(person => HasTag(person.Tags, "Active")).ToList()));
                if (ActivePeopleGrid.Count > 0)
                {
                    SelectedPersonGridItem = ActivePeopleGrid[0];
                }

                return;
            case "Address":
                AddressPeopleGrid.AddRange(await Task.Run(LoadPeopleWithAddresses));
                if (AddressPeopleGrid.Count > 0)
                {
                    SelectedAddressPerson = AddressPeopleGrid[0];
                }

                return;
            default:
                await base.LoadGridTabData(tabHeader);
                return;
        }
    }

    protected override int GetLoadedGridCount(string? tabHeader)
    {
        return tabHeader switch
        {
            "Birthdays" => BirthdaysGrid.Count,
            "All" => PeopleGrid.Count,
            "Missing BDay" => MissingBirthdaysGrid.Count,
            "Active" => ActivePeopleGrid.Count,
            "Address" => AddressPeopleGrid.Count,
            _ => base.GetLoadedGridCount(tabHeader)
        };
    }

    private List<PersonGridItem> LoadPeople()
    {
        var searchText = GridFilterViewModel.SearchText?.Trim() ?? string.Empty;
        if (searchText.Length < 3)
        {
            searchText = string.Empty;
        }

        return GetAllPeopleGrid()
            .Where(person => string.IsNullOrWhiteSpace(searchText)
                || MatchesSearch(person.FirstName, searchText)
                || MatchesSearch(person.LastName, searchText)
                || MatchesSearch(person.Nickname, searchText))
            .ToList();
    }

    private List<PersonGridItem> GetAllPeopleGrid()
    {
        if (_hasLoadedPeopleGrid)
        {
            return _allPeopleGrid;
        }

        LoadItemsAndEvents(out List<Person> itemList, out _);
        _allPeopleGrid = itemList
            .Select(person => Convert(null!, person, Array.Empty<Event>()))
            .ToList();
        _hasLoadedPeopleGrid = true;
        return _allPeopleGrid;
    }

    private List<Person> LoadPeopleWithAddresses()
    {
        LoadItemsAndEvents(out List<Person> people, out _);
        return people.Where(person => !string.IsNullOrWhiteSpace(person.Address)).ToList();
    }

    private List<string> LoadExistingTags()
    {
        LoadItemsAndEvents(out List<Person> itemList, out _);
        return itemList
            .SelectMany(person => person.Tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(tag => tag, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private Unit AddTagAction(string target)
    {
        if (string.IsNullOrWhiteSpace(SelectedExistingTag))
        {
            return Unit.Default;
        }

        var person = target == "New" ? NewItem : SelectedItem;
        if (person is not Person selectedPerson)
        {
            return Unit.Default;
        }

        var tags = selectedPerson.Tags
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        var tagToAdd = SelectedExistingTag.Trim();
        if (tags.Any(tag => string.Equals(tag, tagToAdd, StringComparison.OrdinalIgnoreCase)))
        {
            return Unit.Default;
        }

        var updatedPerson = selectedPerson with { Tags = string.Join(", ", tags.Append(tagToAdd)) };
        if (target == "New")
        {
            NewItem = (Person)(object)updatedPerson;
        }
        else
        {
            SelectedItem = (Person)(object)updatedPerson;
        }

        return Unit.Default;
    }

    private List<BirthdayGridItem> LoadBirthdays()
    {
        var today = DateTime.Today;

        return LoadPeople()
            .Select(person => new
            {
                Person = person,
                Birthday = ParseBirthday(person.Birthday)
            })
            .Where(item => item.Birthday.HasValue)
            .Where(item =>
            {
                var monthOffset = (item.Birthday!.Value.Month - today.Month + 12) % 12;
                return monthOffset > 0
                    || monthOffset == 0 && item.Birthday.Value.Day >= today.Day;
            })
            .OrderBy(item => (item.Birthday!.Value.Month - today.Month + 12) % 12)
            .ThenBy(item => item.Birthday!.Value.Day)
            .Select(item => new BirthdayGridItem(
                item.Person.ID,
                item.Person.FirstName,
                item.Person.LastName,
                item.Birthday!.Value.ToString("MMMM, d", CultureInfo.InvariantCulture),
                today.Year - item.Birthday.Value.Year))
            .ToList();
    }

    private static DateTime? ParseBirthday(string birthday)
    {
        if (DateTime.TryParse(birthday, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var result)
            || DateTime.TryParse(birthday, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out result))
        {
            return result;
        }

        return null;
    }

    private static bool MatchesSearch(string? value, string searchText)
    {
        return value is not null
            && CultureInfo.InvariantCulture.CompareInfo.IndexOf(
                value,
                searchText,
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }

    private static bool HasTag(string tags, string tag)
    {
        return tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(value => string.Equals(value, tag, StringComparison.OrdinalIgnoreCase));
    }

    protected override PersonGridItem Convert(Event e, Person i, IEnumerable<Event> eventList)
    {
        return new PersonGridItem(
            i.ID,
            i.FirstName,
            i.LastName,
            i.Nickname,
            i.Birthday,
            i.Tags);
    }

    public PersonGridItem SelectedPersonGridItem
    {
        get => _selectedPersonGridItem;
        set
        {
            _selectedPersonGridItem = value;
            SelectedPersonChanged();
            SelectedGridItem = value;
        }
    }

    public BirthdayGridItem? SelectedBirthdayGridItem
    {
        get => _selectedBirthdayGridItem;
        set
        {
            _selectedBirthdayGridItem = value;
            if (value is null)
            {
                return;
            }

            var person = PeopleGrid.FirstOrDefault(item => item.ID == value.ID)
                ?? GetPeopleFromCache()
                    .Where(item => item.ID == value.ID)
                    .Select(item => Convert(null!, item, null!))
                    .FirstOrDefault();
            if (person is not null)
            {
                SelectedPersonGridItem = person;
            }
        }
    }

    public override void SelectFirstItem()
    {
        if (PeopleGrid.Count > 0)
        {
            SelectedPersonGridItem = PeopleGrid[0];
        }
    }

    async Task<int> IDataGrid.ReloadDataAsync()
    {
        var people = await Task.Run(LoadPeople);
        PeopleGrid.Clear();
        PeopleGrid.AddRange(people);
        return PeopleGrid.Count;
    }

    private List<Person> GetPeopleFromCache()
    {
        LoadItemsAndEvents(out List<Person> people, out _);
        return people;
    }

    public async void SelectedPersonChanged()
    {
        if (SelectedPersonGridItem == null)
        {
            return;
        }

        await PersonEventsViewModel.LoadDataAsync(SelectedPersonGridItem.ID);
    }
}