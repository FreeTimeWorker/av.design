using Avalonia.Controls;
using Avalonia.Interactivity;
using Design.State;

namespace Design.Views.SubPage;

public partial class SubPageView : UserControl
{
    public SubPageView()
    {
        InitializeComponent();
        Unloaded += OnUnloaded;
    }

    private void OnUnloaded(object? sender, RoutedEventArgs e)
    {
        if (DataContext is IStateful stateful && stateful.IsStatePersistent)
        {
            stateful.SaveState();
        }
    }
}
