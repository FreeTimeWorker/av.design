using System.Windows.Input;

namespace Av.Columns.Tests;

/// <summary>
/// 测试用 ICommand 桩：记录 Execute 参数，CanExecute 恒为 true。
/// </summary>
internal sealed class StubCommand : ICommand
{
    public List<object?> ExecutedParameters { get; } = new();

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter) => ExecutedParameters.Add(parameter);

    public event EventHandler? CanExecuteChanged { add { } remove { } }
}
