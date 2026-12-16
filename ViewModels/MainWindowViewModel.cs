using System;
using System.Threading.Tasks;
using EventTracker.Repositories;
using ReactiveUI;
using Repositories;

namespace EventTracker.ViewModels;

public class MainWindowViewModel : ViewModelBase
{
    private readonly IDatasource _datasource;
    private bool _isLoading = true;
    private bool _isDataReady;
    private bool _isLoadingIndeterminate = true;
    private double _loadingProgress;
    private string _loadingMessage = "Loading Settings.json...";

    public MainWindowViewModel(IDatasource datasource)
    {
        _datasource = datasource;
        PeopleManager.Initialize(datasource);
    }

    public MoviesViewModel MoviesViewModel { get; private set; } = null!;
    public StandupViewModel StandupViewModel { get; private set; } = null!;
    public TheatreViewModel TheatreViewModel { get; private set; } = null!;
    public MusicViewModel MusicViewModel { get; private set; } = null!;
    public WorkViewModel WorkViewModel { get; private set; } = null!;
    public BooksViewModel BooksViewModel { get; private set; } = null!;
    public ComicsViewModel ComicsViewModel { get; private set; } = null!;
    public GamesViewModel GamesViewModel { get; private set; } = null!;
    public TVShowsViewModel TVShowsViewModel { get; private set; } = null!;
    public ClipsViewModel ClipsViewModel { get; private set; } = null!;
    public SongsViewModel SongsViewModel { get; private set; } = null!;
    public ZooViewModel ZooViewModel { get; private set; } = null!;
    public MagazinesViewModel MagazinesViewModel { get; private set; } = null!;
    public BoardgamesViewModel BoardgamesViewModel { get; private set; } = null!;
    public DnDViewModel DnDViewModel { get; private set; } = null!;
    public ClassicalViewModel ClassicalViewModel { get; private set; } = null!;
    public PaintingsViewModel PaintingsViewModel { get; private set; } = null!;
    public PinballViewModel PinballViewModel { get; private set; } = null!;
    public PeopleViewModel PeopleViewModel { get; private set; } = null!;
    public ConcertsViewModel ConcertsViewModel { get; private set; } = null!;
    public LocationsViewModel LocationsViewModel { get; private set; } = null!;
    public AdventuresViewModel AdventuresViewModel { get; private set; } = null!;
    public TimelineViewModel TimelineViewModel { get; private set; } = null!;
    public CurrentWeekViewModel CurrentWeekViewModel { get; private set; } = null!;
    public CurrentMonthViewModel CurrentMonthViewModel { get; private set; } = null!;
    public CurrentYearViewModel CurrentYearViewModel { get; private set; } = null!;
    public MemoriesViewModel MemoriesViewModel { get; private set; } = null!;
    public YearlyTrendsViewModel YearlyTrendsViewModel { get; private set; } = null!;
    public YearlyTrendsSettingsViewModel YearlyTrendsSettingsViewModel { get; private set; } = null!;
    public ItemCategoriesSettingsViewModel ItemCategoriesSettingsViewModel { get; private set; } = null!;
    public ApiIntegrationsSettingsViewModel ApiIntegrationsSettingsViewModel { get; private set; } = null!;

    public bool IsLoading
    {
        get => _isLoading;
        private set => this.RaiseAndSetIfChanged(ref _isLoading, value);
    }

    public bool IsDataReady
    {
        get => _isDataReady;
        private set => this.RaiseAndSetIfChanged(ref _isDataReady, value);
    }

    public bool IsLoadingIndeterminate
    {
        get => _isLoadingIndeterminate;
        private set => this.RaiseAndSetIfChanged(ref _isLoadingIndeterminate, value);
    }

    public double LoadingProgress
    {
        get => _loadingProgress;
        private set => this.RaiseAndSetIfChanged(ref _loadingProgress, value);
    }

    public string LoadingMessage
    {
        get => _loadingMessage;
        private set => this.RaiseAndSetIfChanged(ref _loadingMessage, value);
    }

    public async Task InitializeAsync()
    {
        IsLoading = true;
        IsLoadingIndeterminate = true;
        LoadingProgress = 0;
        LoadingMessage = "Loading Settings.json...";

        await Settings.InitializeAsync();
        CreateFeatureViewModels();

        LoadingMessage = "Loading master cached data...";
        IsLoadingIndeterminate = false;

        var progress = new Progress<MasterCacheLoadProgress>(status =>
        {
            LoadingMessage = status.Message;
            LoadingProgress = status.TotalFiles == 0
                ? 100
                : status.FilesLoaded * 100d / status.TotalFiles;
        });

        await _datasource.InitializeAsync(progress);
        LoadingProgress = 100;
        LoadingMessage = "Master cache ready.";
    }

