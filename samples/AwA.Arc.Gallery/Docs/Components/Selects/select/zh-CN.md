---
title: "下拉选择"
summary: "支持描边与幽灵两种触发器外观、选项图标与描述文本以及完整键盘导航的弹出式单选控件。"
---

<Demo name="Playground" />

## 何时使用

`Select` 是从简短固定列表（如结算周期、币种、排序方式、部署区域）中选择单个值的默认控件。触发器展示当前所选项的图标与名称及旋转下拉箭头，点击后在其下方弹出选项菜单，方便用户快速扫读并选择。

- **账单周期与货币设置**：财务管理员在固定受支持的币种或付款周期中选定一项。
- **表格与列表工具栏排序**：配合 `Variant="FieldVariant.Ghost"` 无边框融入表头或筛选栏。
- **订阅套餐与工作区区域选择**：通过 `SelectOption` 附带 `Description` 说明和前置 `Icon`，帮助用户做出判断。
- **工单优先级与严重程度**：在 3–8 个固定等级中通过鼠标或键盘快速切换，无需多余搜索框。

## 何时不用

- **选项较长、输入关键词比滚动更快**：请使用 [组合框](/arc/combobox) 进行实时过滤搜索。
- **需要同时选择多个值**：请使用 [多选](/arc/multi-select) 将已选项以芯片形式展示。
- **只有 2–4 个且希望始终平铺展示的互斥选项**：请使用 [分段控制器](/arc/segmented-control) 或 [单选组](/arc/radio-group)。
- **需要大篇幅展示套餐价格或对比说明**：请使用 [单选卡片](/arc/radio-cards)。
- **菜单项用于执行动作命令而非保存表单值**：请使用 [下拉菜单](/arc/dropdown-menu)。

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

<FormItem Label="数据区域" Description="工作区数据存储所在集群。">
    <Select Options="_regions"
            Value="@_region.Value"
            ValueChanged="v => _region.Value = v"
            Placeholder="选择区域..." />
</FormItem>

@code {
    readonly State<string> _region = new("na");
    readonly SelectOption[] _regions =
    [
        new("na", "北美", "12 ms · 主集群", ArcIcons.Globe),
        new("eu", "欧洲", "28 ms · 符合 GDPR", ArcIcons.Server),
        new("apac", "亚太", "64 ms · 边缘副本", ArcIcons.Cloud),
    ];
}
```

### 编程式 C# 用法

```csharp
var sortSelect = new Select
{
    Options =
    [
        new("newest", "最新优先"),
        new("oldest", "最早优先"),
        new("az", "按名称 A–Z"),
        new("custom", "自定义排序（仅 Pro）", IsEnabled: false),
    ],
    DefaultValue = "newest",
    Size = ControlSize.Small,
    Variant = FieldVariant.Ghost,
    ValueChanged = sort => ApplySortOrder(sort),
};
```

### 结构说明

1. **触发器按钮**：按 `FieldVariant` 与 `ControlSize` 渲染的 `role="combobox"` 按钮，显示已选项的可选 `Icon` 与 `Label`（未选中时显示 `Placeholder`）以及可旋转的 `ChevronDown` 图标。
2. **弹出菜单**：圆角 `20px` 的悬浮面板（`p-[5px]`，最小宽度取 `12rem` 与触发器宽度中的较大者），锚定在触发器下方 4 px。
3. **可滚动选项列表**：最大高度 `max-h-64` 的 `role="listbox"` 容器，配备 `ArcListHighlight` 滑动高亮，每行最小高度 `36px`，支持 `Icon`、`Label`、可选 `Description` 与已选勾选标记。

### 触发器变体

`Variant` 默认为 `FieldVariant.Outline`（带边框与表面背景，适合表单和配置页）。将其设为 `FieldVariant.Ghost` 可移除静止状态下的边框与底色，非常适合嵌入表头、内联工具栏或紧凑操作条中，同时保留悬停/展开高亮与键盘焦点环。

<Demo name="Variant" />

### 尺寸与禁用状态

`Size` 支持 `ControlSize.Small`（`--arc-control-sm`）、`ControlSize.Medium`（`--arc-control-md`，默认）与 `ControlSize.Large`（`--arc-control-lg`）。设置 `Disabled = true` 会将触发器降至 50% 不透明度、阻止激活并自动关闭已展开的菜单；单个 `SelectOption` 也可通过 `IsEnabled: false` 置为不可选状态并在键盘导航中被跳过。

<Demo name="Sizes & Disabled" />

## 动效

- 下拉菜单使用 `animate-arc-menu-in` / `animate-arc-menu-out` 进出场过渡，触发器箭头通过 `arc-chevron` 旋转指示展开状态。
- 指针悬停或键盘切换时，`ArcListHighlight` 滑动指示器会在选项行间平滑移动。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用菜单动画、箭头旋转与高亮滑动，**Reduced** 退化为短促淡入淡出，**Off** 立即完成切换。

## 无障碍与键盘

- 触发器带有 `role="combobox"`、`aria-haspopup="listbox"`、`aria-expanded` 与 `data-state`。
- 下拉列表带有 `role="listbox"`，每个选项行带有 `role="option"`、`aria-selected` 与 `data-highlighted`。
- 使用 `FieldVariant.Ghost` 且外部没有 `<FormItem>` 标签时，请通过 `Rest` 传入描述性的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` / `ArrowUp`（触发器） | 打开下拉菜单并高亮当前已选项（未选择时高亮第一个可用项）。 |
| `ArrowDown` / `ArrowUp`（展开时） | 将高亮移动到下一个或上一个可用选项，到达首尾时自动循环。 |
| `Home` / `End`（展开时） | 跳转到列表中第一个或最后一个可用选项。 |
| `Enter` / `Space`（展开时） | 选中当前高亮的可用选项、关闭菜单并将焦点返回触发器。 |
| `Escape`（展开时） | 关闭菜单但不改变当前选中值。 |

