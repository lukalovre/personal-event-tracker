using System.Reactive;
using System.Threading.Tasks;
using EventTracker.Repositories.External;
using ReactiveUI;

namespace EventTracker.ViewModels;

public class ApiIntegrationsSettingsViewModel : ViewModelBase
{
    private string _openLibraryEmail = OpenLibrary.GetContactEmail();

    public ApiIntegrationsSettingsViewModel()
    {
        Save = ReactiveCommand.CreateFromTask(SaveAction);
    }

    public ReactiveCommand<Unit, Unit> Save { get; }

    public string OpenLibraryEmail
    {
        get => _openLibraryEmail;
        set => this.RaiseAndSetIfChanged(ref _openLibraryEmail, value);
    }

    private Task SaveAction()
    {
        return OpenLibrary.SaveContactEmailAsync(OpenLibraryEmail);
    }
}
