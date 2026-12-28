using System;
using Avalonia.Interactivity;

namespace Av.DatePicker.Events;

/// <summary>
/// 文本解析失败事件参数（<see cref="Av.DatePicker.Controls.AvDatePicker.ParseError"/>）。
/// <para>详见 <c>Av.DatePicker.md</c> §4.1。</para>
/// </summary>
public class ParseErrorEventArgs : RoutedEventArgs
{
    /// <summary>待解析的文本。</summary>
    public string InputText { get; }

    /// <summary>解析失败的 <c>Format</c>。</summary>
    public string Format { get; }

    /// <summary>错误描述。</summary>
    public string ErrorMessage { get; }

    /// <summary>原始异常。</summary>
    public Exception Exception { get; }

    /// <summary>
    /// 初始化 <see cref="ParseErrorEventArgs"/> 实例。
    /// </summary>
    /// <param name="routedEvent">触发的路由事件。</param>
    /// <param name="source">事件源。</param>
    /// <param name="inputText">待解析的文本。</param>
    /// <param name="format">解析失败所用的格式串。</param>
    /// <param name="errorMessage">错误描述。</param>
    /// <param name="exception">原始异常。</param>
    public ParseErrorEventArgs(
        RoutedEvent routedEvent,
        object? source,
        string inputText,
        string format,
        string errorMessage,
        Exception exception)
        : base(routedEvent, source)
    {
        InputText = inputText;
        Format = format;
        ErrorMessage = errorMessage;
        Exception = exception;
    }
}
