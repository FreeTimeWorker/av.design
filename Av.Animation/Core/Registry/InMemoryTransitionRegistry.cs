using System.Collections.Generic;
using System.Linq;
using Av.Animation.Core.Model;

namespace Av.Animation.Core.Registry;

/// <summary>默认的内存注册表：字典（按名快速查找）+ 列表（保序枚举）双份存储，写入时同步维护两者。
/// 非线程安全——只在初始化 / 热重载 / UI 线程上改动。</summary>
public sealed class InMemoryTransitionRegistry : ITransitionRegistry
{
    private readonly Dictionary<string, TransitionDescriptor> _map = new();
    private readonly List<TransitionDescriptor> _list = new();

    /// <summary>全部已注册过渡，按注册/加载顺序。返回的是内部列表的只读视图：外部无法增删，但后续 <see cref="Load"/> / <see cref="AddOrReplace"/> 的结果会立即反映出来。</summary>
    public IReadOnlyList<TransitionDescriptor> All => _list;

    /// <summary>整体重建注册表：先清空，再按传入顺序载入。字典按 <c>Name</c> 保留最后一次定义，列表则<b>逐个追加（同名会重复出现）</b>。</summary>
    /// <remarks>初始化与主题热重载都走这一方法，因此调用后旧过渡全部失效；传入空集合会得到一张空表（按名查找全部失败）。</remarks>
    public void Load(IEnumerable<TransitionDescriptor> descriptors)
    {
        _map.Clear();
        _list.Clear();
        foreach (var d in descriptors)
        {
            _map[d.Name] = d;
            _list.Add(d);
        }
    }

    /// <summary>注册或替换一条过渡：同名已存在时<b>原地替换</b>（保留它在列表中的位置，不会挪到末尾），否则追加到列表末尾。字典始终指向最后一次写入的描述符。</summary>
    /// <remarks>动画系统用它注入内置基线过渡（<c>Button.Press</c> 等）：先 <c>TryGet</c> 判断，仅在缺失时调用，以免覆盖主题里的定义。</remarks>
    public void AddOrReplace(TransitionDescriptor descriptor)
    {
        if (_map.ContainsKey(descriptor.Name))
        {
            // replace existing
            for (int i = 0; i < _list.Count; i++)
            {
                if (_list[i].Name == descriptor.Name)
                {
                    _list[i] = descriptor;
                    break;
                }
            }
        }
        else
        {
            _list.Add(descriptor);
        }
        _map[descriptor.Name] = descriptor;
    }

    /// <summary>按名查找：字典查找，<b>区分大小写</b>（<c>Button.Press</c> 与 <c>button.press</c> 不是同一条）。未命中返回 <c>false</c> 且 <paramref name="descriptor"/> 为 <c>null</c>。</summary>
    public bool TryGet(string name, out TransitionDescriptor descriptor) => _map.TryGetValue(name, out descriptor!);

    /// <summary>取名字以 <paramref name="scopePrefix"/> 开头的全部过渡（<c>StartsWith</c>，区分大小写），返回<b>新列表</b>；数据来自列表而非字典，因此 <see cref="Load"/> 引入的同名重复项会各出现一次。</summary>
    public IReadOnlyList<TransitionDescriptor> GetByScope(string scopePrefix)
        => _list.Where(d => d.Name.StartsWith(scopePrefix)).ToList();
}
