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
using ReactiveUI;
using Repositories;

namespace EventTracker.ViewModels;

public partial class PersonEventsViewModel : ViewModelBase, IImagePickerViewModel
{

    private PersonEventGridItem _selectedGridItem = null!;
    private Bitmap? _itemImage;
    private string _comment = string.Empty;
    private int _loadVersion;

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

    private List<PersonEventGridItem> LoadEvents(int id)
    {
        var peopleEventGridList = new List<PersonEventGridItem>();
        peopleEventGridList.AddRange(GetEvents<Boardgame>(id));
        peopleEventGridList.AddRange(GetEvents<Book>(id));
        peopleEventGridList.AddRange(GetEvents<Clip>(id));
        peopleEventGridList.AddRange(GetEvents<Comic>(id));
        peopleEventGridList.AddRange(GetEvents<Concert>(id));
        peopleEventGridList.AddRange(GetEvents<DnD>(id));
        peopleEventGridList.AddRange(GetEvents<Game>(id));
        peopleEventGridList.AddRange(GetEvents<Location>(id));
        peopleEventGridList.AddRange(GetEvents<Magazine>(id));
        peopleEventGridList.AddRange(GetEvents<Movie>(id));
        peopleEventGridList.AddRange(GetEvents<Music>(id));
        peopleEventGridList.AddRange(GetEvents<Painting>(id));
        peopleEventGridList.AddRange(GetEvents<Pinball>(id));
        peopleEventGridList.AddRange(GetEvents<Song>(id));
        peopleEventGridList.AddRange(GetEvents<Standup>(id));
        peopleEventGridList.AddRange(GetEvents<Theatre>(id));
        peopleEventGridList.AddRange(GetEvents<TVShow>(id));
        peopleEventGridList.AddRange(GetEvents<Work>(id));
        peopleEventGridList.AddRange(GetEvents<Zoo>(id));
        peopleEventGridList.AddRange(GetEvents<Adventure>(id));

        return peopleEventGridList.OrderByDescending(o => o.Date).ToList();
    }

    private List<PersonEventGridItem> GetEvents<T>(int id) where T : IItem
    {
        var peopleEventGridList = new List<PersonEventGridItem>();

        var type = Helpers.GetClassName<T>();
        var eventList = _datasource.GetEventList(type);
        var itemList = _datasource.GetList<T>(type);

        foreach (var e in eventList)
        {
            if (string.IsNullOrWhiteSpace(e.People))
            {
                continue;
            }

            var item = itemList.First(o => o.ID == e.ItemID);
            var peopleIDList = e.People.Split(',').Select(o => int.Parse(o));

            foreach (var perosnID in peopleIDList)
            {
                if (perosnID != id)
                {
                    continue;
                }

                var gridItem = new PersonEventGridItem(item.ID, type, item.Title, e.DateEnd, e.Comment);
                peopleEventGridList.Add(gridItem);
            }
        }

        return peopleEventGridList;
    }

    internal async Task LoadDataAsync(int id)
    {
        var loadVersion = Interlocked.Increment(ref _loadVersion);
        var events = await Task.Run(() => LoadEvents(id));
        if (loadVersion != _loadVersion)
        {
            return;
        }

        Events.Clear();
        Events.AddRange(events);
    }
}
