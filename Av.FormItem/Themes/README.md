<!-- FormItem 主题使用示例和说明文档

## 使用方法

### 1. 在 App.axaml 中引入基础主题
```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <ResourceDictionary Source="avares://Av.FormItem/Themes/FormItemThemeResources.axaml" />
    </ResourceDictionary.MergedDictionaries>
  </ResourceDictionary>
</Application.Resources>
```

### 2. 切换到深色主题
```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <ResourceDictionary Source="avares://Av.FormItem/Themes/FormItemThemeResources.axaml" />
      <ResourceDictionary Source="avares://Av.FormItem/Themes/FormItemDarkTheme.axaml" />
    </ResourceDictionary.MergedDictionaries>
  </ResourceDictionary>
</Application.Resources>
```

### 3. 切换到高对比度主题
```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <ResourceDictionary Source="avares://Av.FormItem/Themes/FormItemThemeResources.axaml" />
      <ResourceDictionary Source="avares://Av.FormItem/Themes/FormItemHighContrastTheme.axaml" />
    </ResourceDictionary.MergedDictionaries>
  </ResourceDictionary>
</Application.Resources>
```

## 可用的主题资源键列表

### 布局相关
- FormItemMargin                           (FormItem容器边距)
- FormItemMarginCompact                    (紧凑模式边距)
- FormItemMarginVertical                   (垂直布局边距)
- FormItemLabelMarginHorizontal            (水平布局标签边距)
- FormItemLabelMarginVertical              (垂直布局标签边距)
- FormItemErrorMessageMarginHorizontal     (水平布局错误消息边距)
- FormItemErrorMessageMarginVertical       (垂直布局错误消息边距)

### 颜色相关
- FormItemLabelForeground                  (标签文本颜色)
- FormItemLabelForegroundDisabled          (禁用状态标签颜色)
- FormItemRequiredIndicatorForeground      (必填标识颜色)
- FormItemRequiredIndicatorForegroundDisabled (禁用状态必填标识颜色)
- FormItemErrorMessageForeground           (错误消息颜色)
- FormItemErrorMessageForegroundDisabled   (禁用状态错误消息颜色)

### 字体相关
- FormItemLabelFontSize                    (标签字体大小)
- FormItemLabelFontSizeCompact             (紧凑模式标签字体大小)
- FormItemLabelFontWeight                  (标签字体权重)
- FormItemErrorMessageFontSize             (错误消息字体大小)
- FormItemErrorMessageFontSizeCompact      (紧凑模式错误消息字体大小)

### 状态相关
- FormItemDisabledOpacity                  (禁用状态透明度)
- FormItemFocusIndicatorBrush              (聚焦指示器画刷)
- FormItemFocusIndicatorThickness          (聚焦指示器厚度)
- FormItemValidationSuccessBrush           (验证成功颜色)
- FormItemValidationWarningBrush           (验证警告颜色)
- FormItemValidationErrorBrush             (验证错误颜色)

### 动画相关
- FormItemStateTransitionDuration          (状态切换动画时长)
- FormItemFocusTransitionDuration          (聚焦切换动画时长)

### 可访问性
- FormItemHighContrastLabelForeground      (高对比度标签颜色)
- FormItemHighContrastErrorForeground      (高对比度错误消息颜色)
- FormItemHighContrastRequiredForeground   (高对比度必填标识颜色)
- FormItemMinimumTouchTarget               (最小触摸目标大小)

### 响应式
- FormItemResponsiveLabelWidthSmall        (小屏幕标签宽度)
- FormItemResponsiveLabelWidthMedium       (中屏幕标签宽度)
- FormItemResponsiveLabelWidthLarge        (大屏幕标签宽度)
- FormItemResponsiveMarginSmall            (小屏幕边距)
- FormItemResponsiveMarginMedium           (中屏幕边距)
- FormItemResponsiveMarginLarge            (大屏幕边距)

-->