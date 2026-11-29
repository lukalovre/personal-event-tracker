using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;
using DynamicData;
using EventTracker.Models;
using EventTracker.Repositories;
using EventTracker.ViewModels.Extensions;
using Repositories;

namespace EventTracker.ViewModels;

public partial class TVShowsViewModel(IDatasource datasource, IExternal<TVShow> external) : ItemViewModel<TVShow, TVShowGridItem>(datasource, external)
{
    public ObservableCollection<TVShowsGridItem> TVShowList { get; set; } = [];

    protected override string GetOpenLink()
    {
        var externalId = SelectedItem?.ExternalID;
        if (string.IsNullOrWhiteSpace(externalId))
        {
            return string.Empty;
        }

        return Uri.TryCreate(externalId, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                ? externalId
                : $"https://www.imdb.com/title/{externalId}";
    }

    protected override List<string> GetAlternativeOpenLinkSearchParams()
    {
        var searchParams = SelectedItem.Title.Split(' ').ToList();
        searchParams.Add(SelectedItem.Year.ToString());
        return searchParams;
    }

    protected override TVShowGridItem Convert(Event e, TVShow i, IEnumerable<Event> eventList)
    {
        return new TVShowGridItem(
            i.ID,
            i.Title,
            e?.Chapter ?? 0,
            eventList.Count(o => o.Chapter == e?.Chapter),
            e?.Rating ?? 1,
            eventList.LastEventDate()
        );
    }

    protected override async Task ReloadDataAsync()
    {
        await base.ReloadDataAsync();

        TVShowList.Clear();
        TVShowList.AddRange(await LoadDataByDirector());
    }

    protected override async Task LoadGridTabData(string? tabHeader)
    {
        if (tabHeader == "Shows")
        {
            LoadItemsAndEvents(out _, out _);
            TVShowList.Clear();
            TVShowList.AddRange(await LoadDataByDirector());
            return;
        }

        await base.LoadGridTabData(tabHeader);
    }

    protected override int GetLoadedGridCount(string? tabHeader)
    {
        return tabHeader == "Shows" ? TVShowList.Count : base.GetLoadedGridCount(tabHeader);
    }

    private Task<List<TVShowsGridItem>> LoadDataByDirector()
    {
        return Task.Run(() =>
        {
            var resultGrid = new List<TVShowsGridItem>();

            LoadItemsAndEvents(out List<TVShow> itemList, out List<Event> eventList);

            foreach (var tvShow in itemList)
            {
                var events = eventList.Where(o => o.ItemID == tvShow.ID);
                var minutesPerTVShow = events.Sum(o => o.Amount);
                var gridItem = new TVShowsGridItem(1, tvShow.Title, events.Count(), minutesPerTVShow);
                resultGrid.Add(gridItem);
            }

            return resultGrid.OrderByDescending(o => o.Minutes).ToList();
        });
    }
}
