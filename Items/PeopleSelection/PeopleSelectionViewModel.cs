using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reactive;
using System.Runtime.CompilerServices;
using ReactiveUI;

namespace EventTracker.ViewModels;

public class PeopleSelectionViewModel : INotifyPropertyChanged
{
    public class PersonCheckbox : INotifyPropertyChanged
    {
        private bool _isSelected;

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value)
                {
                    return;
                }

                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }

        public string Name { get; set; } = string.Empty;
        public int ID { get; set; }
        public string FullName { get; set; } = string.Empty;

        public event PropertyChangedEventHandler? PropertyChanged;
    }

    private string _searchText = string.Empty;
    private bool _hasLoaded;
    private ObservableCollection<PersonCheckbox> _items = [];
    private ObservableCollection<PersonCheckbox> _filteredItems = [];

    public PeopleSelectionViewModel()
    {
        RemovePerson = ReactiveCommand.Create<PersonCheckbox>(person => person.IsSelected = false);
    }

    internal void LoadData()
    {
        if (_hasLoaded)
        {
            return;
        }

        _hasLoaded = true;
        Items = new ObservableCollection<PersonCheckbox>(PeopleManager.Instance.GetComboboxList()
        .Select(o => new PersonCheckbox
        {
            ID = o.ID,
            Name = PeopleManager.Instance.GetDisplayName(o.ID),
            FullName = $"{o.FirstName} {o.LastName} {o.Nickname}"
        }));

        foreach (var item in Items)
        {
            item.PropertyChanged += PersonSelectionChanged;
        }

        RefreshPeopleLists();
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            _searchText = value;
            OnPropertyChanged();
            FilterItems();
        }
    }

    public ObservableCollection<PersonCheckbox> Items
    {
        get => _items;
        set
        {
            _items = value;
            OnPropertyChanged();
        }
    }

    public ObservableCollection<PersonCheckbox> FilteredItems
    {
        get => _filteredItems;
        set
        {
            _filteredItems = value;
            OnPropertyChanged();
        }
    }

    public ObservableCollection<PersonCheckbox> SelectedPeople { get; } = [];

    public ReactiveCommand<PersonCheckbox, Unit> RemovePerson { get; }

    private void FilterItems()
    {
        RefreshFilteredItems();
    }

    private void PersonSelectionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PersonCheckbox.IsSelected))
        {
            RefreshFilteredItems();
            RefreshSelectedPeople();
        }
    }

    private void RefreshPeopleLists()
    {
        RefreshFilteredItems();
        RefreshSelectedPeople();
    }

    private void RefreshFilteredItems()
    {
        FilteredItems = new ObservableCollection<PersonCheckbox>(Items.Where(item =>
            !item.IsSelected
            && (string.IsNullOrWhiteSpace(SearchText)
                || CultureInfo.InvariantCulture.CompareInfo.IndexOf(
                    item.FullName,
                    SearchText,
                    CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)));
    }

    private void RefreshSelectedPeople()
    {
        SelectedPeople.Clear();
        foreach (var item in Items.Where(item => item.IsSelected))
        {
            SelectedPeople.Add(item);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null!)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    internal string GetPeople()
    {
        var peopleIDs = Items.Where(o => o.IsSelected).Select(o => o.ID);
        return string.Join(',', peopleIDs);
    }

    internal void SetPeople(string peopleString)
    {
        var selectedIDs = peopleString.Split(',').ToList();

        foreach (var item in Items)
        {
            item.IsSelected = false;
        }

        foreach (var person in Items)
        {
            if (selectedIDs.Contains(person.ID.ToString()))
            {
                person.IsSelected = true;
            }
        }

        RefreshPeopleLists();
    }
}