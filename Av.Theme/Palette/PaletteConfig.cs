namespace Av.Theme.Palettes;

/// <summary>
/// 调色板生成配置（可选扩展点）。
/// 可自定义 Light / Dark 模式下的 10 阶明度分布（对应 50..900）。
/// </summary>
public sealed class PaletteConfig
{
    /// <summary>
    /// Light 模式自定义 L 分布（长度必须=10，对应 50..900)。为 null 则使用默认数组。
    /// </summary>
    public double[]? LightDistribution { get; set; }
    /// <summary>
    /// Dark 模式自定义 L 分布（长度必须=10）。为 null 则使用默认数组。
    /// </summary>
    public double[]? DarkDistribution { get; set; }
}
