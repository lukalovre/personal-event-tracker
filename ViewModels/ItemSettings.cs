using System;
using System.Collections.ObjectModel;

namespace EventTracker.ViewModels;

public record ItemSettings
{
    public int? NewItemAmountOverride { get; set; } = null;
    public int? DefaultNewItemChapter { get; set; } = 1;
    public bool ShowChapterInNewEvent { get; set; } = true;
    public bool ShowRatingInNewEvent { get; set; } = true;
    public bool ShowDateInNewEvent { get; set; } = true;
    public bool ShowAmountInNewEvent { get; set; } = true;
    public bool ShowBookmarkedInNewEvent { get; set; } = true;
    public bool ShowCompletedInNewEvent { get; set; } = true;
    public bool ShowPlatformInNewEvent { get; set; } = true;
    public bool ShowCommentInNewEvent { get; set; } = true;
    public bool ShowPeopleInNewEvent { get; set; } = true;
    public bool ShowChapterInEvent { get; set; } = true;
    public bool ShowRatingInEvent { get; set; } = true;
    public bool ShowDateInEvent { get; set; } = true;
    public bool ShowAmountInEvent { get; set; } = true;
    public bool ShowBookmarkedInEvent { get; set; } = true;
    public bool ShowCompletedInEvent { get; set; } = true;
    public bool ShowPlatformInEvent { get; set; } = true;
    public bool ShowCommentInEvent { get; set; } = true;
    public bool ShowPeopleInEvent { get; set; } = true;
    public bool DefaultNewItemCompleted { get; set; }
    public DateTime? DateTimeFilter { get; set; }
    public bool IsRelativeDateTimeFilter { get; set; }
    public int DefaultNewItemRating { get; set; } = 1;
    public int DefaultAddAmount { get; set; }
    public string DefaultNewItemPlatform { get; set; } = string.Empty;
    public string AmountVerb { get; set; } = "minutes";
    public ObservableCollection<string> PlatformTypes { get; set; } = [];
    public bool DefaultNewItemBookmarked { get; set; }
    public float AmountToMinutesModifier { get; set; } = 1f;
    public bool IsFullAmountDefaultValue { get; set; } = true;
    public eAmountType? AmountType { get; set; } = eAmountType.Minutes;
    public bool ShowYearFilter { get; set; } = true;
}