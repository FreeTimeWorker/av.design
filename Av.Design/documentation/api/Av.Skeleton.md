# Av.Skeleton

## `Av.Skeleton.Controls.AvSkeleton`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvSkeleton：骨架屏控件，在内容加载完成前展示占位图形，减少加载期的布局跳动与空白感。

**备注**

供自定义样式使用的伪类：`:loading`、`:circle`、`:animated`。

**示例**

```
            <!-- 多行文本骨架 -->
            <av:AvSkeleton Rows="4" />
            <!-- 头像位骨架（圆形） -->
            <av:AvSkeleton IsCircle="True" Width="48" Height="48" />
            <!-- 与真实内容互换 -->
            <av:AvSkeleton IsLoading="{Binding IsBusy}" Rows="3" />
            </av:AvSkeleton>
            
```

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `IsLoading` | `bool` | get; set | 是否处于加载中（骨架可见）。默认 `true`；绑定业务加载标志即可在数据就绪后自动让位给真实内容。 |
| `IsCircle` | `bool` | get; set | 是否使用圆形占位（头像、图标位场景）。默认 `false`（圆角矩形，走文本行外观）。 |
| `IsAnimated` | `bool` | get; set | 是否启用流光/闪烁动画。默认 `true`。 |
| `Rows` | `int` | get; set | 占位行数（模拟多行文本）。默认 1。 |

**依赖属性字段**（4 个，均与同名属性一一对应）：`IsLoadingProperty`、`IsCircleProperty`、`IsAnimatedProperty`、`RowsProperty`


