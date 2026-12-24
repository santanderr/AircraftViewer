using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Messaging;
using AircraftViewer.Common.Messages;

namespace AircraftViewer.Features.AircraftList;

public partial class AircraftListView : UserControl
{
    public AircraftListView()
    {
        InitializeComponent();

        // Show the row of an aircraft picked on the map. The list's own auto-scroll is off because
        // it would also jump back to the selection on every update, while the user is scrolling.
        WeakReferenceMessenger.Default.Register<AircraftListView, AircraftSelectedMessage>(this, (view, message) =>
        {
            if (message.Value is not null) Dispatcher.UIThread.Post(view.ScrollToSelection);
        });
    }

    public void FocusSearch()
    {
        SearchBox.Focus();
        SearchBox.SelectAll();
    }

    private void ScrollToSelection()
    {
        if (AircraftListBox.SelectedItem is { } row) AircraftListBox.ScrollIntoView(row);
    }

    // Escape clears the search first. With nothing to clear it goes on to the window, which closes the card.
    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || string.IsNullOrEmpty(SearchBox.Text)) return;

        SearchBox.Clear();
        e.Handled = true;
    }
}
