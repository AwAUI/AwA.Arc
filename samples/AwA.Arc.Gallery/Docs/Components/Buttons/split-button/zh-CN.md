---
title: "分割按钮"
summary: "将默认主操作按钮与右侧下拉箭头菜单按钮组合在一起，兼顾一键直达与相近备选命令。"
---

<Demo name="Merge strategies" />

## 何时使用

`SplitButton` 在同一个容器内将左侧的默认主操作与右侧的静止箭头菜单触发器结合起来。点击左侧主半区直接执行 `OnPrimaryClick`，点击右侧箭头则展开包含多个 `SplitButtonItem` 备选项（支持图标与 `IsDanger` 危险样式）的 `Popover` 菜单。更新 `Label` 或 `Icon` 时，主半区会通过 `TextMorph` 与 `ArcSpringWidth` 平滑变形过渡。

- **代码合并策略**：将“创建合并提交”或“压缩并合并”设为一键主操作，把“变基并合并”与破坏性的“关闭而不合并”（`IsDanger: true`）放进右侧下拉菜单。
- **报表导出**：把团队最常用的格式（如“导出 CSV”）放在主按钮上，将 JSON、PDF 等格式收进箭头菜单。
- **发送账单与版本部署**：将“发送账单”搭配“发送催款”“存为草稿”“作废账单”，或将“部署到生产环境”搭配“部署到预发布环境”。
- **原地切换默认策略**：当用户从 `Items` 中选择其他策略后，可同步更新 `Label` 与 `Icon` 让主半区反映最新首选操作。

## 何时不用

- **各选项地位对等、没有明显默认操作**（例如通过邮件、Slack 或链接分享）：请使用 [下拉菜单](/arc/dropdown-menu)，无需突出主半区。
- **只有一个操作、没有其他备选项**：直接使用 [按钮](/arc/button)。
- **需要并排展示、权重相当的一组相关操作**：请使用 [按钮组](/arc/button-group)。
- **需要保持选中状态的选择项**（如视图模式或时间范围）：请使用 [分段控制器](/arc/segmented-control) 或 [选择器](/arc/select)。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<SplitButton Label="@_strategy.Value"
             Icon="ArcIcons.GitMerge"
             Variant="ButtonVariant.Primary"
             Size="ControlSize.Medium"
             OnPrimaryClick="_ => RunMerge(_strategy.Peek())"
             Items="@_mergeItems" />

