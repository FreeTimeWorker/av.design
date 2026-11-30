using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Columns;
using Xunit;

namespace Av.DataGrid.Tests;

/// <summary>
/// 后台线程修改数据项属性（如 DbBackupSync 点击"开始备份"后，任务在 Task.Run 线程池
/// 更新 DatabaseTask.Phase）时的线程安全回归测试。
/// DataGrid.OnItemPropertyChanged 通过 Dispatcher.UIThread.Post 封送，若该通道失效
/// 会抛 "The calling thread cannot access this object because a different thread owns it."
/// </summary>
[Collection("Avalonia")]
public class DataGridBackgroundThreadTests
{
    private static readonly FuncControlTemplate<DataGrid> Template = CreateTemplate();

    private static FuncControlTemplate<DataGrid> CreateTemplate()
    {
        return new FuncControlTemplate<DataGrid>((_, scope) =>
        {
            var root = new Grid { RowDefinitions = RowDefinitions.Parse("Auto,*") };
            var headerGrid = new Grid { Name = "HeaderGrid" };
            Grid.SetRow(headerGrid, 0);
            var mainGrid = new Grid { Name = "MainGrid", MinHeight = 20 };
            var scrollViewer = new ScrollViewer { Name = "PART_ScrollViewer", Content = mainGrid };
            Grid.SetRow(scrollViewer, 1);
            root.Children.Add(headerGrid);
            root.Children.Add(scrollViewer);
            scope.Register("HeaderGrid", headerGrid);
            scope.Register("MainGrid", mainGrid);
            scope.Register("PART_ScrollViewer", scrollViewer);
            return root;
        });
    }

    private sealed class TestRow : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private string _status = "等待中";
        public string Status
        {
            get => _status;
            set
            {
                if (_status == value) return;
                _status = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
            }
        }
    }

    private static (DataGrid dg, ObservableCollection<TestRow> rows, Window window) Mount()
    {
        var rows = new ObservableCollection<TestRow> { new(), new(), new() };

        var dg = new DataGrid
        {
            ItemsSource = rows,
            Template = Template
        };
        dg.Columns!.Add(new Column { Header = "状态", Binding = "Status" });

        var window = new Window { Width = 800, Height = 600, Content = dg };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
        }
        catch (Exception ex)
        {
            try { window.Close(); } catch { /* 忽略 */ }
            throw new Xunit.Sdk.XunitException($"window.Show() 失败: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
        }
        return (dg, rows, window);
    }

    [AvaloniaFact]
    public void BackgroundThread_StatusChange_DoesNotThrow()
    {
        var (dg, rows, window) = Mount();
        try
        {
            Exception? bgEx = null;

            // 模拟 BackupOrchestrator 在 Task.Run 线程池中连改多次 Phase
            var task = Task.Run(() =>
            {
                try
                {
                    for (var round = 0; round < 5; round++)
                    {
                        foreach (var row in rows)
                        {
                            row.Status = round % 2 == 0 ? "备份中" : "已备份";
                        }
                    }
                }
                catch (Exception ex)
                {
                    bgEx = ex;
                }
            });
            task.Wait();

            Assert.Null(bgEx); // setter/PropertyChanged 链在后台线程抛错即失败

            // 消化 DataGrid 封送到 UI 线程的脏行 flush
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            window.Close();
        }
    }
}
