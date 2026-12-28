using Avalonia;
using Avalonia.Automation;
using Av.NavMenu.Models;

namespace Av.NavMenu.Controls;

public partial class AvNavMenuItem
{
    private string? _autoAutomationName;
    private string? _autoItemStatus;

    internal void SyncAutomationState()
    {
        var item = Item;

        var currentName = AutomationProperties.GetName(this);
        var title = string.IsNullOrWhiteSpace(item?.Title) ? null : item!.Title!.Trim();
        var nextName = title ?? (!string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "菜单项");
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        var selectedText = IsSelected ? "已选中" : "未选中";
        var expandText = item?.HasChildren() == true ? (IsOpen ? "已展开" : "已折叠") : null;
        var disabledText = item?.IsDisabled == true ? "已禁用" : null;
        var nextStatus = string.Join("，", new[] { selectedText, expandText, disabledText }.Where(s => s != null));

        var currentStatus = AutomationProperties.GetItemStatus(this);
        if (string.IsNullOrEmpty(currentStatus) || currentStatus == _autoItemStatus)
        {
            _autoItemStatus = nextStatus;
            if (currentStatus != nextStatus) AutomationProperties.SetItemStatus(this, nextStatus);
        }
    }
}
