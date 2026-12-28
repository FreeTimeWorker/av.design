using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Av.Alert.Enums;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.Alert.Controls;

/// <summary>
/// AvResult 交互逻辑（§6 模板装配 / §7 伪类维护 / EffectiveIcon 派生）。
/// </summary>
public partial class AvResult
{
    private Path? _partIcon;

    #region OnApplyTemplate

    /// <summary>
    /// 应用控件模板：定位图标部件并刷新有效图标几何。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        // §6.4：仅 PART_Icon 有逻辑依赖（写 Data，EffectiveIcon）
        _partIcon = e.NameScope.Find<Path>(ResultParts.Icon);

        RefreshIcon();
    }

    #endregion

    #region EffectiveIcon（§2.2 / §6.2）

    /// <summary>
    /// 有效图标几何：<c>Icon ?? StatusDefaultGeometry(Status)</c>。
    /// 自定义图标（<see cref="Icon"/>）非空时覆盖 Status 默认几何；颜色仍跟随 Status。
    /// </summary>
    public Geometry EffectiveIcon => Icon ?? StatusGeometry(Status);

    /// <summary>Status → 默认大图标几何（§6.3 常量表，语义不得变）。</summary>
    private static Geometry StatusGeometry(ResultStatus status) => status switch
    {
        ResultStatus.Success => AvResultIcons.Success,
        ResultStatus.Info => AvResultIcons.Info,
        ResultStatus.Warning => AvResultIcons.Warning,
        ResultStatus.Error => AvResultIcons.Error,
        ResultStatus.NotFound404 => AvResultIcons.NotFound404,
        _ => AvResultIcons.ServerError500,
    };

    #endregion

    #region 属性联动（§7.3）

    /// <summary>Status / Icon 变化 → 刷新互斥伪类 + PART_Icon.Data（EffectiveIcon）。</summary>
    private void OnStatusOrIconChanged()
    {
        UpdatePseudoClasses();
        RefreshIcon();
    }

    /// <summary>将 EffectiveIcon 写入 PART_Icon.Data。</summary>
    private void RefreshIcon()
    {
        if (_partIcon is null)
        {
            return;
        }

        _partIcon.Data = EffectiveIcon;
    }

    /// <summary>伪类维护（§7.2，10 个；状态伪类互斥，同一时刻仅一个为 true）。</summary>
    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":status-success", Status == ResultStatus.Success);
        PseudoClasses.Set(":status-info", Status == ResultStatus.Info);
        PseudoClasses.Set(":status-warning", Status == ResultStatus.Warning);
        PseudoClasses.Set(":status-error", Status == ResultStatus.Error);
        PseudoClasses.Set(":status-404", Status == ResultStatus.NotFound404);
        PseudoClasses.Set(":status-500", Status == ResultStatus.ServerError500);
        PseudoClasses.Set(":has-custom-icon", Icon != null);
        PseudoClasses.Set(":has-title", Title != null);
        PseudoClasses.Set(":has-description", Description != null);
        PseudoClasses.Set(":has-extra", Extra != null);
        SyncAutomationLabels();
    }

    #endregion
}
