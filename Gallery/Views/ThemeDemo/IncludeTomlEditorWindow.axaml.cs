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
        // Avalonia 12: �����߹����� App ȫ�ֹҽӣ�AttachDeveloperTools����Window ���ٵ��� AttachDevTools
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
                SetStatus($"�ļ�������: {filePath}", true);
                return;
            }
            _filePath = filePath;
            var text = File.ReadAllText(filePath);
            if (_editorBox != null) _editorBox.Text = text;
            if (_filePathBlock != null) _filePathBlock.Text = filePath;
            SetStatus("�Ѽ���", false);
        }
        catch (Exception ex)
        {
            SetStatus($"����ʧ��: {ex.Message}", true);
        }
    }

    private void Save()
    {
        if (_filePath == null || _editorBox == null)
        {
            SetStatus("���ļ�", true);
            return;
        }
        try
        {
            File.WriteAllText(_filePath, _editorBox.Text ?? string.Empty);
            SetStatus("����ɹ�", false);
        }
        catch (Exception ex)
        {
            SetStatus($"����ʧ��: {ex.Message}", true);
        }
    }

    private void ValidateToml()
    {
        if (_editorBox == null)
        {
            SetStatus("������", true);
            return;
        }
        try
        {
            var doc = Tomlyn.Parsing.SyntaxParser.Parse(_editorBox.Text ?? string.Empty);
            if (doc.HasErrors)
            {
                SetStatus("�﷨����: " + string.Join("; ", doc.Diagnostics), true);
            }
            else
            {
                SetStatus("�﷨ͨ��", false);
            }
        }
        catch (Exception ex)
        {
            SetStatus($"У���쳣: {ex.Message}", true);
        }
    }

    private void SetStatus(string message, bool isError)
    {
        if (_statusBlock != null)
        {
            _statusBlock.Text = message;
            _statusBlock.Foreground = isError ? Brushes.Red : Brushes.Green;
        }
    }
}
