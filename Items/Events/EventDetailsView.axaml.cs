using Avalonia.Controls;

namespace EventTracker.Views;

public partial class EventDetailsView : UserControl
{
    public EventDetailsView()
    {
        ViewHelper.AddConverters(Resources);
        InitializeComponent();
    }
}
