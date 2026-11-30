# av-design skill（Av.Design 组件库使用指南）

指导 AI 编码助手**正确使用 Av.Design 组件库写 Avalonia 业务界面**的 Qwen Code skill。只干这一件事，不涉及组件库自身的开发。

## 安装

### 从 NuGet 包缓存安装（推荐，与 Av.Design 包同版同步）

消费项目装好 `Av.Design` 包后，skill 已在 NuGet 缓存里。一行 PowerShell 安装到 Qwen Code：

```powershell
# 自动找到最新版本的 Av.Design 包缓存，复制 skill 到 ~/.qwen/skills/av-design/
$pkg = Get-ChildItem "$env:USERPROFILE\.nuget\packages\av.design" -Directory | Sort-Object Name -Descending | Select-Object -First 1
$skill = Join-Path $pkg.FullName "skill"
if (Test-Path $skill) { Copy-Item $skill "$env:USERPROFILE\.qwen\skills\av-design" -Recurse -Force; Write-Host "✅ av-design skill $($pkg.Name) installed" } else { Write-Host "❌ skill/ not found in package $($pkg.Name)" }
```

### 手动安装

| 场景 | 做法 |
|---|---|
| 分发/共享 | 把整个 `av-design/` 目录压进 `skills.zip`（与该 zip 里其它 skill 同级），或单独打包此目录发人 |
| 单机使用（所有项目可用） | 解压到 `C:\Users\<用户名>\.qwen\skills\av-design\` |
| 只给某个项目用 | 放到该项目 `.qwen\skills\av-design\` |

目录结构必须保持：

```
av-design/
├── SKILL.md                      ← 入口（AI 被触发时先读它）
└── references/                   ← 按需读取的分册
    ├── 00-type-inventory.md      ← 40 程序集 / 399 公开类型总清单
    ├── 01-setup-and-conventions.md   ← 接入、命名空间、元素名对照、自检清单
    ├── 02-input-controls.md … 09-status-and-layout.md   ← 分组组件参考
    ├── 10-theme.md 11-animation.md 12-inspector.md
    └── 20-recipes.md 21-pitfalls-and-troubleshooting.md
```

前置条件：**无**。纯文本 skill，不需要任何本地工具或运行时（组件库本身才需要 .NET 10 与内网 BaGet 包源）。

> 权限提示：若接收方本机 Qwen Code 开了 `permissions.allow` 白名单（未在白名单内会被硬拦截），需在 `settings.json` 的 `permissions.allow` 里加一条 `"Skill(av-design)"`，否则调用该 skill 会被拦。技能目录本身按文件夹自动发现，无需注册。

## 内容基准与维护

- 事实来源（唯一权威）：`Av.Design` NuGet 包内的 `documentation/api/Av.<组件>.md`（由 `ApiDocGen` 从源码 XML 注释生成）。
- 本 skill 内容对应 **Av.Design 0.5.0**（与 `Av.Design` NuGet 包同版同步）。
- 包升级后需要同步的情况与做法：
  1. 新增组件 → 在 `SKILL.md` 第四节速查表、`01-setup-and-conventions.md` 第三节元素名对照表补一行，并新增/并入对应分册；
  2. 新增/改名的公开成员 → 更新对应分册（以包内 `documentation/api/` 为准，勿凭记忆改）；
  3. 类型总清单 → 用包内 `api/*.md` 的 `## \`<类型>\`` 标题重新生成 `00-type-inventory.md`；
  4. 元素名（XAML 里 `<av:…>` 的名字）→ 以各组件的 `AvaloniaXmlns.cs` 注册 + `api/*.md` 的类名为准（注意 `Select`/`Form`/`FormItem`/`DataGrid`/`Tree`/`Column` **没有** `Av` 前缀）。
- 已核实并写进 skill 的上游文档 bug：包 README 示例中的 `<av:AvSelect …/>` 不存在（正确为 `<av:Select …/>`）。

## 自检（改完 skill 后）

1. 每个 `<av:…>` 元素名都能在 `01-setup-and-conventions.md` 的对照表或 `00-type-inventory.md` 里找到；
2. 分册里出现的属性/枚举/事件名都能在包内对应 `api/Av.<组件>.md` 里检索到；
3. 令牌键（`Av.Brush.*` / `Av.Double.*` / `Av.Corner.*` …）能在包内 `documentation/` 或主题 `tokens/*.toml` 里检索到；**注意大量键是派生的**：由 `[[tokens]]` 块的 `name` + `kind` + `modes/states/variants` 或 `values=["Name=值"]` 组合生成（例：`name="Double"` + `values=["Tree.Icon.LeftSpacing=4"]` → `Av.Double.Tree.Icon.LeftSpacing`；`name="Corner"`,`kind="radius"`,`values=["MD=4"]` → `Av.Corner.MD`）——检索不到字面串时按这套规则核对，不要直接判为错；
4. 示例统一使用 `xmlns:av="https://av.design/ui"`，不出现 `clr-namespace:…;assembly=Av.X` 形式的 UI 命名空间。
