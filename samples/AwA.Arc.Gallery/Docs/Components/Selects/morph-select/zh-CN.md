---
title: "变形选择"
summary: "紧凑触发器展开为分组选项面板，支持图标、尾部元信息与长列表自动搜索。"
---

<Demo name="Grouped AI model selector" />

## 何时使用

`MorphSelect` 是一款面向属性面板、AI 模型切换器和紧凑工具栏的单值选择器。触发器按内容自适应宽度（`w-fit min-w-[160px]`），点击后展开为可配置宽度的悬浮面板（`PanelWidth`），支持分组标题、前置图标、右侧对齐的元信息（`Meta`），并在选项超过 8 个时自动出现搜索框。

- **AI 模型与供应商切换**：按供应商（如 `Anthropic`、`OpenAI`、`Google`）分组展示模型，并在 `Meta` 中附带上下文窗口或延迟信息。
- **云区域与部署环境选择**：在地理大区标题（`Americas`、`Europe`、`Asia Pacific`）下排列区域列表，并在右侧展示区域代码。
- **工具栏右对齐选择器**：配合 `Size = ControlSize.Small` 与 `PanelAlignment = MorphSelectAlignment.End`，使面板向左上方空间内展开，避免贴边裁切。
- **配置与属性检查器**：在触发器上方搭配可选 `Label`，切换值时触发柔和的模糊替换（`ArcBlurSwap`）文本动画。

## 何时不用

- **需要全宽输入风格与多行描述的搜索表单**：请使用 [组合框](/arc/combobox)，支持副标题描述与全宽触发框。
- **需要同时选择多个值**：请使用 [多选](/arc/multi-select)。
- **执行操作命令而非持久化状态值**：重命名、复制或归档等菜单操作请使用 [下拉菜单](/arc/dropdown-menu)。
- **只需 2–4 个选项且希望全部常驻可见**：请使用 [分段控制器](/arc/segmented-control) 或 [标签组](/arc/chip-group)。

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

<MorphSelect Label="模型"
             Options="_models"
             Value="@_model.Value"
             ValueChanged="v => _model.Value = v"
             Placeholder="选择模型"
             PanelWidth="300" />

@code {
    readonly State<string> _model = new("claude-sonnet");
    readonly MorphSelectOption[] _models =
    [
        new("claude-sonnet", "Claude Sonnet", Group: "Anthropic", Meta: "200k", Icon: ArcIcons.Sparkles),
        new("gpt-4o", "GPT-4o", Group: "OpenAI", Meta: "128k", Icon: ArcIcons.Bot),
        new("gemini-pro", "Gemini Pro", Group: "Google", Meta: "1M", Icon: ArcIcons.Cpu),
    ];
}
```

### 编程式 C# 用法

```csharp
var regionPicker = new MorphSelect
{
    Label = "部署区域",
    DefaultValue = "us-east-1",
    SearchMode = MorphSelectSearchMode.On,
    SearchPlaceholder = "搜索区域...",
    PanelAlignment = MorphSelectAlignment.End,
    PanelWidth = 280,
    Size = ControlSize.Small,
    Options =
    [
        new("us-east-1", "美国东部（弗吉尼亚）", Group: "美洲", Meta: "12 ms", Icon: ArcIcons.Globe),
        new("eu-central-1", "欧洲中部（法兰克福）", Group: "欧洲", Meta: "28 ms", Icon: ArcIcons.Server),
        new("ap-northeast-1", "东京（维护中）", Group: "亚太", Meta: "—", IsEnabled: false),
    ],
    ValueChanged = next => DeployToRegion(next),
};
```

### 结构说明

1. **可选标签**（`Label`）：非空时显示在触发器上方，采用 `13px` 中等字重。
2. **紧凑触发器**：`w-fit min-w-[160px]` 的 `role="combobox"` 按钮，内含 `ArcBlurSwap` 值过渡文本、可选前置图标与双向箭头。
3. **展开面板**：`rounded-[22px]` 悬浮表面，最小宽度由 `PanelWidth`（默认 `272` px，最低 `160` px）控制，并通过 `PanelAlignment` 锚定起始或结束边缘。
4. **搜索栏**（`SearchMode`）：`Auto` 模式下当 `Options.Count > 8` 自动显示，`On` 始终显示，`Off` 永不显示；支持匹配 `Label`、`Value`、`Group` 与 `Meta`。
5. **分组选项列表**：连续相同 `Group` 的选项上方插入大写分组标题，行高至少 `36px`，展示 `Icon`、`Label`、`Meta` 与勾选标记，并配备 `ArcListHighlight` 滑动高亮。

### 紧凑工具栏对齐

将 `MorphSelect` 放置在密集编辑器或工具栏右边缘时，可设置 `Size = ControlSize.Small` 与 `PanelAlignment = MorphSelectAlignment.End`，让面板向左侧可用空间内展开而不会溢出窗口边缘。

<Demo name="Compact toolbar alignment" />

### 强制搜索与禁用状态

即使选项数量不足 8 个，也可设置 `SearchMode = MorphSelectSearchMode.On` 强制显示过滤框；若希望保留固定排序、不提供搜索，则设为 `Off`。设置 `Disabled = true` 可将整个控件锁定为 50% 不透明度，或在单条 `MorphSelectOption` 上设置 `IsEnabled = false` 禁用特定选项。

<Demo name="Forced search & disabled" />

### 尺寸与状态管理

- **`ControlSize`**：提供 `Small`（`--arc-control-sm`）、`Medium`（`--arc-control-md`，默认）和 `Large`（`--arc-control-lg`）。
- **受控与非受控**：传入 `Value` + `ValueChanged` 由外部管理状态，或通过 `DefaultValue` 启用非受控模式。

## 动效

- 切换选中项时，触发器文本使用 `ArcBlurSwap`（`ArcSwapMode.BlurSwap`）实现柔和模糊交替过渡。
- 悬浮面板采用 `animate-arc-menu-in` / `animate-arc-menu-out` 进出场动画，`ArcListHighlight` 滑动指示器随指针或键盘高亮在行间平滑移动。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放模糊交替、滑动高亮与面板过渡，**Reduced** 退化为短促淡入淡出，**Off** 立即完成切换。

## 无障碍与键盘

- 触发器带有 `role="combobox"`、`aria-haspopup="listbox"`、`aria-expanded` 与 `data-state`。
- 列表容器带有 `role="listbox"`，每个选项按钮带有 `role="option"`、`aria-selected` 与 `data-highlighted`，方向键导航会自动跳过禁用项。
- 在工具栏中省略 `Label` 时，请通过 `Rest` 传入描述性的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` / `ArrowUp`（触发器） | 打开选项面板并高亮当前选中项。 |
| `ArrowDown` / `ArrowUp`（展开时） | 将高亮移动到下一个或上一个可用选项，到达首尾时自动循环。 |
| `Home` / `End`（展开时） | 跳转到过滤列表的第一项或最后一项。 |
| `Enter`（展开时） | 选中当前高亮的可用选项并关闭面板。 |
| `Escape`（展开时） | 关闭面板但不改变选中值，同时清空搜索关键字。 |