@code {
    readonly State<string> _strategy = new("压缩并合并");

    readonly SplitButtonItem[] _mergeItems;

    public MyComponent()
    {
        _mergeItems =
        [
            new("创建合并提交", () => _strategy.Value = "创建合并提交", ArcIcons.GitCommitHorizontal),
            new("变基并合并", () => _strategy.Value = "变基并合并", ArcIcons.GitBranch),
            new("关闭而不合并", () => ClosePr(), ArcIcons.Trash2, IsDanger: true),
        ];
    }

    void RunMerge(string mode) { }
    void ClosePr() { }
}
```

### 命令式 C# 用法

```csharp
var exportSplit = new SplitButton
{
    Label = "导出 CSV",
    Icon = ArcIcons.Download,
    Variant = ButtonVariant.Secondary,
    Size = ControlSize.Small,
    OnPrimaryClick = _ => Export("csv"),
    Items =
    [
        new SplitButtonItem("导出 JSON", () => Export("json"), ArcIcons.FileCode),
        new SplitButtonItem("导出 PDF", () => Export("pdf"), ArcIcons.FileText),
    ],
};
```

## 示例

### 次要样式与禁用状态

在辅助工具栏中使用带 `rounded-pill` 轮廓的 `ButtonVariant.Secondary`，或设置 `Disabled="true"` 同时锁定主按钮与箭头菜单触发器。

<Demo name="Secondary & Disabled" />

## 结构与状态

### 结构组成

1. **外层组容器（`role="group"`）**：统一包裹左右两半（`Primary` 使用 `rounded-control` 与 `bg-foreground`，`Secondary` 使用 `rounded-pill` 与 `border-border bg-surface`，`Danger` 使用 `rounded-control border-border bg-surface`）。
2. **主操作半区（`data-split-part="primary"`）**：内部组合 `ArcBlurSwap` 图标槽、`TextMorph` 标签与 `ArcSpringWidth`（`ArcSpring.Morph`）；按压时在外层标记 `data-primary-pressed="true"` 驱动整颗胶囊按压缩放。
3. **箭头触发半区（`data-split-part="trigger"`）**：在 `Medium` 下宽 `38px`（`Small` 为 `32px`，`Large` 为 `42px`），显示 `ArcIcons.ChevronDown`（打开时添加 `rotate-180`）；由于充当弹层锚点，按压时保持静止不缩放。
4. **下拉菜单弹层（`role="menu"`）**：通过 `Popover.Content` 锚定在箭头下方 `4px` 处（`Side.Bottom`、`PopperAlign.End`、`CollisionPadding = 12`），渲染 `role="menuitem"` 列表项，支持 `IsDanger`（`text-danger hover:bg-danger-subtle`）。

### 变体、尺寸与禁用态

- **`ButtonVariant`**：`Primary`（默认前景色填充）、`Secondary`（描边胶囊，适合工具栏与表头）、`Danger`、`Ghost` 与 `Text`。
- **`ControlSize`**：`Small`、`Medium`（默认）与 `Large`，同步控制高度及右侧箭头区域宽度（`32px` / `38px` / `42px`）。
- **禁用与空菜单处理**：`Disabled="true"` 将整组降为 `52%` 不透明度并关闭弹层；当 `Items` 为 `null` 或空集合时，右侧箭头按钮会自动禁用。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **整颗胶囊协同按压**：按下主按钮时，外层设置 `data-primary-pressed="true"` 让左右两半作为一个整体缩放（`120ms` 按下、`580ms` CSS 弹簧回弹）；按下箭头锚点时则保持静止。
- **标签与图标变形**：更改 `Label` 或 `Icon` 时，通过 `TextMorph`（`TextMorphMatching.PrefixSuffix`）平滑过渡字符差异、`ArcBlurSwap` 切换图标并用 `ArcSpringWidth`（`ArcSpring.Morph`）过渡宽度。
- **错峰菜单入场**：在 `ArcMotionLevel.Full` 下，打开菜单时箭头旋转 `180°`，前 5 个菜单项以 `35ms` 步长错峰播放 `animate-arc-menu-item-in`。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放完整弹簧与菜单错峰入场，**Reduced** 退化为短时交叉淡化并关闭位移，**Off** 立即切换至目标状态。

## 无障碍与键盘

- 外层容器设置 `role="group"`、`data-variant` 与 `data-state`（`open` / `closed`）。
- 箭头触发按钮设置 `aria-haspopup="menu"`、`aria-expanded`（`"true"` / `"false"`）与 `aria-label`（`"{Label} more actions"`，当 `Label` 为空时为 `"More actions"`）。
- 下拉面板与选项分别使用 `role="menu"` 与 `role="menuitem"`，点击任一可用选项或按下 `Escape` / 外部点击时自动关闭弹层。
- 左右两个按钮各自保留在 `Tab` / `Shift+Tab` 顺序中，支持 `Enter` / `Space` 独立激活。

## API 参考

`SplitButton` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | 同时禁用主操作按钮与箭头菜单触发器，并将整体不透明度降至 `52%`。 |
| `Icon` | `SvgDocument?` | `null` | 可选的前置图标，显示在主操作半区 `Label` 之前。 |
| `Items` | `IReadOnlyList<SplitButtonItem>?` | `null` | 下拉弹层中展示的次要操作列表；为 `null` 或空时自动禁用箭头触发器。 |
| `Label` | `string` | `""` | 主操作按钮显示的文字（更新时自动播放平滑变形过渡）。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 控件高度与箭头半区宽度规格（`Small`、`Medium`、`Large`）。 |
| `Variant` | `ButtonVariant` | `ButtonVariant.Primary` | 左右两半共享的视觉变体（`Primary`、`Secondary`、`Danger`、`Ghost`、`Text`）。 |
| `OnPrimaryClick` | `Action<PointerEvent>?` | `null` | 点击主操作半区时触发的回调。 |
| `Class` | `string?` | `null` | 合并到外层组元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层外层组元素的未匹配属性字典。 |

## 配套类型

### `SplitButtonItem`（记录类型）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 下拉菜单行内显示的操作文案。 |
| `OnClick` | `Action?` | `null` | 点击该菜单项时触发的回调（菜单关闭后执行）。 |
| `Icon` | `SvgDocument?` | `null` | 可选的 `16px` 行内前置图标。 |
| `IsDanger` | `bool` | `false` | 设为 `true` 时使用危险色文字与浅红悬停背景标识破坏性操作。 |
| `Disabled` | `bool` | `false` | 禁用该菜单项的点击并降低视觉透明度。 |

### `ButtonVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Primary` | `0` | 实心前景色填充，用于页面或对话框中的核心主操作。 |
| `Secondary` | `1` | 带边框的胶囊样式（`rounded-pill`），适合工具栏与表头。 |
| `Ghost` | `2` | 无边框透明样式，用于低强调的行内分割触发器。 |
| `Danger` | `3` | 带边框且主文字为危险色的警示样式。 |
| `Text` | `4` | 无内边距的行内纯文字触发样式。 |

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | `36px` 控件高度，搭配 `32px` 箭头半区。 |
| `Medium` | `1` | `44px` 默认控件高度，搭配 `38px` 箭头半区。 |
| `Large` | `2` | `50px` 控件高度，搭配 `42px` 箭头半区。 |

## 相关组件

- [下拉菜单](/arc/dropdown-menu)：所有选项地位平等、没有主操作半区时的菜单触发器。
- [按钮](/arc/button)：无需备选下拉菜单的单一操作按钮。
- [按钮组](/arc/button-group)：将权重相当的相关操作并排拼接在一起。
- [分段控制器](/arc/segmented-control)：用于持久选中状态的互斥选项切换。
- [选择器](/arc/select)：用于表单中保存所选值的下拉选择器。

## 源码

- `src/AwA.Arc.Primitives/Buttons/SplitButton.cs`
- NuGet 包：`AwAUI.Arc`
