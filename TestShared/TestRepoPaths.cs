using System;
using System.IO;

namespace Av.Tests.Common;

/// <summary>
/// 测试用仓库路径解析：从测试程序集输出目录逐级向上查找仓库自带的 Themes/keys.toml，
/// 取代测试里写死的本机绝对路径，保证任意机器与 CI 均可运行。
/// </summary>
public static class TestRepoPaths
{
    private static readonly Lazy<string> RepoRootLazy = new(FindRepoRoot);
    private static readonly Lazy<string> KeysTomlPathLazy =
        new(() => Path.Combine(RepoRoot, "Themes", "keys.toml"));

    /// <summary>仓库根目录绝对路径（包含 Themes/keys.toml 的目录）。</summary>
    public static string RepoRoot => RepoRootLazy.Value;

    /// <summary>仓库自带的 Themes/keys.toml 绝对路径。</summary>
    public static string KeysTomlPath => KeysTomlPathLazy.Value;

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Themes", "keys.toml")))
                return dir.FullName;
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException(
            $"未找到仓库根目录：从 '{AppContext.BaseDirectory}' 逐级向上均不存在 Themes/keys.toml。" +
            "请在仓库克隆目录内运行测试。");
    }
}
