using Avalonia.Controls;
using Avalonia.Controls.Selection;
using EventTracker.ViewModels;
using System.Linq;

namespace EventTracker.Views;

public partial class MemoriesView : UserControl
{
    public MemoriesView()
    {
        ViewHelper.AddConverters(Resources);
        InitializeComponent();
    }

    private void OnGridSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.OfType<MemoryGridItem>().FirstOrDefault() is { } item
            && DataContext is MemoriesViewModel viewModel)
        {
            viewModel.ShowEventDetails(item);
        }
    }
}