## API 参考

`Select` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<SelectOption>` | `[]` | 选项集合，支持 `Value`、`Label`、`Description`、`Icon` 与 `IsEnabled`。 |
| `Value` | `string?` | `null` | 受控模式下的当前选中选项值。 |
| `DefaultValue` | `string` | `""` | 非受控模式下的初始选中值。 |
| `ValueChanged` | `Action<string>?` | `null` | 用户选择新选项后触发的回调。 |
| `Placeholder` | `string?` | `"Select an option..."` | 未选中任何选项时触发器显示的提示文本。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 触发器高度与字号预设（`Small`、`Medium`、`Large`）。 |
| `Variant` | `FieldVariant` | `FieldVariant.Outline` | 触发器外观变体（`Outline` 或 `Ghost`）。 |
| `Disabled` | `bool` | `false` | 禁用下拉打开交互并淡化触发器显示。 |
| `Class` | `string?` | `null` | 合并到触发器根元素的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的未匹配特性集合。 |

## 配套类型

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸触发器高度（`--arc-control-sm`），适合工具栏。 |
| `Medium` | `1` | 标准表单触发器高度（`--arc-control-md`）。 |
| `Large` | `2` | 较大尺寸触发器高度（`--arc-control-lg`）。 |

### `FieldVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Outline` | `0` | 带边框与表面背景的标准表单触发器外观。 |
| `Ghost` | `1` | 静止时无边框透明外观，适合工具栏与表头，悬停或展开时填充底色。 |

### `SelectOption`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 选项唯一标识值，选中后同步至 `Value`。 |
| `Label` | `string` | `—` | 显示在触发器与下拉列表中的主标题文本。 |
| `Description` | `string?` | `null` | 可选辅助说明文本，显示在下拉选项主标题下方。 |
| `Icon` | `SvgDocument?` | `null` | 可选前置图标，同时渲染于触发器与下拉行。 |
| `IsEnabled` | `bool` | `true` | 控制该选项是否允许被选中。 |

## 相关组件

- [组合框](/arc/combobox)：带实时搜索框的可过滤长列表下拉选择器。
- [多选](/arc/multi-select)：单行内嵌可移除标签与 `+N` 折叠的多选下拉控件。
- [变形选择](/arc/morph-select)：支持分组标题、尾部元信息与自动搜索的紧凑选择器。
- [分段控制器](/arc/segmented-control)：平铺展示 2–4 个常驻选项的胶囊切换器。
- [下拉菜单](/arc/dropdown-menu)：用于执行动作命令而非保存表单值的菜单。

## 源码

- `src/AwA.Arc.Primitives/Selects/Select.cs`
- NuGet 包：`AwAUI.Arc`