    private void CreateFeatureViewModels()
    {
        MoviesViewModel = new MoviesViewModel(_datasource, new MovieExternal());
        StandupViewModel = new StandupViewModel(_datasource, new StandupExternal());
        TheatreViewModel = new TheatreViewModel(_datasource);
        MusicViewModel = new MusicViewModel(_datasource, new MusicExternal());
        WorkViewModel = new WorkViewModel(_datasource);
        BooksViewModel = new BooksViewModel(_datasource, new BookExtetrnal());
        ComicsViewModel = new ComicsViewModel(_datasource, new ComicExtetrnal());
        GamesViewModel = new GamesViewModel(_datasource, new GameExtetrnal());
        TVShowsViewModel = new TVShowsViewModel(_datasource, new TVShowExternal());
        ClipsViewModel = new ClipsViewModel(_datasource, new ClipsExternal());
        SongsViewModel = new SongsViewModel(_datasource, new SongExternal());
        ZooViewModel = new ZooViewModel(_datasource);
        MagazinesViewModel = new MagazinesViewModel(_datasource);
        BoardgamesViewModel = new BoardgamesViewModel(_datasource);
        DnDViewModel = new DnDViewModel(_datasource);
        ClassicalViewModel = new ClassicalViewModel(_datasource, new ClassicalExternal());
        PaintingsViewModel = new PaintingsViewModel(_datasource);
        PinballViewModel = new PinballViewModel(_datasource);
        PeopleViewModel = new PeopleViewModel(_datasource);
        ConcertsViewModel = new ConcertsViewModel(_datasource);
        LocationsViewModel = new LocationsViewModel(_datasource);
        AdventuresViewModel = new AdventuresViewModel(_datasource);
        TimelineViewModel = new TimelineViewModel(_datasource);
        CurrentWeekViewModel = new CurrentWeekViewModel(_datasource);
        CurrentMonthViewModel = new CurrentMonthViewModel(_datasource);
        CurrentYearViewModel = new CurrentYearViewModel(_datasource);
        MemoriesViewModel = new MemoriesViewModel(_datasource);
        YearlyTrendsViewModel = new YearlyTrendsViewModel(_datasource);
        YearlyTrendsSettingsViewModel = new YearlyTrendsSettingsViewModel();
        ItemCategoriesSettingsViewModel = new ItemCategoriesSettingsViewModel();
        ApiIntegrationsSettingsViewModel = new ApiIntegrationsSettingsViewModel();

        this.RaisePropertyChanged(nameof(MoviesViewModel));
        this.RaisePropertyChanged(nameof(StandupViewModel));
        this.RaisePropertyChanged(nameof(TheatreViewModel));
        this.RaisePropertyChanged(nameof(MusicViewModel));
        this.RaisePropertyChanged(nameof(WorkViewModel));
        this.RaisePropertyChanged(nameof(BooksViewModel));
        this.RaisePropertyChanged(nameof(ComicsViewModel));
        this.RaisePropertyChanged(nameof(GamesViewModel));
        this.RaisePropertyChanged(nameof(TVShowsViewModel));
        this.RaisePropertyChanged(nameof(ClipsViewModel));
        this.RaisePropertyChanged(nameof(SongsViewModel));
        this.RaisePropertyChanged(nameof(ZooViewModel));
        this.RaisePropertyChanged(nameof(MagazinesViewModel));
        this.RaisePropertyChanged(nameof(BoardgamesViewModel));
        this.RaisePropertyChanged(nameof(DnDViewModel));
        this.RaisePropertyChanged(nameof(ClassicalViewModel));
        this.RaisePropertyChanged(nameof(PaintingsViewModel));
        this.RaisePropertyChanged(nameof(PinballViewModel));
        this.RaisePropertyChanged(nameof(PeopleViewModel));
        this.RaisePropertyChanged(nameof(ConcertsViewModel));
        this.RaisePropertyChanged(nameof(LocationsViewModel));
        this.RaisePropertyChanged(nameof(AdventuresViewModel));
        this.RaisePropertyChanged(nameof(TimelineViewModel));
        this.RaisePropertyChanged(nameof(CurrentWeekViewModel));
        this.RaisePropertyChanged(nameof(CurrentMonthViewModel));
        this.RaisePropertyChanged(nameof(CurrentYearViewModel));
        this.RaisePropertyChanged(nameof(MemoriesViewModel));
        this.RaisePropertyChanged(nameof(YearlyTrendsViewModel));
        this.RaisePropertyChanged(nameof(YearlyTrendsSettingsViewModel));
        this.RaisePropertyChanged(nameof(ItemCategoriesSettingsViewModel));
        this.RaisePropertyChanged(nameof(ApiIntegrationsSettingsViewModel));
    }

    public void BeginLoading(string message)
    {
        IsLoading = true;
        IsDataReady = false;
        IsLoadingIndeterminate = true;
        LoadingMessage = message;
    }

    public void CompleteLoading()
    {
        IsLoading = false;
        IsDataReady = true;
        IsLoadingIndeterminate = false;
        LoadingProgress = 100;
        LoadingMessage = string.Empty;
    }
}
