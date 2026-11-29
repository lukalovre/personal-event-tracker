using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Repositories;

namespace EventTracker.ViewModels;

public class Settings
{
    public string DatasourcePath { get; set; } = string.Empty;

    public Dictionary<string, ItemSettingsJson> ItemSettings { get; set; } = [];
    public YearlyTrendsSettings YearlyTrends { get; set; } = new();

    private static readonly JsonSerializerSettings _jsonSettings = new()
    {
        NullValueHandling = NullValueHandling.Include,
        Formatting = Formatting.Indented,
    };

    private static Settings? _instance;
    private static readonly object _initializationLock = new();
    private static readonly SemaphoreSlim _saveLock = new(1, 1);
    private static Task? _initializationTask;
    internal static event Action? Saved;

    public static Settings Instance
    {
        get
        {
            _instance ??= Load();
            return _instance;
        }
    }

    internal static Task InitializeAsync()
    {
        lock (_initializationLock)
        {
            return _initializationTask ??= Task.Run(() => _instance ??= Load());
        }
    }

    private static Settings Load()
    {
        if (!File.Exists(Paths.SettingsFilePath))
        {
            File.WriteAllText(Paths.SettingsFilePath, JsonConvert.SerializeObject(new Settings(), _jsonSettings));
        }

        var settingsText = File.ReadAllText(Paths.SettingsFilePath);
        var settings = JsonConvert.DeserializeObject<Settings>(settingsText) ?? new Settings();
        settings.YearlyTrends ??= new YearlyTrendsSettings();
        settings.YearlyTrends.Normalize();
        return settings;
    }

    internal static async Task SaveAsync()
    {
        await _saveLock.WaitAsync();
        try
        {
            await Task.Run(() =>
            {
                var text = JsonConvert.SerializeObject(Instance, Formatting.Indented);
                File.WriteAllText(Paths.SettingsFilePath, text);
            });
        }
        finally
        {
            _saveLock.Release();
        }

        Saved?.Invoke();
    }

    internal ItemSettings GetItemSettigns<T>()
    {
        var itemTypeName = typeof(T).Name;

        if (!ItemSettings.TryGetValue(itemTypeName, out var result))
        {
            return new();
        }

        return new ItemSettings
        {
            PlatformTypes = ConvertPlatformTypes(itemTypeName),
            AmountToMinutesModifier = result.AmountToMinutesModifier,
            AmountVerb = result.AmountVerb,
            DateTimeFilter = ConvertDateTimeFilter(result.DateTimeFilter),
            IsRelativeDateTimeFilter = result.DateTimeFilter == "-24",
            DefaultAddAmount = result.DefaultAddAmount,
            DefaultNewItemBookmarked = result.DefaultNewItemBookmarked,
            DefaultNewItemChapter = result.DefaultNewItemChapter,
            ShowChapterInNewEvent = result.ShowChapterInNewEvent,
            ShowRatingInNewEvent = result.ShowRatingInNewEvent,
            ShowDateInNewEvent = result.ShowDateInNewEvent,
            ShowAmountInNewEvent = result.ShowAmountInNewEvent,
            ShowBookmarkedInNewEvent = result.ShowBookmarkedInNewEvent,
            ShowCompletedInNewEvent = result.ShowCompletedInNewEvent,
            ShowPlatformInNewEvent = result.ShowPlatformInNewEvent,
            ShowCommentInNewEvent = result.ShowCommentInNewEvent,
            ShowPeopleInNewEvent = result.ShowPeopleInNewEvent,
            ShowChapterInEvent = result.ShowChapterInEvent,
            ShowRatingInEvent = result.ShowRatingInEvent,
            ShowDateInEvent = result.ShowDateInEvent,
            ShowAmountInEvent = result.ShowAmountInEvent,
            ShowBookmarkedInEvent = result.ShowBookmarkedInEvent,
            ShowCompletedInEvent = result.ShowCompletedInEvent,
            ShowPlatformInEvent = result.ShowPlatformInEvent,
            ShowCommentInEvent = result.ShowCommentInEvent,
            ShowPeopleInEvent = result.ShowPeopleInEvent,
            DefaultNewItemCompleted = result.DefaultNewItemCompleted,
            DefaultNewItemPlatform = result.DefaultNewItemPlatform,
            DefaultNewItemRating = result.DefaultNewItemRating,
            IsFullAmountDefaultValue = result.IsFullAmountDefaultValue,
            NewItemAmountOverride = result.NewItemAmountOverride,
            AmountType = result.AmountType,
            ShowYearFilter = result.ShowYearFilter
        };
    }

    private static DateTime? ConvertDateTimeFilter(string dateTimeFilter)
    {
        return dateTimeFilter switch
        {
            "min" => DateTime.MinValue,
            "-24" => DateTime.Now.AddHours(-24),
            _ => null
        };
    }

    private static ObservableCollection<string> ConvertPlatformTypes(string itemTypeName)
    {
        return itemTypeName switch
        {
            "Game" => new(Enum.GetValues<eGamePlatformTypes>().Cast<eGamePlatformTypes>().Select(v => v.ToString())),
            "Music" => new(Enum.GetValues<eMusicPlatformType>().Cast<eMusicPlatformType>().Select(v => v.ToString())),
            "Song" => new(Enum.GetValues<eMusicPlatformType>().Cast<eMusicPlatformType>().Select(v => v.ToString())),
            "Classical" => new(Enum.GetValues<eMusicPlatformType>().Cast<eMusicPlatformType>().Select(v => v.ToString())),
            _ => []
        };
    }
}