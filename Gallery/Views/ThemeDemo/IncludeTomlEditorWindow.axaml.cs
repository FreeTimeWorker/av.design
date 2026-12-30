using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Tomlyn;
using Avalonia.Media;

namespace AvGallery.Views.ThemeDemo;

public partial class IncludeTomlEditorWindow : Window
{
    private TextBox? _editorBox;
    private TextBlock? _filePathBlock;
    private TextBlock? _statusBlock;
    private Button? _saveBtn;
    private Button? _closeBtn;
    private Button? _reloadBtn;
    private Button? _validateBtn;

    private string? _filePath;

    public IncludeTomlEditorWindow()
    {
        InitializeComponent();
        // Avalonia 12: 开发者工具由 App 全局挂接（AttachDeveloperTools），Window 不再单独 AttachDevTools
        WireEvents();
    }

    public IncludeTomlEditorWindow(string filePath) : this()
    {
        LoadFile(filePath);
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
        _editorBox = this.FindControl<TextBox>("EditorBox");
        _filePathBlock = this.FindControl<TextBlock>("FilePathBlock");
        _statusBlock = this.FindControl<TextBlock>("StatusBlock");
        _saveBtn = this.FindControl<Button>("SaveBtn");
        _closeBtn = this.FindControl<Button>("CloseBtn");
        _reloadBtn = this.FindControl<Button>("ReloadBtn");
        _validateBtn = this.FindControl<Button>("ValidateBtn");
    }

    private void WireEvents()
    {
        if (_saveBtn != null) _saveBtn.Click += (_, _) => Save();
        if (_closeBtn != null) _closeBtn.Click += (_, _) => Close();
        if (_reloadBtn != null) _reloadBtn.Click += (_, _) => { if (_filePath != null) LoadFile(_filePath); };
        if (_validateBtn != null) _validateBtn.Click += (_, _) => ValidateToml();
        this.AddHandler(KeyDownEvent, OnKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control) && e.Key == Key.S)
        {
            Save();
            e.Handled = true;
        }
    }

    public void LoadFile(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                SetStatus($"文件不存在: {filePath}", true);
                return;
            }
            _filePath = filePath;
            var text = File.ReadAllText(filePath);
            if (_editorBox != null) _editorBox.Text = text;
            if (_filePathBlock != null) _filePathBlock.Text = filePath;
            SetStatus("已加载", false);
        }
        catch (Exception ex)
        {
            SetStatus($"加载失败: {ex.Message}", true);
        }
    }

    private void Save()
    {
        if (_filePath == null || _editorBox == null)
        {
            SetStatus("无文件", true);
            return;
        }
        try
        {
            File.WriteAllText(_filePath, _editorBox.Text ?? string.Empty);
            SetStatus("保存成功", false);
        }
        catch (Exception ex)
        {
            SetStatus($"保存失败: {ex.Message}", true);
        }
    }

    private void ValidateToml()
    {
        if (_editorBox == null)
        {
            SetStatus("无内容", true);
            return;
        }
        try
        {
            var doc = Tomlyn.Parsing.SyntaxParser.Parse(_editorBox.Text ?? string.Empty);
            if (doc.HasErrors)
            {
                SetStatus("语法错误: " + string.Join("; ", doc.Diagnostics), true);
            }
            else
            {
                SetStatus("语法通过", false);
            }
        }
        catch (Exception ex)
        {
            SetStatus($"校验异常: {ex.Message}", true);
        }
    }

    private void SetStatus(string message, bool isError)
    {
        if (_statusBlock != null)
        {
            _statusBlock.Text = message;
            _statusBlock.Foreground = ResolveBrush(
                isError ? "Av.Brush.Error.500" : "Av.Brush.Success.500",
                isError
                    ? Color.FromArgb(0xFF, 0xDC, 0x26, 0x26)
                    : Color.FromArgb(0xFF, 0x16, 0xA3, 0x4A));
        }
    }

    private static IBrush ResolveBrush(string key, Color fallback)
    {
        if (Application.Current is { } app && app.TryFindResource(key, out var resource) && resource is IBrush brush)
            return brush;
        return new SolidColorBrush(fallback);
    }
}
