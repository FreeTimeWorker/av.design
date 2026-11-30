using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Avalonia.Threading;
using System.Linq;
using System.Collections.Generic;

namespace Av.Select;

/// <summary>
/// Select 控件的辅助方法部分
/// </summary>
public partial class Select
{
    #region Helper Methods

    /// <summary>按 <see cref="DisplayFormatter"/> → <see cref="DisplayMember"/> → <c>ToString()</c> 解析某个数据项的
    /// 显示文本（单选回显、多选 Tag、本地过滤、以及让位面板的提交参数共用同一口径）。</summary>
    public string GetItemDisplayText(object? item) => item == null ? string.Empty : GetDisplayText(item);

    private string GetDisplayText(object item)
    {
        if (item == null) return "";

        // 自定义 formatter 优先（返回 null/空串视为"未处理"，回退到 DisplayMember/ToString）
        var formatter = DisplayFormatter;
        if (formatter != null)
        {
            try
            {
                var formatted = formatter(item);
                if (!string.IsNullOrEmpty(formatted)) return formatted;
            }
            catch
            {
                // formatter 异常不应中断回显，回退默认链
            }
        }

        if (!string.IsNullOrEmpty(DisplayMember))
        {
            try
            {
                var property = item.GetType().GetProperty(DisplayMember);
                return property?.GetValue(item)?.ToString() ?? "";
            }
            catch
            {
                return item.ToString() ?? "";
            }
        }

        return item.ToString() ?? "";
    }

    private object? GetPropertyValue(object obj, string propertyPath)
    {
        try
        {
            var property = obj.GetType().GetProperty(propertyPath);
            return property?.GetValue(obj);
        }
        catch
        {
            return null;
        }
    }

    private Control? FindItemContainer(Visual? element)
    {
        var current = element;
        while (current != null)
        {
            if (current is Control control && control.DataContext != null)
            {
                var currentItemsSource = IsDropDownOpen && _filteredItems != null ?
                    _filteredItems.Cast<object>() :
                    ItemsSource?.Cast<object>();

                if (currentItemsSource?.Contains(control.DataContext) == true)
                    return control;
            }
            current = current.GetVisualParent();
        }
        return null;
    }

    private bool IsPointerOverThisControl(Avalonia.Input.PointerPressedEventArgs e)
    {
        try
        {
            if (IsPointerInMainControl(e))
                return true;
            if (IsPointerInPopup(e))
                return true;
            // 本弹层内容里再挂出来的弹层（顶部插槽里的下拉/下拉表格等）：按可视归属判定，不依赖坐标。
            // 不加这一条时，点这类嵌套弹层里的东西会被当成"面板外部点击"（同焦点判定，见 IsInDropDownContent）。
            if (IsInDropDownContent(e.Source as Visual))
                return true;

            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 可视元素是否落在本弹层内容之内——<b>含"内容里再挂出来的嵌套弹层"</b>（可多级）。
    /// <para>嵌套弹层的内容挂在它自己的 <c>PopupRoot</c>（另一个 TopLevel），可视父链走不到本弹层的
    /// <c>Popup.Child</c>；只按父链判定会把"在面板里操作顶部插槽的筛选下拉"误判成面板外部——
    /// 表现为"选一下筛选表单的下拉，整个弹层就被关掉了"（2026-09-19 用户反馈；同源旧反馈：多选勾第二项
    /// 弹层即关）。焦点判定与指针判定共用本方法，保证"面板内的操作一律不关面板"口径一致。</para>
    /// </summary>
    private bool IsInDropDownContent(Visual? visual)
    {
        if (visual == null || _popup?.Child is not Visual content) return false;

        static bool IsWithinOrNested(Visual target, Visual container)
        {
            for (var v = (Visual?)target; v != null; v = v.GetVisualParent())
            {
                if (ReferenceEquals(v, container)) return true;
            }
            foreach (var popup in container.GetVisualDescendants().OfType<Popup>())
            {
                if (popup.IsOpen && popup.Child is Visual child && IsWithinOrNested(target, child)) return true;
            }
            return false;
        }

        return IsWithinOrNested(visual, content);
    }

    private bool IsPointerInMainControl(Avalonia.Input.PointerPressedEventArgs e)
    {
        try
        {
            var position = e.GetPosition(this);
            var bounds = new Rect(0, 0, Bounds.Width, Bounds.Height);
            return bounds.Contains(position);
        }
        catch
        {
            return false;
        }
    }

    private bool IsPointerInPopup(Avalonia.Input.PointerEventArgs e)
    {
        if (_popup?.IsOpen != true) return false;
        
        try
        {
            // 获取弹出框的根容器
            var popupChild = _popup.Child;
            if (popupChild == null) return false;

            var position = e.GetPosition(popupChild);
            var bounds = new Rect(0, 0, popupChild.Bounds.Width, popupChild.Bounds.Height);
            return bounds.Contains(position);
        }
        catch
        {
            return false;
        }
    }
    
    /// <summary>
    /// 获取模板子元素集合
    /// </summary>
    private System.Collections.Generic.IEnumerable<Control> GetTemplateChildren()
    {
        try
        {
            return this.GetVisualDescendants().OfType<Control>();
        }
        catch
        {
            return System.Linq.Enumerable.Empty<Control>();
        }
    }

    /// <summary>
    /// 验证选择状态一致性 - 用于调试
    /// </summary>
    public void ValidateSelectionConsistency()
    {
        if (!IsMultiSelect || _itemsControl == null) return;
        
        var inconsistencies = new List<string>();
        
        // 检查SelectedItems中的每个项是否在Tag中显示
        if (SelectedItems != null)
        {
            foreach (var item in SelectedItems)
            {
                // 检查Tag是否存在
                bool tagExists = _tagPanel?.Children.Any(tag => 
                    (tag as Border)?.Child is StackPanel stack &&
                    stack.Children.OfType<TextBlock>().Any(tb => tb.Text == GetDisplayText(item))) ?? false;
                
                if (!tagExists)
                {
                    inconsistencies.Add($"Item '{GetDisplayText(item)}' is selected but has no tag");
                }
                
                // 检查CheckBox状态
                var container = FindContainerForItem(item);
                if (container != null)
                {
                    // 使用Display.cs中已有的FindCheckBoxInVisual方法
                    var checkBox = FindCheckBoxInVisual(container);
                    if (checkBox?.IsChecked != true)
                    {
                        inconsistencies.Add($"Item '{GetDisplayText(item)}' is selected but checkbox is not checked");
                    }
                }
            }
        }
        
        // 输出不一致信息（可以替换为日志记录）
        if (inconsistencies.Any())
        {
            System.Diagnostics.Debug.WriteLine($"Selection inconsistencies found: {string.Join(", ", inconsistencies)}");
            
            // 触发状态同步
            Dispatcher.UIThread.Post(() =>
            {
                SynchronizeAllStates();
            }, DispatcherPriority.Background);
        }
    }

    /// <summary>
    /// 查找指定数据项的容器
    /// </summary>
    /// <param name="item">数据项</param>
    /// <returns>容器控件</returns>
    private Control? FindContainerForItem(object item)
    {
        if (_itemsControl == null) return null;
        
        return _itemsControl.GetRealizedContainers()
            .FirstOrDefault(c => Equals(c.DataContext, item));
    }

    #endregion
}