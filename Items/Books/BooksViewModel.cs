using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using DynamicData;
using EventTracker.Models;
using EventTracker.Repositories;
using EventTracker.ViewModels.Extensions;
using Repositories;

namespace EventTracker.ViewModels;

public partial class BooksViewModel(IDatasource datasource, IExternal<Book> external)
: ItemViewModel<Book, BookGridItem>(datasource, external)
{
    public ObservableCollection<AuthorGridItem> BookAuthorList { get; set; } = [];

    protected override string GetOpenLink()
    {
        return SelectedItem?.ExternalID ?? string.Empty;
    }

    protected override List<string> GetAlternativeOpenLinkSearchParams()
    {
        var searchParams = SelectedItem.Title.Split(' ').ToList();
        searchParams.AddRange(SelectedItem.Author.Split(' '));
        searchParams.Add(SelectedItem.Year.ToString());
        return searchParams;
    }

    protected override BookGridItem Convert(Event e, Book i, IEnumerable<Event> eventList)
    {
        return new BookGridItem(
            i.ID,
            i.Title,
            i.Author,
            i.Year,
            e.Rating,
            e.Completed,
            GetItemAmount(eventList),
            eventList.LastEventDate()
        );
    }

    protected override async Task ReloadDataAsync()
    {
        await base.ReloadDataAsync();

        BookAuthorList.Clear();
        BookAuthorList.AddRange(await LoadDataByAuthor());
    }

    protected override async Task LoadGridTabData(string? tabHeader)
    {
        if (tabHeader == "Authors")
        {
            LoadItemsAndEvents(out _, out _);
            BookAuthorList.Clear();
            BookAuthorList.AddRange(await LoadDataByAuthor());
            return;
        }

        await base.LoadGridTabData(tabHeader);
    }

    protected override int GetLoadedGridCount(string? tabHeader)
    {
        return tabHeader == "Authors" ? BookAuthorList.Count : base.GetLoadedGridCount(tabHeader);
    }

    private Task<List<AuthorGridItem>> LoadDataByAuthor()
    {
        return Task.Run(() =>
        {
            var resultGrid = new List<AuthorGridItem>();

            LoadItemsAndEvents(out List<Book> itemList, out List<Event> eventList);

            var authorList = itemList.DistinctBy(o => o.Author).Select(o => o.Author);

            foreach (var author in authorList)
            {
                var bookList = itemList.Where(o => o.Author == author);
                var pagesAuthor = 0;

                foreach (var book in bookList)
                {
                    var pagesBook = eventList.Where(o => o.ItemID == book.ID).Sum(o => o.Amount);
                    pagesAuthor += pagesBook;
                }

                var gridItem = new AuthorGridItem(1, author, pagesAuthor, bookList.Count());
                resultGrid.Add(gridItem);
            }

            return resultGrid.OrderByDescending(o => o.Pages).ToList();
        });
    }
}
