---
title: "切换按钮组"
summary: "支持单选滑动高亮填充与多选连续融合胶囊的扁平切换行。"
---

<Demo name="Playground" />

## 何时使用

`ToggleGroup` 将一组紧密关联的切换按钮排列在扁平的带边框表面行中。在 `ToggleGroupMode.Single` 单选模式下，一块强调色底纹（`arc-toggle-group-indicator`）会在选项之间平滑滑动；在 `ToggleGroupMode.Multiple` 多选模式下，每个按钮可独立切换，且相邻的已激活按钮会自动融合成一条连续的高亮色带。

- **富文本格式工具栏**：在 `Mode="ToggleGroupMode.Multiple"` 下组合粗体、斜体、下划线按钮，使相邻开启项无缝相连。
- **视图或对齐方式切换**：在 `Single` 模式下提供列表/网格/看板切换或左/中/右对齐，享受平滑滑动的强调底纹。
- **紧凑工具栏规格**：在密集的编辑器工具栏中使用 `ControlSize.Small`（`28px` 高度），在主操作条中使用 `ControlSize.Large`（`40px` 高度）。
- **单选项可用性控制**：通过 `ToggleGroupOption.IsEnabled = false` 禁用单个高阶选项（如 `"Board (Pro)"`），同时保持整行其余按钮可用。

## 何时不用

- **带凸起滑块的页面级视图切换**：用于面板或页面上方的视图模式切换时，请使用 [分段控件](/arc/segmented-control)。
- **关联独立内容面板的选项卡**：请使用 [选项卡](/arc/tabs)。
- **单一二元开关设置**：即时开关请使用 [开关](/arc/switch)，表单勾选项请使用 [复选框](/arc/checkbox)。
- **需要文字描述的互斥选项**：请使用 [单选组](/arc/radio-group) 或 [单选卡片](/arc/radio-cards)。
- **支持自动换行的多行筛选标签**：选项较多需要折行时，请使用 [标签组](/arc/chip-group)。

## 用法

安装 `AwAUI.Arc`，并确保在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<ToggleGroup Label="Text formatting"
             Mode="ToggleGroupMode.Multiple"
             SelectedValues="@_styles.Value"
             SelectedValuesChanged="v => _styles.Value = v"
             Options="_formattingOptions" />

