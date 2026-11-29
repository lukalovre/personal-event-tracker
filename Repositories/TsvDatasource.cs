using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using EventTracker.Models;
using EventTracker.Models.Interfaces;
using EventTracker.Repositories;
using CsvHelper;

namespace Repositories;

internal class TsvDatasource : IDatasource
{
    private readonly ConcurrentDictionary<Type, object> _itemLists = new();
    private readonly ConcurrentDictionary<string, object> _eventLists = new(StringComparer.Ordinal);
    private readonly object _initializationLock = new();
    private readonly object _cacheMutationLock = new();
    private Task? _initializationTask;

    private readonly CsvReaderOptions _readerOptions = new()
    {
        Separator = '\t',
        FormatProvider = CultureInfo.InvariantCulture,
        MissingField = CsvMissingFieldHandling.ReturnEmpty,
        MalformedData = CsvMalformedDataHandling.Recover,
        FieldCountMismatch = CsvFieldCountHandling.Allow
    };

    private static readonly CsvWriterOptions _writerOptions = new()
    {
        Separator = '\t',
        FormatProvider = CultureInfo.InvariantCulture,
        NewLine = Environment.NewLine
    };

    public Task InitializeAsync(IProgress<MasterCacheLoadProgress> progress)
    {
        lock (_initializationLock)
        {
            return _initializationTask ??= Task.Run(() => LoadMasterCache(progress));
        }
    }

    private void LoadMasterCache(IProgress<MasterCacheLoadProgress> progress)
    {
        var itemTypes = typeof(TsvDatasource).Assembly.GetTypes()
            .Where(type => !type.IsAbstract
                && typeof(IItem).IsAssignableFrom(type)
                && type.GetCustomAttribute<TableAttribute>() is not null)
            .OrderBy(type => type.Name)
            .ToList();
        var totalFiles = itemTypes.Count * 2;
        var filesLoaded = 0;
        var itemsLoaded = 0;
        var eventsLoaded = 0;

        progress.Report(new MasterCacheLoadProgress(
            $"Loading master cache (0/{totalFiles} files)",
            filesLoaded,
            totalFiles,
            itemsLoaded,
            eventsLoaded));

        foreach (var itemType in itemTypes)
        {
            var result = LoadMasterCacheFor(itemType);
            filesLoaded += 2;
            itemsLoaded += result.ItemCount;
            eventsLoaded += result.EventCount;

            progress.Report(new MasterCacheLoadProgress(
                $"Loaded {itemType.Name}: {result.ItemCount} items, {result.EventCount} events "
                    + $"({filesLoaded}/{totalFiles} files; {itemsLoaded} items, {eventsLoaded} events total)",
                filesLoaded,
                totalFiles,
                itemsLoaded,
                eventsLoaded));
        }
    }

