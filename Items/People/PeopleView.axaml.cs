using Avalonia.Controls;
using EventTracker.ViewModels;

namespace EventTracker.Views;

public partial class PeopleView : UserControl
{
    public PeopleView()
    {
        ViewHelper.AddConverters(Resources);
        InitializeComponent();
    }

    private async void PeopleTabControl_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.Source != sender
            || sender is not TabControl { SelectedItem: TabItem selectedTab }
            || DataContext is not PeopleViewModel viewModel)
        {
            return;
        }

        await viewModel.LoadGridOnSelectionAsync(selectedTab.Header?.ToString());
    }
}
