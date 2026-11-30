# Av.Empty

## `Av.Empty.Controls.AvEmpty`

> 类 · 继承自 `Avalonia.Controls.ContentControl`

AvEmpty：空状态占位控件，用于列表/详情无数据时给出提示，避免出现大片空白。

**备注**

图标经 Avalonia.Controls.ContentControl 呈现，因此 AvEmpty.Icon 可传字形字符串、矢量图或任意控件； 颜色走主题令牌 `Av.Brush.Empty.Icon` 与 `Av.Brush.Empty.Description`。 供自定义样式使用的伪类：`:has-description`、`:no-description`。

**示例**

```
            <av:AvEmpty Description="暂无数据" Icon="📭" />
            <av:AvEmpty Description="没有匹配的记录">
                <av:AvButton Content="新建一条" Variant="Primary" />
            </av:AvEmpty>
            
```

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Description` | `string` | get; set | 描述文字（图标下方一行提示）。为空时伪类切到 `:no-description`，模板可隐藏该行。 |
| `Icon` | `object` | get; set | 图标内容：可为字形字符串（如 emoji / 图标字体字符）、Avalonia.Media.Geometry 或任意控件。 |

**依赖属性字段**（2 个，均与同名属性一一对应）：`DescriptionProperty`、`IconProperty`


