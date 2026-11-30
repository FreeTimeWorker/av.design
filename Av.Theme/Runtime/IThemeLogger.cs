namespace Av.Theme.Runtime;

/// <summary>
/// 主题日志接口。用于向宿主输出调试 / 信息 / 警告 / 错误日志。
/// 可由应用侧实现接入任意日志框架（Serilog / NLog / ILogger 等）。
/// </summary>
public interface IThemeLogger
{
    /// <summary>调试级别日志（高频细节）。</summary>
    void Debug(string message);
    /// <summary>普通信息日志。</summary>
    void Info(string message);
    /// <summary>警告日志（非致命问题，如资源未解析）。</summary>
    void Warn(string message);
    /// <summary>错误日志（会影响功能的异常）。</summary>
    void Error(string message);
}

/// <summary>
/// 空实现日志器（默认）。不输出任何内容，避免在未设置日志器时产生控制台噪声。
/// </summary>
internal sealed class NullThemeLogger : IThemeLogger
{
    /// <summary>单例实例。</summary>
    public static readonly NullThemeLogger Instance = new();
    private NullThemeLogger() { }
    public void Debug(string message) { /* 忽略 */ }
    public void Info(string message) { /* 忽略 */ }
    public void Warn(string message) { /* 忽略 */ }
    public void Error(string message) { /* 忽略 */ }
}
