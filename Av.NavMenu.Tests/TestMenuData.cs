using Av.NavMenu.Models;

namespace Av.NavMenu.Tests;

/// <summary>
/// 共享测试数据构建器（NavMenu / TopMenu 共用同一套层级模型）。
/// </summary>
internal static class TestMenuData
{
    /// <summary>
    /// 标准三层菜单：
    /// <code>
    /// dashboard(叶子)
    /// settings
    ///   ├── profile(叶子)
    ///   └── security
    ///         └── security-log(叶子)
    /// about(叶子)
    /// </code>
    /// </summary>
    public static List<IHierarchicalMenuItem> BuildThreeLevel() => new()
    {
        new NavMenuItem("dashboard", "仪表盘"),
        new NavMenuItem("settings", "系统设置", new[]
        {
            new NavMenuItem("profile", "个人资料"),
            new NavMenuItem("security", "安全中心", new[]
            {
                new NavMenuItem("security-log", "操作日志"),
            }),
        }),
        new NavMenuItem("about", "关于"),
    };

    /// <summary>三个叶子根项（键盘导航跳过禁用项测试用）。</summary>
    public static List<IHierarchicalMenuItem> BuildLeaves(params string[] keys) =>
        keys.Select(k => (IHierarchicalMenuItem)new NavMenuItem(k, k)).ToList();
}
