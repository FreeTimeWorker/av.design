namespace Av.Select;

/// <summary>
/// 下拉面板契约：实现此接口的控件可作为 Select.DropDownContent 挂载（AvSelectTable / AvSelectTree 等）。
/// 面板不拥有选中状态机——「用户选了哪个数据对象」通过调用外壳公共 API
/// （SelectSingleItem / ToggleItemSelection）上报；选中集合/值映射/回显/弹层开关均由外壳负责。
/// </summary>
public interface IAvSelectDropDownPanel
{
    /// <summary>外壳过滤输入变化时调用（IsFilterEnabled 时）。null/空串 = 清除过滤。</summary>
    void ApplyFilter(string? filterText);

    /// <summary>外壳即将打开弹层（可做首屏加载/定位/刷新）。</summary>
    void OnDropDownOpening();

    /// <summary>外壳弹层关闭后调用（清理选中高亮/过滤状态等）。</summary>
    void OnDropDownClosed();
}
