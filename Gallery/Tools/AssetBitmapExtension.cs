using System;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace AvGallery.Tools;

/// <summary>
/// 从 avares 资源加载位图的标记扩展：<c>{tools:AssetBitmap avares://AvGallery/Assets/xxx.png}</c>。
/// <para>Bitmap 仅有「string 文件路径 / Stream」两个构造（无 Uri 构造），avares:// 字符串
/// 直接 <c>x:Arguments</c> 传给 Bitmap 会按文件路径解析并抛 IOException；
/// 必须先经 <see cref="AssetLoader.Open(System.Uri)"/> 取流再构造
/// （与 ButtonDemoViewModel.ImageIconSource 的代码加载同路径）。</para>
/// </summary>
public sealed class AssetBitmapExtension
{
    public AssetBitmapExtension()
    {
    }

    public AssetBitmapExtension(string path)
    {
        Path = path;
    }

    /// <summary>avares:// 资源 URI（如 avares://AvGallery/Assets/jumao.png）。</summary>
    public string? Path { get; set; }

    public object ProvideValue(IServiceProvider serviceProvider)
    {
        if (string.IsNullOrWhiteSpace(Path))
        {
            throw new ArgumentException("AssetBitmap 需要 avares:// 资源 URI", nameof(Path));
        }

        using var stream = AssetLoader.Open(new Uri(Path!));
        return new Bitmap(stream);
    }
}
