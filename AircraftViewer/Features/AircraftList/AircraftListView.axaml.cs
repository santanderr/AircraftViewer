using Avalonia.Controls;
using Avalonia.Input;

namespace AircraftViewer.Features.AircraftList;

public partial class AircraftListView : UserControl
{
    public AircraftListView()
    {
        InitializeComponent();
    }

    public void FocusSearch()
    {
        SearchBox.Focus();
        SearchBox.SelectAll();
    }

    // Escape clears the search first. With nothing to clear it goes on to the window, which closes the card.
    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || string.IsNullOrEmpty(SearchBox.Text)) return;

        SearchBox.Clear();
        e.Handled = true;
    }
}
