using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;
using EventTracker.Models;
using EventTracker.ViewModels.Extensions;
using Repositories;

namespace EventTracker.ViewModels;

public partial class WorkViewModel(IDatasource datasource) : ItemViewModel<Work, WorkGridItem>(datasource, null!)
{
    public ObservableCollection<WorkGridItem> GridItemsCompleted { get; set; } = [];
    public ObservableCollection<WorkGridItem> GridItemsUnfinished { get; set; } = [];

    protected override WorkGridItem Convert(Event e, Work i, IEnumerable<Event> eventList)
    {
        return new WorkGridItem(
            i.ID,
            i.Title,
            i.Type,
            eventList.Sum(o => o.Amount),
            eventList.LastEventDate());
    }

    protected override async Task ReloadDataAsync()
    {
        await base.ReloadDataAsync();

        var allItems = await LoadData(skipFilters: true);
        var (completedItems, unfinishedItems) = await Task.Run(() =>
        {
            LoadItemsAndEvents(out _, out var eventList);
            var latestEvents = eventList
                .OrderByDescending(o => o.DateEnd)
                .DistinctBy(o => o.ItemID)
                .ToList();
            var completedItemIDs = latestEvents.Where(o => o.Completed).Select(o => o.ItemID).ToHashSet();
            var unfinishedItemIDs = latestEvents.Where(o => !o.Completed && !o.Bookmarked).Select(o => o.ItemID).ToHashSet();
            return (
                allItems.Where(o => completedItemIDs.Contains(o.ID)).ToList(),
                allItems.Where(o => unfinishedItemIDs.Contains(o.ID)).ToList());
        });

        GridItemsCompleted.Clear();
        foreach (var item in completedItems)
        {
            GridItemsCompleted.Add(item);
        }

        GridItemsUnfinished.Clear();
        foreach (var item in unfinishedItems)
        {
            GridItemsUnfinished.Add(item);
        }
    }

    protected override async Task LoadGridTabData(string? tabHeader)
    {
        if (tabHeader is "Completed" or "Unfinished")
        {
            LoadItemsAndEvents(out _, out _);
            var allItems = await LoadData(skipFilters: true);
            var (completedItems, unfinishedItems) = await Task.Run(() =>
            {
                var latestEvents = _eventList
                    .OrderByDescending(o => o.DateEnd)
                    .DistinctBy(o => o.ItemID)
                    .ToList();
                var completedItemIDs = latestEvents.Where(o => o.Completed).Select(o => o.ItemID).ToHashSet();
                var unfinishedItemIDs = latestEvents.Where(o => !o.Completed && !o.Bookmarked).Select(o => o.ItemID).ToHashSet();
                return (
                    allItems.Where(o => completedItemIDs.Contains(o.ID)).ToList(),
                    allItems.Where(o => unfinishedItemIDs.Contains(o.ID)).ToList());
            });

            if (tabHeader == "Completed")
            {
                GridItemsCompleted.Clear();
                foreach (var item in completedItems)
                {
                    GridItemsCompleted.Add(item);
                }
            }
            else
            {
                GridItemsUnfinished.Clear();
                foreach (var item in unfinishedItems)
                {
                    GridItemsUnfinished.Add(item);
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
            "Completed" => GridItemsCompleted.Count,
            "Unfinished" => GridItemsUnfinished.Count,
            _ => base.GetLoadedGridCount(tabHeader)
        };
    }
}
