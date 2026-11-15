using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AircraftViewer.Features.FlightInfo;

public partial class FlightInfoView : UserControl
{
    public FlightInfoView()
    {
        InitializeComponent();
    }

    private void OnPhotoClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not FlightInfoViewModel { PhotoLink: { } url }) return;

        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // No default browser: the credit text still names the source.
        }
    }
}
