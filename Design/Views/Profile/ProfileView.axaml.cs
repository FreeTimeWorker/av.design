using Avalonia.Controls;
using Avalonia.Interactivity;
using Design.State;

namespace Design.Views.Profile;

public partial class ProfileView : UserControl
{
    public ProfileView()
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
