using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using EventTracker.Models;
using EventTracker.Models.Interfaces;
using EventTracker.Repositories;
using DynamicData;
using ReactiveUI;
using Repositories;

namespace EventTracker.ViewModels;

public partial class TimelineViewModel : ViewModelBase, ILoadOnSelection
{
    private PersonEventGridItem _selectedGridItem = null!;
    private Bitmap? _itemImage;
    private string _comment = string.Empty;
    private bool _hasLoaded;

    public ObservableCollection<PersonEventGridItem> Events { get; set; } = [];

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

    public TimelineViewModel(IDatasource datasource)
    {
        _datasource = datasource;
    }

    public async Task LoadOnSelectionAsync()
    {
        if (_hasLoaded)
        {
            return;
        }

        var events = await Task.Run(LoadEvents);
        Events.Clear();
        Events.AddRange(events);
        _hasLoaded = true;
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

        if (SelectedGridItem == null)
        {
            return;
        }

        Image = FileRepository.GetImage(SelectedGridItem.Type, SelectedGridItem.ID);
        Comment = SelectedGridItem.Comment;

    }

    private List<PersonEventGridItem> LoadEvents()
    {
        var peopleEventGridList = new List<PersonEventGridItem>();
        peopleEventGridList.AddRange(GetEvents<Boardgame>());
        peopleEventGridList.AddRange(GetEvents<Book>());
        peopleEventGridList.AddRange(GetEvents<Clip>());
        peopleEventGridList.AddRange(GetEvents<Comic>());
        peopleEventGridList.AddRange(GetEvents<Concert>());
        peopleEventGridList.AddRange(GetEvents<DnD>());
        peopleEventGridList.AddRange(GetEvents<Game>());
        peopleEventGridList.AddRange(GetEvents<Location>());
        peopleEventGridList.AddRange(GetEvents<Magazine>());
        peopleEventGridList.AddRange(GetEvents<Movie>());
        peopleEventGridList.AddRange(GetEvents<Music>());
        peopleEventGridList.AddRange(GetEvents<Painting>());
        peopleEventGridList.AddRange(GetEvents<Pinball>());
        peopleEventGridList.AddRange(GetEvents<Song>());
        peopleEventGridList.AddRange(GetEvents<Standup>());
        peopleEventGridList.AddRange(GetEvents<Theatre>());
        peopleEventGridList.AddRange(GetEvents<TVShow>());
        peopleEventGridList.AddRange(GetEvents<Work>());
        peopleEventGridList.AddRange(GetEvents<Zoo>());
        peopleEventGridList.AddRange(GetEvents<Adventure>());

        return peopleEventGridList.OrderByDescending(o => o.Date).ToList();
    }

    private List<PersonEventGridItem> GetEvents<T>() where T : IItem
    {
        var peopleEventGridList = new List<PersonEventGridItem>();

        var type = Helpers.GetClassName<T>();
        var eventList = _datasource.GetEventList(type);
        var itemList = _datasource.GetList<T>(type);
        var itemsById = itemList.ToDictionary(item => item.ID);

        foreach (var e in eventList)
        {
            if (!itemsById.TryGetValue(e.ItemID, out var item))
            {
                continue;
            }

            var gridItem = new PersonEventGridItem(item.ID, type, item.Title, e.DateEnd, e.Comment);
            peopleEventGridList.Add(gridItem);
        }

        return peopleEventGridList;
    }

}