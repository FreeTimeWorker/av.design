using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.Input;

namespace AvGallery.Views.ButtonDemo;

public class ButtonDemoViewModel : INotifyPropertyChanged
{
    private string _lastAction = "(no action yet)";
    public string LastAction { get => _lastAction; set { if (_lastAction!=value){ _lastAction=value; OnPropertyChanged(); } } }

    private bool _isLoadingPrimary;
    public bool IsLoadingPrimary { get => _isLoadingPrimary; set { if (_isLoadingPrimary!=value){ _isLoadingPrimary=value; OnPropertyChanged(); } } }

    public ObservableCollection<string> Log { get; } = new();

    public Bitmap? ImageIconSource { get; }

    public ICommand PrimaryCommand { get; }
    public ICommand DangerCommand { get; }
    public ICommand ToggleLoadingCommand { get; }
    public ICommand SecondaryCommand { get; }

    public ButtonDemoViewModel()
    {
        try
        {
            var uri = new Uri("avares://AvGallery/Assets/avalonia-logo.ico");
            var stream = AssetLoader.Open(uri);
            ImageIconSource = new Bitmap(stream);
        }
        catch
        {
            ImageIconSource = null;
        }

        PrimaryCommand = new RelayCommand(() => Record("Primary Command Executed"));
        SecondaryCommand = new RelayCommand(() => Record("Secondary Command Executed"));
        DangerCommand = new RelayCommand(() => Record("Danger Action Confirmed"));
        ToggleLoadingCommand = new RelayCommand(() => { IsLoadingPrimary = !IsLoadingPrimary; Record(IsLoadingPrimary ? "Entered Loading" : "Exited Loading"); });
    }

    private void Record(string msg)
    {
        LastAction = msg;
        Log.Insert(0, $"{DateTime.Now:HH:mm:ss} - {msg}");
        while (Log.Count > 50) Log.RemoveAt(Log.Count - 1);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
