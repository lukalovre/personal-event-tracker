using System.Collections.Generic;
using System;
using System.Threading.Tasks;
using EventTracker.Models;
using EventTracker.Models.Interfaces;

namespace Repositories;

public sealed record MasterCacheLoadProgress(
    string Message,
    int FilesLoaded,
    int TotalFiles,
    int ItemsLoaded,
    int EventsLoaded
);

public interface IDatasource
{
    Task InitializeAsync(IProgress<MasterCacheLoadProgress> progress);

    void Add<T>(T item, Event e) where T : IItem;

    Task AddAsync<T>(T item, Event e) where T : IItem;

    List<T> GetList<T>(string type) where T : IItem;

    List<Event> GetEventList(string type);

    List<Event> GetEventListConvert<T>() where T : IItem;

    void MakeBackup(string path);

    void Update<T>(T item) where T : IItem;

    Task UpdateAsync<T>(T item) where T : IItem;
}
