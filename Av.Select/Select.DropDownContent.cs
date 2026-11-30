using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;

namespace Av.Select;

/// <summary>
/// Select 下拉让位（DropDownContent）扩展点（G1.2）：
/// DropDownContent 非空时 Popup 列表区让位给外部内容（如 AvSelectTable/AvSelectTree 面板），
/// 外壳保留触发框/筛选输入/选中状态机/弹层开关；置空时既有列表路径逐字节不变。
/// </summary>
public partial class Select
{
    #region DropDownContent 让位宿主

    private Border? _popupBorder;
    private ScrollViewer? _popupScrollViewer;
    private ContentPresenter? _dropDownContentPresenter;
    private bool _isDropDownContentMode;

    /// <summary>是否处于让位模式（DropDownContent 非空）。</summary>
    private bool IsDropDownContentMode => DropDownContent != null;

    /// <summary>
    /// 让位宿主交换：DropDownContent 非空 → Popup 内原 ScrollViewer（列表区）被 ContentPresenter 替换以承载外部内容
    /// （DropDownContentTemplate 可包装）；置空 → 还原 ScrollViewer 并重新装配列表。
    /// 仅在模板已应用（宿主控件就位）时执行；OnApplyTemplate 末尾统一调用一次。
    /// </summary>
    private void UpdateDropDownContentHost()
    {
        if (_popupBorder == null || _popupScrollViewer == null) return;

        if (DropDownContent == null)
        {
            if (_isDropDownContentMode)
            {
                // 退出让位：还原列表 ScrollViewer 并恢复装配（ItemTemplate/ItemsSource）
                _popupBorder.Child = _popupScrollViewer;
                _dropDownContentPresenter = null;
                _isDropDownContentMode = false;
                DetachHostFromContent(_hostedContentObject);
                _hostedContentObject = null;
                UpdateItemTemplate();
                UpdateItemsControlItems();
            }
            return;
        }

        if (!_isDropDownContentMode)
        {
            // 进入让位：ContentPresenter 替换 ScrollViewer（双向 Stretch，与既有 ScrollViewer 测量语义一致）
            _dropDownContentPresenter = new ContentPresenter
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            _popupBorder.Child = _dropDownContentPresenter;
            _isDropDownContentMode = true;
        }

        try
        {
            // 宿主注入随内容切换迁移：旧内容清除、新内容（控件形态）挂载 Select.Host 指向外壳
            if (!ReferenceEquals(_hostedContentObject, DropDownContent))
            {
                DetachHostFromContent(_hostedContentObject);
                AttachHostToContent(DropDownContent);
                _hostedContentObject = DropDownContent;
            }
            _dropDownContentPresenter!.Content = DropDownContent;
            _dropDownContentPresenter.ContentTemplate = DropDownContentTemplate;
        }
        catch
        {
            // 内容宿主失败（如内容已挂到其它父级）：回退列表路径，避免静默悬空
            _popupBorder.Child = _popupScrollViewer;
            _dropDownContentPresenter = null;
            _isDropDownContentMode = false;
            DetachHostFromContent(_hostedContentObject);
            _hostedContentObject = null;
        }
    }

    private object? _hostedContentObject;

    /// <summary>把 Select.Host 附加属性注入到内容控件上（回调注入通道，§18#1/#11——面板经 Select.GetHost 取外壳）。</summary>
    private void AttachHostToContent(object? content)
    {
        if (content is Control control)
        {
            SetHost(control, this);
        }
    }

    private static void DetachHostFromContent(object? content)
    {
        if (content is Control control && GetHost(control) != null)
        {
            SetHost(control, null);
        }
    }

    /// <summary>OnApplyTemplate（含重模板）后把让位宿主重置到全新模板实例上再执行交换。</summary>
    private void ResetDropDownContentHost()
    {
        _isDropDownContentMode = false;
        _dropDownContentPresenter = null;
        UpdateDropDownContentHost();
    }

    #endregion
}