## API 参考

`MorphSelect` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<MorphSelectOption>` | `[]` | 支持 `Group`、`Meta`、`Icon` 和 `IsEnabled` 的选项列表。 |
| `Value` | `string?` | `null` | 受控模式下的当前选中选项值。 |
| `DefaultValue` | `string` | `""` | 非受控模式下的初始选中值。 |
| `ValueChanged` | `Action<string>?` | `null` | 选中值发生变化时触发的回调。 |
| `Label` | `string?` | `null` | 显示在触发器上方的可选标题文本。 |
| `Placeholder` | `string` | `"Select"` | 未选中任何选项时显示的占位文本。 |
| `SearchMode` | `MorphSelectSearchMode` | `MorphSelectSearchMode.Auto` | 控制搜索框显示策略：`Auto`（超过 8 项自动显示）、`On` 或 `Off`。 |
| `SearchPlaceholder` | `string` | `"Search..."` | 面板内搜索输入框的占位文本。 |
| `PanelWidth` | `double` | `272` | 展开面板的最小宽度（逻辑像素）。 |
| `PanelAlignment` | `MorphSelectAlignment` | `MorphSelectAlignment.Start` | 展开面板的水平锚定边缘（`Start` 或 `End`）。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 触发器高度预设（`Small`、`Medium`、`Large`）。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘交互并降低触发器不透明度。 |
| `Class` | `string?` | `null` | 合并到触发器根元素的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的未匹配特性集合。 |

## 配套类型

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸触发器高度（`--arc-control-sm`），适合工具栏。 |
| `Medium` | `1` | 标准表单触发器高度（`--arc-control-md`）。 |
| `Large` | `2` | 较大尺寸触发器高度（`--arc-control-lg`）。 |

### `MorphSelectAlignment`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Start` | `0` | 展开面板的起始边与触发器起始边对齐。 |
| `End` | `1` | 展开面板的结束边与触发器结束边对齐（适合右对齐工具栏）。 |

### `MorphSelectSearchMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | 选项数量超过 8 个时自动显示搜索输入框。 |
| `On` | `1` | 无论选项数量多少，始终显示搜索输入框。 |
| `Off` | `2` | 始终隐藏搜索输入框。 |

### `MorphSelectOption`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 选项唯一标识值，选中时传入 `ValueChanged`。 |
| `Label` | `string` | `—` | 显示在触发器与选项行中的主标题文本。 |
| `Group` | `string?` | `null` | 可选分组名称；连续同组选项上方会插入分组标题。 |
| `Meta` | `string?` | `null` | 可选尾部元信息（如区域编码、上下文容量或价格），以弱化文本显示。 |
| `Icon` | `SvgDocument?` | `null` | 可选前置图标，在触发器与选项行中展示。 |
| `IsEnabled` | `bool` | `true` | 控制该选项是否可选。 |

## 相关组件

- [下拉选择](/arc/select)：传统全宽表单下拉框，支持描边/幽灵样式与选项描述。
- [组合框](/arc/combobox)：适用于无分组长目录的可搜索下拉控件。
- [多选](/arc/multi-select)：单行内嵌可移除标签与 `+N` 折叠的多选下拉框。
- [下拉菜单](/arc/dropdown-menu)：用于执行命令操作而非选择表单值的菜单。
- [标签组](/arc/chip-group)：平铺展示的单选或多选药丸筛选标签组。

## 源码

- `src/AwA.Arc.Primitives/Selects/MorphSelect.cs`
- NuGet 包：`AwAUI.Arc`