@code {
    readonly State<IReadOnlyList<string>> _styles = new(["bold", "italic"]);
    readonly ToggleGroupOption[] _formattingOptions =
    [
        new("bold", Icon: ArcIcons.Bold, AriaLabel: "Bold"),
        new("italic", Icon: ArcIcons.Italic, AriaLabel: "Italic"),
        new("underline", Icon: ArcIcons.Underline, AriaLabel: "Underline"),
    ];
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var alignment = new State<string>("list");

new ToggleGroup
{
    Label = "Layout",
    Mode = ToggleGroupMode.Single,
    Value = alignment.Value,
    ValueChanged = v => alignment.Value = v,
    Options =
    [
        new ToggleGroupOption("list", "List", ArcIcons.List),
        new ToggleGroupOption("grid", "Grid", ArcIcons.LayoutGrid),
        new ToggleGroupOption("board", "Board (Pro)", ArcIcons.Columns2, IsEnabled: false),
    ],
};
```

### 纯图标按钮的无障碍命名

当 `ToggleGroupOption` 省略 `Label`、仅显示 `Icon` 时，请务必传入 `AriaLabel`（例如 `new("bold", Icon: ArcIcons.Bold, AriaLabel: "Bold")`），确保屏幕阅读器能够播报清晰的操作含义，而不是直接读出原始 `Value`。

## 示例

### 文本格式化与实时预览

`ToggleGroupMode.Multiple` 会将相邻激活项无缝连接为连续的 `bg-accent-subtle` 高亮色带，非常适合富文本编辑器工具栏。

<Demo name="Text formatting & live preview" />

### 尺寸规格与禁用单项

对比 `Small`、`Medium`、`Large` 三种按钮高度，或在不锁定整组的前提下通过 `IsEnabled: false` 禁用单个选项。

<Demo name="Sizes & disabled options" />

## 结构与状态

### 结构

1. **行容器（`arc-toggle-group`）**：圆角带边框容器（`rounded-control border border-border bg-surface p-0.5 shadow-resting`）；`Single` 模式下项间距为 `gap-0.5`，`Multiple` 模式下为 `gap-0` 以便相邻激活胶囊紧密衔接。
2. **滑动高亮（`arc-toggle-group-indicator`）**：仅在 `Single` 模式下渲染（`bg-accent-subtle`），经 `ArcLayoutWatch` 测量后定位在当前激活按钮之下。
3. **切换按钮（`arc-toggle-group-item`）**：每个按钮渲染可选前置 `SvgDocument` 图标（`ArcParts.Glyph`）与可选 `Label` 文本。

### 变体与尺寸

- **`ControlSize.Small`**：`h-7 px-2.5 text-xs gap-1.5`（`28px` 高），搭配 `14px`（`size-3.5`）图标。
- **`ControlSize.Medium`**（默认）：`h-9 px-3 text-sm gap-1.5`（`36px` 高），搭配 `16px`（`size-4`）图标。
- **`ControlSize.Large`**：`h-10 px-3.5 text-sm gap-2`（`40px` 高），搭配 `16px`（`size-4`）图标。

### 交互状态

- **单选与多选模式**：`Single` 模式下点击已激活项会保持选中，可通过 `Value` / `DefaultValue` / `ValueChanged`（或 `SelectedValues`）绑定；`Multiple` 模式下每项独立开关，相邻激活按钮的内侧圆角自动拼接为直角（`rounded-none`、`rounded-l-none` 或 `rounded-r-none`）。
- **禁用态（`Disabled` 或 `option.IsEnabled == false`）**：置灰不可用按钮（`disabled:opacity-40 disabled:pointer-events-none`），并在键盘方向键导航中自动跳过。

### 组合与通用属性

`ToggleGroup` 支持 `Class`（合并到 `arc-toggle-group` 根容器）以及 `Rest`（将未匹配属性透传至根元素）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`, `--arc-accent-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-border`, `--arc-foreground`, `--arc-secondary`, `--arc-radius-control`, `--arc-focus-ring`

## 动效

- **单选滑动高亮**：在 `Single` 模式下切换选项时，`arc-toggle-group-indicator` 以 `220ms` `ease-arc-morph` 平滑动画更新 `transform` 与 `width`，直接通过 `SetStyleOverrides` 驱动，避免额外重绘。
- **多选连续融合**：相邻激活项即时拼合共用圆角形成统一色带，同时文字与图标色彩柔和过渡。
- **动效等级**：遵循 `ArcThemeManager.MotionLevel`：**Full** 播放 `220ms` 形变滑动，**Reduced** 减弱空间移动，**Off** 立即到位。

## 无障碍与键盘

- **语义角色**：根容器设置 `role="group"`，并在提供 `Label` 时自动写入 `aria-label`。
- **ARIA 属性**：每个按钮维护 `aria-pressed="true"|"false"` 与 `data-state="on"|"off"`，并使用 `opt.AriaLabel ?? opt.Label ?? opt.Value` 作为无障碍名称；装饰性滑动指示器标记 `aria-hidden="true"`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowRight` | 将焦点移至下一个可用选项（末尾循环回首项）。 |
| `ArrowLeft` | 将焦点移至上一个可用选项（首项循环至末项）。 |
| `Home` | 将焦点移至第一个可用选项。 |
| `End` | 将焦点移至最后一个可用选项。 |
| `Space` / `Enter` | 切换或选中当前聚焦的选项。 |

## API 参考

`ToggleGroup` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultValue` | `string?` | `null` | `Single` 模式下非受控的默认选中值。 |
| `Disabled` | `bool` | `false` | 禁用组内所有选项的交互。 |
| `Label` | `string?` | `null` | 分组的无障碍名称（例如 `"Alignment"` 或 `"Text formatting"`）。 |
| `Mode` | `ToggleGroupMode` | `Single` | 选择模式：`Single`（单选滑动高亮）或 `Multiple`（多选融合胶囊）。 |
| `Size` | `ControlSize` | `Medium` | 按钮高度规格（`Small`、`Medium`、`Large`）。 |
| `Value` | `string?` | `null` | 受控选中的单选值（`Single` 模式便捷属性）。 |
| `DefaultSelectedValues` | `IReadOnlyList<string>?` | `null` | 非受控模式下的初始选中值集合。 |
| `Options` | `IReadOnlyList<ToggleGroupOption>` | `[]` | 行内渲染的切换按钮选项列表。 |
| `SelectedValues` | `IReadOnlyList<string>?` | `null` | 受控选中值列表（适用于 `Multiple` 或 `Single` 模式）。 |
| `SelectedValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | 选中值集合发生变化时触发的回调。 |
| `ValueChanged` | `Action<string>?` | `null` | 单选值发生变化时触发的回调。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |

## 配套类型

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑 `28px`（`h-7`）按钮，搭配 `14px` 图标。 |
| `Medium` | `1` | 默认 `36px`（`h-9`）按钮，搭配 `16px` 图标。 |
| `Large` | `2` | 宽松 `40px`（`h-10`）按钮，搭配 `16px` 图标。 |

### `ToggleGroupMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Single` | `0` | 最多激活一项；选择另一项时高亮底纹平滑滑动过去。 |
| `Multiple` | `1` | 每项独立开关；相邻激活项自动连接为统一的高亮色带。 |

### `ToggleGroupOption`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 切换选项对应的唯一标识值。 |
| `Label` | `string?` | `null` | 按钮内显示的可选文本标签。 |
| `Icon` | `SvgDocument?` | `null` | 通过 `ArcParts.Glyph` 渲染的可选前置图标。 |
| `AriaLabel` | `string?` | `null` | 纯图标选项或自定义屏幕阅读器播报使用的无障碍标签。 |
| `IsEnabled` | `bool` | `true` | 控制该单独选项是否允许聚焦与切换。 |

## 相关组件

- [分段控件](/arc/segmented-control)：带凸起滑块的紧凑模式切换器。
- [开关](/arc/switch)：42x24 / 34x20 胶囊开关，具备弹簧滑块位移动效。
- [复选框](/arc/checkbox)：支持勾选、未勾选与半选状态的圆角复选框。
- [单选组](/arc/radio-group)：带清晰强调色圆点指示器的互斥选项列表。
- [标签组](/arc/chip-group)：支持多行折行的多选筛选标签栏。

## 源码

- `src/AwA.Arc.Primitives/Toggles/ToggleGroup.cs`
- NuGet 包：`AwAUI.Arc`
