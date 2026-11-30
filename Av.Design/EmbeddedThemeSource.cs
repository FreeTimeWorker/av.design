using System;
using System.IO;

namespace Av.Design;

/// <summary>
/// 默认主题源：把打包时嵌入的 Themes/ 目录（keys.toml + tokens/*.toml）物化到
/// %TEMP%\Av.Design\&lt;版本&gt; 下，供 ThemeBuilder / AnimationBootstrap 的既有文件路径管线使用。
/// 不写入应用目录（避免 Program Files 等只读部署目录失败）。
/// </summary>
internal static class EmbeddedThemeSource
{
    private const string LinkMarker = ".ThemeSrc.";
    private static readonly string VersionTag = typeof(EmbeddedThemeSource).Assembly.GetName().Version?.ToString() ?? "0.0.0";
    private static readonly object Gate = new();
    private static string? _materialized;

    /// <summary>物化默认主题树，返回 keys.toml 绝对路径。幂等：同版本只写一次。</summary>
    public static string EnsureMaterialized()
    {
        lock (Gate)
        {
            if (_materialized != null) return _materialized;

            var dir = Path.Combine(Path.GetTempPath(), "Av.Design", VersionTag);
            var rootKeys = Path.Combine(dir, "keys.toml");

            // 版本变化后目录残留旧文件：整体重建保证与嵌入内容一致。
            if (!File.Exists(rootKeys))
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
                Directory.CreateDirectory(dir);
                WriteEmbedded(dir);
            }

            _materialized = rootKeys;
            return rootKeys;
        }
    }

    private static void WriteEmbedded(string dir)
    {
        var asm = typeof(EmbeddedThemeSource).Assembly;
        var written = 0;
        foreach (var name in asm.GetManifestResourceNames())
        {
            var i = name.IndexOf(LinkMarker, StringComparison.Ordinal);
            if (i < 0) continue;
            var rel = name[(i + LinkMarker.Length)..];
            // 嵌入仅 *.toml：扩展名点号与目录分隔点号混用，先摘掉 .toml 再还原目录。
            if (!rel.EndsWith(".toml", StringComparison.OrdinalIgnoreCase)) continue;
            rel = rel[..^".toml".Length].Replace('.', Path.DirectorySeparatorChar) + ".toml";
            using var stream = asm.GetManifestResourceStream(name);
            if (stream == null) continue;
            var full = Path.Combine(dir, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            using var fs = File.Create(full);
            stream.CopyTo(fs);
            written++;
        }
        if (written == 0 || !File.Exists(Path.Combine(dir, "keys.toml")))
            throw new InvalidOperationException("默认主题资源未嵌入（EmbeddedThemeSource）：打包工程缺少 Themes/** 的 EmbeddedResource。");
    }
}
