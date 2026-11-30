namespace Av.Switch.Enums;

/// <summary>
/// AvSwitch 尺寸变体。详细规格参见 <c>Av.Switch.md</c> §7.1。
/// </summary>
public enum SwitchSize
{
    /// <summary>小（Track 24×14，Thumb 12，字号 12，间距 6）。密集场景。</summary>
    SM,
    /// <summary>中（Track 36×20，Thumb 16，字号 14，间距 8，默认）。</summary>
    MD,
    /// <summary>大（Track 48×28，Thumb 22，字号 15，间距 10）。醒目场景。</summary>
    LG
}
