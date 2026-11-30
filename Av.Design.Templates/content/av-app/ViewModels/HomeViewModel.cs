using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvApp.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    [ObservableProperty]
    private string _lastAction = "（尚未点击）";

    [ObservableProperty]
    private bool _isLoadingPrimary;

    /// <summary>点击日志（最新在前）。</summary>
    public ObservableCollection<string> Log { get; } = new();

    [RelayCommand]
    private void Act(string? name)
    {
        if (string.IsNullOrEmpty(name)) return;
        LastAction = $"点击了 {name} 按钮";
        Log.Insert(0, $"{DateTime.Now:HH:mm:ss}  {name}");
    }

    [RelayCommand]
    private void ToggleLoading()
    {
        IsLoadingPrimary = !IsLoadingPrimary;
    }
}
