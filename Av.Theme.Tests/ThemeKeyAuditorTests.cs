using Av.Theme.Runtime;
using Xunit;

namespace Av.Theme.Tests;

/// <summary>
/// ThemeKeyAuditor 键完整性审计契约测试。
/// 规格来源：Document/主题系统-通用组件规则.md §7（启动审计：缺失键 + 不可解析 Source）。
/// </summary>
public class ThemeKeyAuditorTests
{
    private const string RepoRoot = @"D:\Avalonia_Project\Design\Design";
    private const string KeysTomlPath = RepoRoot + @"\Themes\keys.toml";

    private static ThemeDefinition BuildAuditTheme()
        => ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "AuditTheme",
            IsDark = false,
            KeysTomlPath = KeysTomlPath
        }).Theme;

    [Fact]
    public void Audit_RealRepo_Scans_Axaml_And_Finds_No_Unresolvable_Sources()
    {
        var theme = BuildAuditTheme();
        var report = ThemeKeyAuditor.Audit(theme, RepoRoot);

        Assert.True(report.ScannedFiles > 0, "应扫描到 axaml 文件");
        Assert.True(report.ReferencedKeys.Count > 0, "应收集到被引用的 Av.* 键");
        // 2026-08-12 审计修复后，映射 Source 不应再有不可解析项（palette: 引用不存在的调色板/色阶等）
        Assert.Empty(report.UnresolvableSources);
    }

    [Fact]
    public void Audit_RealRepo_Missing_Keys_Are_Reported_Empty_After_Fixes()
    {
        // 记录在案：2026-08-12 已全量修复 82 个问题（75 缺失键 + 7 未解析 Source）。
        // 若此处失败，说明出现了"模板引用了但主题未生成"的新缺失键。
        var theme = BuildAuditTheme();
        var report = ThemeKeyAuditor.Audit(theme, RepoRoot);

        Assert.False(report.HasIssues);
        Assert.Empty(report.MissingKeys);
    }

    [Fact]
    public void Audit_Temp_Directory_Reports_Missing_Key()
    {
        var theme = BuildAuditTheme();
        var tmp = Path.Combine(Path.GetTempPath(), "AvThemeAudit_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            File.WriteAllText(Path.Combine(tmp, "Sample.axaml"),
                "<UserControl xmlns=\"https://github.com/avaloniaui\">\n" +
                "  <Border Background=\"{DynamicResource Av.Brush.Nope.NotDeclared}\" />\n" +
                "</UserControl>");

            var report = ThemeKeyAuditor.Audit(theme, tmp);

            Assert.Equal(1, report.ScannedFiles);
            Assert.Contains("Av.Brush.Nope.NotDeclared", report.ReferencedKeys);
            Assert.Contains("Av.Brush.Nope.NotDeclared", report.MissingKeys);
            Assert.True(report.HasIssues);
        }
        finally
        {
            Directory.Delete(tmp, recursive: true);
        }
    }

    [Fact]
    public void Audit_Excludes_Comments_From_Reference_Scan()
    {
        var theme = BuildAuditTheme();
        var tmp = Path.Combine(Path.GetTempPath(), "AvThemeAudit_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            // XML 注释中的示例键不应被当作真实引用（审计器会剥离注释）
            File.WriteAllText(Path.Combine(tmp, "Commented.axaml"),
                "<UserControl xmlns=\"https://github.com/avaloniaui\">\n" +
                "  <!-- 示例：{DynamicResource Av.Brush.Only.InComment} -->\n" +
                "</UserControl>");

            var report = ThemeKeyAuditor.Audit(theme, tmp);

            Assert.DoesNotContain("Av.Brush.Only.InComment", report.ReferencedKeys);
        }
        finally
        {
            Directory.Delete(tmp, recursive: true);
        }
    }

    [Fact]
    public void Audit_Nonexistent_Root_Returns_Empty_Report()
    {
        var theme = BuildAuditTheme();
        var report = ThemeKeyAuditor.Audit(theme, @"D:\No\Such\Directory\For\Audit");

        Assert.Equal(0, report.ScannedFiles);
        Assert.False(report.HasIssues);
    }
}
