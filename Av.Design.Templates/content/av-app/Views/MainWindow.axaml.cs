using Avalonia.Controls;
using AvApp.ViewModels;

namespace AvApp.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();
    }
}
