using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvTimePanel 内部时间项数据模型。
/// <para>每项表示时/分/秒/AM-PM 列表中的一个可选项。</para>
/// <para>实现 <see cref="INotifyPropertyChanged"/> 以支持属性直接更新，避免替换对象导致的渲染问题。</para>
/// </summary>
public sealed class TimeItem : INotifyPropertyChanged
{
    private int _value;
    private string _displayText = string.Empty;
    private bool _isSelected;
    private bool _isDisabled;
    private TimeItemKind _kind;

    /// <summary>项值（小时 0-23 / 分钟 0-59 / 秒 0-59；AM/PM 列为 0 或 1）。</summary>
    public int Value
    {
        get => _value;
        init => _value = value;
    }

    /// <summary>显示文本（"00" / "01" / ... / "23" 或 "AM" / "PM"）。</summary>
    public string DisplayText
    {
        get => _displayText;
        init => _displayText = value;
    }

    /// <summary>是否被选中。</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>是否被禁用（超出 MinTime/MaxTime 或命中 DisabledTimes）。</summary>
    public bool IsDisabled
    {
        get => _isDisabled;
        init => _isDisabled = value;
    }

    /// <summary>项类型。</summary>
    public TimeItemKind Kind
    {
        get => _kind;
        init => _kind = value;
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

/// <summary>
/// TimeItem 类型枚举。
/// </summary>
public enum TimeItemKind
{
    /// <summary>小时项。</summary>
    Hour = 0,

    /// <summary>分钟项。</summary>
    Minute = 1,

    /// <summary>秒项。</summary>
    Second = 2,

    /// <summary>AM/PM 项。</summary>
    AmPm = 3,
}