    private (int ItemCount, int EventCount) LoadMasterCacheFor(Type itemType)
    {
        var loadMethod = typeof(TsvDatasource).GetMethod(
            nameof(LoadMasterCacheFor),
            BindingFlags.Instance | BindingFlags.NonPublic,
            [ ]);

        if (loadMethod is null)
        {
            throw new InvalidOperationException("The master cache loader could not be located.");
        }

        try
        {
            return ((int ItemCount, int EventCount))loadMethod
                .MakeGenericMethod(itemType)
                .Invoke(this, null)!;
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    private (int ItemCount, int EventCount) LoadMasterCacheFor<T>() where T : IItem
    {
        var items = LoadList<T>();
        var type = Helpers.GetClassName<T>();
        var events = LoadEventList(type);

        _itemLists[typeof(T)] = new CachedList<T> { Items = items };
        _eventLists[type] = new CachedList<Event> { Items = events };

        return (items.Count, events.Count);
    }

    public void Add<T>(T item, Event e) where T : IItem
    {
        lock (_cacheMutationLock)
        {
            AddCore(item, e);
        }
    }

    private void AddCore<T>(T item, Event e) where T : IItem
    {
        var type = Helpers.GetClassName<T>();
        var items = GetList<T>(type);
        var events = GetEventList<T>();
        var isNewItem = !items.Any(o => o.ID == item.ID);

        if (isNewItem)
        {
            var maxItemID = items.MaxBy(o => o.ID)?.ID ?? 0;
            item.ID = maxItemID + 1;
        }

        var maxEventID = events.MaxBy(o => o.ID)?.ID ?? 0;
        e.ID = maxEventID + 1;
        e.ItemID = item.ID;

        if (isNewItem)
        {
            var itemFilePath = GetFilePath<T>();
            EnsureTrailingNewline(itemFilePath);

            using var writerItem = new StreamWriter(itemFilePath, true);
            using var csvItem = CsvWriter.Create(writerItem, _writerOptions);

            if (item.ID == 1)
            {
                // Start of file, write header first
                csvItem.WriteHeader<T>();
            }

            csvItem.WriteRecord(item);
            FileRepository.MoveTempImage<T>(item.ID);
        }

        var eventFilePath = GetEventFilePath<T>();
        EnsureTrailingNewline(eventFilePath);

        using var writerEvent = new StreamWriter(eventFilePath, true);
        using var csvEvent = CsvWriter.Create(writerEvent, _writerOptions);

        if (e.ID == 1)
        {
            // Start of file, write header first
            csvEvent.WriteHeader<Event>();
        }

        csvEvent.WriteRecord(e);

        if (!FileRepository.ImageExists<T>(item.ID))
        {
            FileRepository.MoveTempImage<T>(item.ID);
        }

        var itemCache = (CachedList<T>)_itemLists[typeof(T)];
        var eventCache = (CachedList<Event>)_eventLists[type];
        if (isNewItem)
        {
            itemCache.Items = [.. items, item];
        }
        eventCache.Items = [.. events, e];
    }

    public Task AddAsync<T>(T item, Event e) where T : IItem
    {
        return Task.Run(() => Add(item, e));
    }

    private static void EnsureTrailingNewline(string filePath)
    {
        if (!File.Exists(filePath) || new FileInfo(filePath).Length == 0)
        {
            return;
        }

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        stream.Seek(-1, SeekOrigin.End);
        var lastByte = stream.ReadByte();

        if (lastByte is not ('\n' or '\r'))
        {
            stream.Seek(0, SeekOrigin.End);
            using var writer = new StreamWriter(stream, leaveOpen: true);
            writer.Write(_writerOptions.NewLine);
            writer.Flush();
        }
    }

    private static string GetFilePath<T>()
    {
        var tableName = GetDataName<T>();
        return Path.Combine(Paths.Data, $"{tableName}.tsv");
    }

    private static string GetEventFilePath<T>()
    {
        return GetEventFilePath(Helpers.GetClassName<T>());
    }

    private static string GetEventFilePath(string type)
    {
        return Path.Combine(Paths.Data, $"{type}Events.tsv");
    }

    private static string? GetDataName<T>()
    {
        var tAttribute = (TableAttribute?)typeof(T)?.GetCustomAttributes(typeof(TableAttribute), true)?.FirstOrDefault();
        var tableName = tAttribute?.Name;
        return tableName;
    }

    public List<T> GetList<T>(string type) where T : IItem
    {
        if (!_itemLists.TryGetValue(typeof(T), out var cached))
        {
            throw new InvalidOperationException(
                $"The master cache for {typeof(T).Name} is not initialized. Await InitializeAsync before reading data.");
        }

        return ((CachedList<T>)cached).Items;
    }

    private List<T> LoadList<T>() where T : IItem
    {
        var itemFilePath = GetFilePath<T>();

        if (!File.Exists(itemFilePath))
        {
            return [];
        }

        using var reader = new StreamReader(itemFilePath);
        using var csv = CsvReader.Create(reader, _readerOptions);
        return csv.GetRecords<T>().ToList();
    }

    public List<Event> GetEventList<T>() where T : IItem
    {
        return GetEventList(Helpers.GetClassName<T>());
    }

    public List<Event> GetEventList(string type)
    {
        if (!_eventLists.TryGetValue(type, out var cached))
        {
            throw new InvalidOperationException(
                $"The master cache for {type} events is not initialized. Await InitializeAsync before reading data.");
        }

        return ((CachedList<Event>)cached).Items;
    }

    private List<Event> LoadEventList(string type)
    {
        var eventFilePath = GetEventFilePath(type);

        if (!File.Exists(eventFilePath))
        {
            return [];
        }

        using var reader = new StreamReader(eventFilePath);
        using var csv = CsvReader.Create(reader, _readerOptions);

        return csv.GetRecords<Event>().ToList();
    }

    public void MakeBackup(string path)
    {
        throw new NotImplementedException();
    }

    public void Update<T>(T item) where T : IItem
    {
        lock (_cacheMutationLock)
        {
            UpdateCore(item);
        }
    }

    private void UpdateCore<T>(T item) where T : IItem
    {
        var items = GetList<T>(nameof(T));
        var updatedItems = items.ToList();
        var updateItem = updatedItems.First(o => o.ID == item.ID);
        updatedItems[updatedItems.IndexOf(updateItem)] = item;

        var itemFilePath = GetFilePath<T>();
        using var writer = new StreamWriter(itemFilePath, false, System.Text.Encoding.UTF8);
        using var csvText = CsvWriter.Create(writer, _writerOptions);
        csvText.WriteRecords(updatedItems);
        writer.Flush();

        ((CachedList<T>)_itemLists[typeof(T)]).Items = updatedItems;
    }

    public Task UpdateAsync<T>(T item) where T : IItem
    {
        return Task.Run(() => Update(item));
    }

    private sealed class CachedList<TItem>
    {
        private volatile List<TItem> _items = [];

        public List<TItem> Items
        {
            get => _items;
            set => _items = value;
        }
    }

    public List<Event> GetEventListConvert<T>() where T : IItem
    {
        throw new NotImplementedException();
    }

    #region Remove after converted all data
    // private Event Convert(MyWorkEvent e, List<Work> itemList)
    // {
    //     var item = itemList.First(o => o.ItemID == e.ItemID);

    //     var amount = e.Time;
    //     DateTime? dateEnd = null;

    //     if (
    //         DateTime.TryParse(
    //             e.Date,
    //             CultureInfo.InvariantCulture,
    //             DateTimeStyles.None,
    //             out var fromDtEnd
    //         )
    //     )
    //     {
    //         dateEnd = fromDtEnd;
    //     }

    //     DateTime? dateStart = null;

    //     if (dateEnd.HasValue)
    //     {
    //         if (e.Date.Contains("00:00:00"))
    //         {
    //             dateStart = dateEnd;
    //         }
    //         else
    //         {
    //             dateStart = dateEnd.Value.AddMinutes(-amount);
    //         }
    //     }

    //     int? rating = null;

    //     if (int.TryParse(e.Rating, out var retInt))
    //     {
    //         rating = retInt;
    //     }

    //     var peopleSplit = e.People.Split(',');

    //     var pepleList = new List<int>();

    //     if (peopleSplit.Any())
    //     {
    //         foreach (var splitItem in peopleSplit)
    //         {
    //             if (int.TryParse(splitItem, out var resInt))
    //             {
    //                 pepleList.Add(resInt);
    //             }
    //         }
    //     }

    //     string ShemaZenNull(string s)
    //     {
    //         if (s == "--SchemaZenNull--" || string.IsNullOrWhiteSpace(s))
    //         {
    //             return null;
    //         }
    //         return s;
    //     }

    //     return new Event
    //     {
    //         ID = e.ID,
    //         Amount = amount,
    //         AmountType = eAmountType.Minutes,
    //         Comment = ShemaZenNull(e.Comment),
    //         Completed = false,
    //         DateEnd = dateEnd,
    //         DateStart = dateStart,
    //         Rating = rating,
    //         Platform = null,
    //         ExternalID = null,
    //         ItemID = item.ID,
    //         People = ShemaZenNull(string.Join(",", pepleList)),
    //         Bookmarked = false,
    //         Chapter = null,
    //         LocationID = null
    //     };
    // }

    // public List<Event> GetEventListConvert<T>()
    //     where T : IItem
    // {
    //     var listPath = Path.Combine($"../../Data/TODO/{typeof(T)}Events.tsv");
    //     var text = File.ReadAllText(listPath);

    //     var reader = new StringReader(text);

    //     var config = new CsvConfiguration(CultureInfo.InvariantCulture)
    //     {
    //         HasHeaderRecord = false,
    //         Delimiter = "\t"
    //     };

    //     using var csv = new CsvReader(reader, config);

    //     var oldEventList = csv.GetRecords<MyWorkEvent>().ToList();
    //     var item = GetList<Work>();

    //     var convertedEventsList = oldEventList.Select(o => Convert(o, item)).ToList();

    //     var newPath = $"../../Data/{typeof(T)}Events_converted.tsv";
    //     using var writer = new StreamWriter(newPath, false, System.Text.Encoding.UTF8);

    //     var configWrite = new CsvConfiguration(CultureInfo.InvariantCulture)
    //     {
    //         HasHeaderRecord = true,
    //         Delimiter = "\t"
    //     };

    //     var csvText = new CsvWriter(writer, configWrite);
    //     csvText.WriteRecords(convertedEventsList);
    //     var options = new TypeConverterOptions { Formats = ["yyyy-MM-dd HH:mm:ss"] };
    //     csvText.Context.TypeConverterOptionsCache.AddOptions<DateTime>(options);
    //     csvText.Context.TypeConverterOptionsCache.AddOptions<DateTime?>(options);
    //     writer.Flush();

    //     text = File.ReadAllText(newPath);
    //     reader = new StringReader(text);
    //     using var csv2 = new CsvReader(reader, configWrite);

    //     var newList = csv2.GetRecords<Event>().ToList();

    //     var newListIds = newList.Select(o => o.ID);
    //     var missingItems = oldEventList
    //         .Select(o => o.ID)
    //         .Where(o => !newListIds.Contains(o))
    //         .ToList();

    //     if (missingItems.Any())
    //     {
    //         throw new Exception("Yo!");
    //     }

    //     return newList;
    // }
    #endregion
}
