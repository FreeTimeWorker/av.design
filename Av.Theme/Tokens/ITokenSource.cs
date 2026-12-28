namespace Av.Theme.Tokens;

/// <summary>
/// Abstraction for providing keys.toml content (file, embedded resource, string etc.).
/// keys.toml 内容提供抽象：可来自文件、内嵌资源、内存字符串等。
/// </summary>
public interface ITokenSource
{
    /// <summary>
    /// 获取 keys.toml 原始文本内容。
    /// </summary>
    string GetContent();
}

/// <summary>
/// 从磁盘文件加载 keys.toml 内容的实现。
/// </summary>
public sealed class FileTokenSource : ITokenSource
{
    private readonly string _path; // 文件路径
    /// <summary>
    /// 创建以指定磁盘路径为来源的实例。
    /// </summary>
    /// <param name="path">keys.toml 文件路径。</param>
    public FileTokenSource(string path) => _path = path;
    /// <summary>
    /// 读取构造时传入路径的 keys.toml 全文（按 UTF-8 读取、自动识别 BOM）。
    /// 每次调用都重新读盘、不做缓存，因此外部改文件后再调用即可拿到新内容；
    /// 文件缺失或不可读时直接抛 <see cref="System.IO.File.ReadAllText(string)"/> 的异常（FileNotFoundException / IOException 等），本类不兜底。
    /// </summary>
    public string GetContent() => System.IO.File.ReadAllText(_path);
}
