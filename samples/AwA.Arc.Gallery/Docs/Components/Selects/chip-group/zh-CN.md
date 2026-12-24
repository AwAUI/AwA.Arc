---
title: "标签组"
summary: "支持单选与多选的 Arc 胶囊筛选标签组，具备强调色填充、勾选图标与按压回弹反馈。"
---

<Demo name="Filter chips" />

## 何时使用

`ChipGroup` 将一组有限的选项直接平铺为可切换的胶囊按钮，用户无需打开下拉菜单即可一眼看清所有可选项及当前激活状态。非常适合选项固定、数量不多且切换频繁的筛选栏与维度选择器。

- **客服收件箱与工单筛选**：在工单列表顶部按主题（如 `账单`、`退款`、`API`、`Webhooks`）快速组合过滤。
- **分析仪表板维度切换**：在图表上方直接切换区域（`EMEA`、`北美`、`亚太`）或渠道维度，实时刷新视图。
- **单选状态过滤**：设置 `Multiple="false"`，用于 `进行中`、`已关闭` 等互斥状态的快速筛选。
- **引导页兴趣或模块勾选**：配合可选前置图标，让用户直观勾选关注的领域。

## 何时不用

- **表单紧凑槽位或长选项列表**：请使用 [多选](/arc/multi-select)，将已选项折叠为单行芯片并在弹出列表中浏览全部选项。
- **用户自由输入的新建标签**：请使用 [标签输入](/arc/tag-input)，用于输入并校验自定义标签，而非从固定集合中选择。
- **视图或模式切换器**：在 `表格`、`看板`、`日历` 等 2–4 个互斥视图之间切换时，请使用 [分段控制器](/arc/segmented-control)。
- **表单中彼此独立的开关项**：每个选项都需要独立标签、说明或校验提示时，请使用 [复选框](/arc/checkbox) 或 [开关](/arc/switch)。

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

<ChipGroup Multiple="true"
           Options="_categories"
           Values="@_selected.Value"
           ValuesChanged="next => _selected.Value = next" />

@code {
    readonly State<IReadOnlyList<string>> _selected = new((IReadOnlyList<string>)["ui", "motion"]);
    readonly ChipOption[] _categories =
    [
        new("ui", "组件", ArcIcons.Layers),
        new("motion", "动效", ArcIcons.Sparkles),
        new("tokens", "令牌", ArcIcons.Palette),
        new("charts", "图表", ArcIcons.ChartBar),
    ];
}
```

### 编程式 C# 用法

```csharp
var statusChips = new ChipGroup
{
    Multiple = false,
    Value = "open",
    Options =
    [
        new("open", "待处理", ArcIcons.CircleDot),
        new("progress", "处理中", ArcIcons.Clock),
        new("closed", "已关闭", ArcIcons.CheckCircle2, IsEnabled: false),
    ],
    ValueChanged = next => ApplyStatusFilter(next),
};
```

### 结构说明

1. **分组容器**：采用自动换行的 `flex-wrap` 布局（`role="group"`），标签之间与各行之间保持 `8px`（`gap-2`）间距。
2. **胶囊标签**：每个选项渲染为高度 `--arc-control-sm` 的圆角胶囊按钮（`rounded-pill`），按下时带有轻快缩放（`arc-press-97`）。
3. **前置图标与选中态**：未选中时显示可选的 `ChipOption.Icon`；选中后切换为弹出式勾选图标（`ArcIcons.Check`）并叠加浅强调色填充（`bg-accent-subtle`、`border-accent/45`），不单纯依赖颜色表达状态。

### 单选模式

当 `Multiple = false`（默认值）时，控件以互斥单选方式工作，通过 `Value` 与 `ValueChanged` 同步当前值；点击标签即可切换激活项。将 `Multiple` 设为 `true` 时，则通过 `Values` 与 `ValuesChanged` 独立切换多个选项。

<Demo name="Single choice" />

### 禁用单个选项

在 `ChipOption` 中设置 `IsEnabled: false` 可将对应标签以 45% 不透明度禁用，同时保留其可见性以告知用户该选项存在但当前不可选。

## 动效

- 点击胶囊时触发按压缩放反馈（`arc-press-97`），选中勾选图标以弹出动效（`animate-arc-icon-pop`）呈现。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用按压弹性缩放与图标弹出，**Reduced** 退化为简洁透明度变化，**Off** 立即完成切换。

## 无障碍与键盘

- 外层容器带有 `role="group"`，并通过 `data-multiple` 标记单选或多选模式。
- 每个胶囊均为原生 `<button type="button">`，携带 `aria-pressed`（`"true"` / `"false"`）、`data-state`（`"on"` / `"off"`）及 `focus-visible` 焦点环。
- 建议在组上方放置可见标题，或为组补充清晰的上下文说明。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在组内各可用胶囊按钮之间移动焦点。 |
| `Enter` / `Space` | 在单选模式下选中焦点标签，或在多选模式下切换其选中状态。 |

## API 参考

`ChipGroup` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<ChipOption>` | `[]` | 胶囊选项列表（含 `Value`、`Label`、`Icon`、`IsEnabled`）。 |
| `Multiple` | `bool` | `false` | 为 true 时启用多选模式，并通过 `Values` / `ValuesChanged` 同步结果。 |
| `Value` | `string?` | `null` | 单选模式（`Multiple = false`）下的受控选中值。 |
| `Values` | `IReadOnlyList<string>?` | `null` | 多选模式（`Multiple = true`）下的受控选中值列表。 |
| `ValueChanged` | `Action<string>?` | `null` | 单选值发生变化时触发的回调。 |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | 多选集合发生变化时触发的回调。 |
| `Class` | `string?` | `null` | 合并到标签组容器根元素的附加 Tailwind 工具类。 |

## 配套类型

### `ChipOption`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 选项唯一值，选中时传入 `ValueChanged` 或 `ValuesChanged`。 |
| `Label` | `string` | `—` | 显示在胶囊内的可见文本标签。 |
| `Icon` | `SvgDocument?` | `null` | 可选前置图标，在未选中状态时显示。 |
| `IsEnabled` | `bool` | `true` | 控制该选项标签是否可交互。 |

## 相关组件

- [多选](/arc/multi-select)：单行内嵌可移除标签与 `+N` 折叠的多选下拉选择器。
- [下拉选择](/arc/select)：适用于紧凑表单的轻量单选下拉框。
- [分段控制器](/arc/segmented-control)：用于 2–4 个互斥视图或模式切换的胶囊条。
- [标签输入](/arc/tag-input)：支持用户自行输入创建的自由文本标签控件。
- [组合框](/arc/combobox)：带实时搜索与键盘导航的下拉选择器。

## 源码

- `src/AwA.Arc.Primitives/Selects/ChipGroup.cs`
- NuGet 包：`AwAUI.Arc`
