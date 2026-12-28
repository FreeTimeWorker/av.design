using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Av.Columns;

namespace Av.DataGrid
{
    public partial class DataGrid
    {
        private string? _autoAutomationName;

        private void SyncAutomationName()
        {
            var current = AutomationProperties.GetName(this);
            if (!string.IsNullOrEmpty(current) && current != _autoAutomationName) return;

            var next = !string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "数据表格";
            _autoAutomationName = next;
            if (current != next) AutomationProperties.SetName(this, next);
        }

        private static string GetColumnDisplayName(BaseColumn col, int colIndex)
        {
            if (!string.IsNullOrWhiteSpace(col.Header)) return col.Header!.Trim();
            return col is SelectionColumn ? "选择" : $"列{colIndex + 1}";
        }

        private static string? GetCellDisplayText(object? item, BaseColumn col)
        {
            if (col is SelectionColumn) return null;
            if (col is Column c && !string.IsNullOrEmpty(c.Binding))
            {
                try
                {
                    return item?.GetType().GetProperty(c.Binding)?.GetValue(item)?.ToString();
                }
                catch
                {
                    return null;
                }
            }
            return null;
        }

        private static void ApplyCellAutomation(Border border, object? item, BaseColumn col, int rowIndex, int colIndex)
        {
            var colName = GetColumnDisplayName(col, colIndex);
            var value = GetCellDisplayText(item, col);
            var name = col is SelectionColumn
                ? $"第{rowIndex + 1}行选择"
                : string.IsNullOrWhiteSpace(value) ? colName : $"{colName}：{value!.Trim()}";
            AutomationProperties.SetName(border, name);
            AutomationProperties.SetHelpText(border, $"第 {rowIndex + 1} 行，第 {colIndex + 1} 列");
        }

        private static void ApplyHeaderCellAutomation(Grid cellGrid, string headerName, int colIndex)
        {
            AutomationProperties.SetName(cellGrid, headerName);
            AutomationProperties.SetHelpText(cellGrid, $"第 {colIndex + 1} 列");
        }

        private static void ApplySortButtonAutomation(Button button, string headerName, SortDirection direction)
        {
            var directionText = direction == SortDirection.Ascending ? "升序" : "降序";
            AutomationProperties.SetName(button, $"{headerName} {directionText}排序");
            AutomationProperties.SetHelpText(button, $"按{directionText}排序");
            button.Focusable = true;
            button.IsTabStop = true;
        }
    }
}
