using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using EventTracker.Models;
using EventTracker.ViewModels.Extensions;
using DynamicData;
using Repositories;

namespace EventTracker.ViewModels;

public partial class AdventuresViewModel(IDatasource datasource) : ItemViewModel<Adventure, AdventureGridItem>(datasource, null!)
{
    public ObservableCollection<AdventureGridItem> GridItemsMe { get; set; } = [];
    public ObservableCollection<AdventureGridItem> GridItemsHer { get; set; } = [];
    public ObservableCollection<AdventureGridItem> GridItemsNone { get; set; } = [];

    protected override AdventureGridItem Convert(Event e, Adventure i, IEnumerable<Event> eventList)
    {
        return new AdventureGridItem(
            i.ID,
            i.Title,
            i.City,
            eventList.Count(),
            eventList.LastEventDate().Date.Year,
            eventList.LastEventDate());
    }

    protected override async Task ReloadDataAsync()
    {
        await base.ReloadDataAsync();

        var allItems = await LoadData(skipFilters: true);
        var (meItems, herItems, noneItems) = await Task.Run(() =>
        {
            var itemIDsWithPeople = _eventList
                .Where(HasAnyPerson)
                .Select(o => o.ItemID)
                .ToHashSet();
            var person1ItemIDs = _eventList
                .Where(HasPerson1)
                .Select(o => o.ItemID)
                .ToHashSet();

            return (
                SortByFirstEvent(allItems.Where(o => itemIDsWithPeople.Contains(o.ID) && !person1ItemIDs.Contains(o.ID))),
                SortByFirstEvent(allItems.Where(o => person1ItemIDs.Contains(o.ID))),
                SortByFirstEvent(allItems.Where(o => !itemIDsWithPeople.Contains(o.ID))));
        });

        GridItemsMe.Clear();
        GridItemsMe.AddRange(meItems);
        GridItemsHer.Clear();
        GridItemsHer.AddRange(herItems);
        GridItemsNone.Clear();
        GridItemsNone.AddRange(noneItems);
    }

    protected override async Task LoadGridTabData(string? tabHeader)
    {
        if (tabHeader is "Me" or "Her" or "None")
        {
            LoadItemsAndEvents(out _, out _);
            var allItems = await LoadData(skipFilters: true);
            var (meItems, herItems, noneItems) = await Task.Run(() =>
            {
                var itemIDsWithPeople = _eventList
                    .Where(HasAnyPerson)
                    .Select(o => o.ItemID)
                    .ToHashSet();
                var person1ItemIDs = _eventList
                    .Where(HasPerson1)
                    .Select(o => o.ItemID)
                    .ToHashSet();

                return (
                    SortByFirstEvent(allItems.Where(o => itemIDsWithPeople.Contains(o.ID) && !person1ItemIDs.Contains(o.ID))),
                    SortByFirstEvent(allItems.Where(o => person1ItemIDs.Contains(o.ID))),
                    SortByFirstEvent(allItems.Where(o => !itemIDsWithPeople.Contains(o.ID))));
            });

            if (tabHeader == "Me")
            {
                GridItemsMe.Clear();
                GridItemsMe.AddRange(meItems);
                if (GridItemsMe.Count > 0)
                {
                    SelectedGridItem = GridItemsMe[0];
                }
            }
            else if (tabHeader == "Her")
            {
                GridItemsHer.Clear();
                GridItemsHer.AddRange(herItems);
                if (GridItemsHer.Count > 0)
                {
                    SelectedGridItem = GridItemsHer[0];
                }
            }
            else
            {
                GridItemsNone.Clear();
                GridItemsNone.AddRange(noneItems);
                if (GridItemsNone.Count > 0)
                {
                    SelectedGridItem = GridItemsNone[0];
                }
            }

            return;
        }

        await base.LoadGridTabData(tabHeader);
    }

    protected override int GetLoadedGridCount(string? tabHeader)
    {
        return tabHeader switch
        {
            "Me" => GridItemsMe.Count,
            "Her" => GridItemsHer.Count,
            "None" => GridItemsNone.Count,
            _ => base.GetLoadedGridCount(tabHeader)
        };
    }

    private static bool HasAnyPerson(Event e)
    {
        return e.People
            .Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries)
            .Any(personId => int.TryParse(personId, out _));
    }

    private static bool HasPerson1(Event e)
    {
        return e.People
            .Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries)
            .Any(personId => int.TryParse(personId, out var id) && id == 1);
    }

    private List<AdventureGridItem> SortByFirstEvent(IEnumerable<AdventureGridItem> items)
    {
        var firstEventDates = _eventList
            .Where(e => e.DateEnd.HasValue)
            .GroupBy(e => e.ItemID)
            .ToDictionary(group => group.Key, group => group.Min(e => e.DateEnd!.Value));

        return items
            .OrderByDescending(item => firstEventDates.GetValueOrDefault(item.ID, System.DateTime.MinValue))
            .ToList();
    }
}
