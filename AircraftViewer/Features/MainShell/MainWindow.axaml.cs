using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace AircraftViewer.Features.MainShell;

public partial class MainWindow : Window
{
    // Below this width the sidebar and the flight card leave too little of the map.
    public const double CompactWidth = 900;

    private bool _sidebarClosedByResize;

    public MainWindow()
    {
        InitializeComponent();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ClientSizeProperty)
        {
            var (oldSize, newSize) = change.GetOldAndNewValue<Size>();
            OnWidthChanged(oldSize.Width, newSize.Width);
        }
    }

    // Closes the sidebar when the window becomes narrow and brings it back when there is room again,
    // unless the user has closed or opened it themselves in the meantime.
    private void OnWidthChanged(double oldWidth, double newWidth)
    {
        if (DataContext is not MainWindowViewModel viewModel) return;

        var wasCompact = oldWidth is > 0 and < CompactWidth;
        var isCompact = newWidth < CompactWidth;
        if (wasCompact == isCompact) return;

        if (isCompact && viewModel.IsSidebarOpen)
        {
            viewModel.IsSidebarOpen = false;
            _sidebarClosedByResize = true;
        }
        else if (!isCompact && _sidebarClosedByResize)
        {
            viewModel.IsSidebarOpen = true;
            _sidebarClosedByResize = false;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || DataContext is not MainWindowViewModel viewModel) return;

        // Command on macOS, Control elsewhere.
        var command = PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;
        var hasCommand = e.KeyModifiers.HasFlag(command);

        switch (e.Key)
        {
            case Key.F when hasCommand:
                viewModel.IsSidebarOpen = true;
                AircraftList.FocusSearch();
                break;
            case Key.B when hasCommand:
                viewModel.IsSidebarOpen = !viewModel.IsSidebarOpen;
                break;
            case Key.OemPlus or Key.Add when hasCommand:
                viewModel.Map.ZoomInCommand.Execute(null);
                break;
            case Key.OemMinus or Key.Subtract when hasCommand:
                viewModel.Map.ZoomOutCommand.Execute(null);
                break;
            case Key.F5:
                viewModel.Map.LoadThisAreaCommand.Execute(null);
                break;
            case Key.Escape:
                viewModel.FlightInfo.CloseCommand.Execute(null);
                break;
            default:
                return;
        }

        e.Handled = true;
    }
}
