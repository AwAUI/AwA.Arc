---
title: "属性面板"
summary: "分类分组的 NativeAOT 安全属性检查器，内置强类型行内编辑器、即时搜索、校验徽标、可拖拽分栏线与实时属性说明栏。"
---

<Demo name="Interactive PropertyGrid" />

## 何时使用

`PropertyGrid` 以双列“标签 + 编辑器”网格来检视和编辑对象或配置属性，且运行时零反射。属性既可以通过 `Items`（`PropertyGridItem` 描述符）声明式传入，也可以借助 `IPropertyGridSource` / `PropertyGridObjectBinding<T>` 无反射绑定到领域对象，并支持分类折叠、字母排序、即时搜索、嵌套子属性展开、校验提示以及底部说明栏。

- **可视化设计器、CAD 属性板与场景检查器**：集中编辑位置、对齐、内边距、圆角、色彩、标志位与嵌套子属性，自带 13 种强类型行内编辑器（`Text`、`Number`、`Boolean`、`Choice`、`SearchableChoice`、`Color`、`Slider`、`Date`、`DateTime`、`Flags`、`FilePath`、`List` 与 `ReadOnly`）。
- **工作区与运行时配置面板**：按可折叠分类整理设置项，提供已修改圆点提示、单项重置以及工具栏 **Reset All** 按钮（`ShowResetAll`）。
- **紧凑遥测与诊断信息板**：设置 `Density = PropertyGridDensity.Compact`（30 px 行高）与 `ReadOnly = true`，即可整齐展示实时运行指标而无需引入完整数据网格。
- **领域定制行内编辑器**：通过 `CustomEditor`（`Func<PropertyGridEditorContext, Node?>`）按 `EditorKey` 或条目元数据拦截特定行，嵌入快捷预设栏或专用控件。

## 何时不用

- **用户一次性填写的注册、配置向导或结账表单**：直接使用 [表单](/arc/form)、[输入框](/arc/input)、[下拉选择](/arc/select) 与 [复选框](/arc/checkbox) 手工编排布局与校验提示。
- **需要跨多条记录横向比较相同字段**：使用 [表格](/arc/table) 或 [数据网格](/arc/data-grid)。
- **无需行内属性编辑器的层级文件或树状浏览器**：使用 [树形视图](/arc/tree-view) 或 [树形表格](/arc/tree-table)。
- **通用可折叠内容区块**：使用 [手风琴](/arc/accordion)。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册 Arc 主题令牌与扩展控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<PropertyGrid Title="表面属性检查器"
              Items="@_items"
              SortMode="PropertyGridSortMode.Categorized"
              ShowSearch="true"
              ShowDescription="true"
              PropertyChanged="@ApplyProperty" />
```

### 结合 `PropertyGridItem` 的 C# 用法

```csharp
using AwA.Arc;

var inspector = new PropertyGrid
{
    Title = "Surface Inspector",
    Items =
    [
        new("title", "Title", PropertyGridKind.Text, "Arc Surface Card", "General",
            "显示在预览卡片内的标题。", DefaultValue: "Arc Surface Card"),
        new("visible", "Visible", PropertyGridKind.Boolean, true, "General",
            "控制是否显示预览卡片。", DefaultValue: true),
        new("align", "Alignment", PropertyGridKind.Choice, "Center", "Layout",
            "水平对齐方式。", DefaultValue: "Center", Choices: ["Start", "Center", "End"]),
        new("padding", "Padding", PropertyGridKind.Slider, 20.0, "Layout",
            "内边距（逻辑像素）。", DefaultValue: 20.0, Min: 8, Max: 36, Step: 2, Unit: "px"),
        new("accent", "Accent tint", PropertyGridKind.Color, "#2F6BFF", "Appearance",
            "强调条使用的十六进制颜色。", DefaultValue: "#2F6BFF"),
    ],
    PropertyChanged = (key, value) => Apply(key, value),
};
```

### 自定义编辑器工厂与紧凑遥测模式

传入 `CustomEditor` 可拦截指定行（例如根据 `context.Item.EditorKey`）并渲染快捷预设按钮栏等自定义控件；将 `Density` 切换为 `PropertyGridDensity.Compact` 并开启 `ReadOnly = true` 则适合高密度运行时指标展示。

<Demo name="Custom editor factory & compact telemetry" />

### 无反射对象绑定（`IPropertyGridSource`）

对于强类型视图模型或实现了 `INotifyPropertyChanged` 的对象，可使用零反射、100% NativeAOT 安全的 `PropertyGridObjectBinding<T>` 并传入 `Source`：

```csharp
var binding = new PropertyGridObjectBinding<CanvasSettings>(settings,
[
    new()
    {
        Key = "width",
        Label = "Width",
        Kind = PropertyGridKind.Number,
        Category = "Layout",
        DefaultValue = 800.0,
        Getter = s => s.Width,
        Setter = (s, v) => s.Width = Convert.ToDouble(v),
    },
]);

var grid = new PropertyGrid { Source = binding };
```

### 结构与布局特性

1. **顶部工具栏**：可选标题 `Title`、校验错误计数徽标（`ErrorCount`）、**Categorized / Alphabetical** 排序切换（`ShowSortToggle`）、全部展开/折叠按钮以及 **Reset All** 按钮（`ShowResetAll`）。
2. **即时搜索栏**（`ShowSearch`）：按名称、分类或描述过滤属性，实时展示匹配总数（`TotalMatchedCount`）与清空按钮。
3. **双列行与可拖拽分隔线**：默认标签列宽 `140 px`（`MinLabelWidth` `64 px`、`MinEditorWidth` `96 px`）。拖拽列分隔线时直接更新 DOM 样式，整个过程零重建（`BuildCount` 保持恒定）。
4. **校验与修改指示**：行级 `Validate` 与全局 `Validator` 会在输入无效时展示行内错误与工具栏计数（`ValidationErrors` / `ErrorCount`）；与 `DefaultValue` 不同的属性旁会显示已修改圆点标记。
5. **说明栏**（`ShowDescription`）：展示当前选中属性的名称、`TypeName` 类型徽标及 `Description` 帮助说明。

### 设计令牌

该组件及其样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 分类标题和嵌套子行的折叠箭头在展开/收起时平滑旋转，开关与悬停态遵守 `ArcThemeManager.MotionLevel` 与 `MotionLevelOverride`（**Full**、**Reduced**、**Off**）。
- 拖拽列分隔线时以帧率级命令式更新列宽，不触发任何 `Build()` 重建。

## 无障碍与键盘

- **语义角色**：`alert`（校验错误摘要）。
- **ARIA 属性**：`aria-expanded`、`aria-hidden`、`aria-invalid`、`aria-label`、`aria-live`、`aria-orientation`、`aria-pressed`、`aria-valuemin`、`aria-valuenow`。
- 每行均暴露属性名称、展开状态与校验状态；校验失败时同时展示语义危险色与明确的错误提示文字。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` / `ArrowUp` | 将焦点与选中项移动到下一条或上一条可见属性行或分类标题。 |
| `Home` / `End` | 跳转至第一条或最后一条可见行。 |
| `ArrowRight` | 展开已折叠的分类或嵌套父属性行。 |
| `ArrowLeft` | 收起已展开的分类或嵌套父属性行。 |
| `Enter` / `Space` | 触发聚焦的分类标题折叠切换或进入行内编辑器。 |

## API 参考

`PropertyGrid` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Categorized` | `bool` | `true` | 当 `SortMode` 为 null 时，默认在可折叠分类标题下分组展示属性。 |
| `DefaultExpandNested` | `bool` | `false` | 为 true 时嵌套的 `Children` 子属性默认处于展开状态。 |
| `DefaultLabelWidth` | `double` | `140` | 标签列的初始宽度（逻辑像素）。 |
| `Density` | `PropertyGridDensity?` | `null` | `Regular`（40 px 行高）或 `Compact`（30 px 行高）；为 null 时跟随 `ArcThemeManager`。 |
| `EmptyText` | `string` | `"No matching properties."` | 无属性或搜索无匹配项时显示的提示文案。 |
| `FilterText` | `string?` | `null` | 受控搜索过滤文本；为 null 时由组件内部维护。 |
| `LabelWidth` | `double?` | `null` | 受控标签列宽度（逻辑像素）。 |
| `MinEditorWidth` | `double` | `96` | 编辑器列的最小宽度限制（逻辑像素）。 |
| `MinLabelWidth` | `double` | `64` | 标签列的最小宽度限制（逻辑像素）。 |
| `MiscCategoryText` | `string` | `"General"` | 未指定 `Category` 的属性归入的默认分类名。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 覆盖 `ArcThemeManager.MotionLevel`（`Full`、`Reduced` 或 `Off`）。 |
| `ReadOnly` | `bool` | `false` | 禁用所有行内编辑器与重置操作。 |
| `SearchPlaceholder` | `string` | `"Search properties..."` | 搜索输入框的占位提示文本。 |
| `SelectedKey` | `string?` | `null` | 受控当前选中属性的键名。 |
| `ShowDescription` | `bool` | `true` | 是否在底部显示选中属性的说明栏。 |
| `ShowResetAll` | `bool` | `true` | 是否在工具栏中显示全部重置（Reset All）按钮。 |
| `ShowSearch` | `bool` | `true` | 是否显示带匹配计数的即时搜索栏。 |
| `ShowSortToggle` | `bool` | `true` | 是否在工具栏显示分类/字母排序切换与全部展开/收起按钮。 |
| `SortMode` | `PropertyGridSortMode?` | `null` | 受控排序模式（`Categorized` 或 `Alphabetical`）。 |
| `Source` | `IPropertyGridSource?` | `null` | 无反射 `IPropertyGridSource` 适配器（设置后优先于 `Items`）。 |
| `Title` | `string?` | `null` | 可选的面板顶部标题。 |
| `Items` | `IReadOnlyList<PropertyGridItem>` | `[]` | 当 `Source` 为 null 时使用的 AOT 安全属性描述符列表。 |
| `CustomEditor` | `Func<PropertyGridEditorContext, Node?>?` | `null` | 可选自定义行内编辑器工厂，在内置编辑器之前调用。 |
| `FilterTextChanged` | `Action<string>?` | `null` | 搜索过滤文本发生变化时触发。 |
| `LabelWidthChanged` | `Action<double>?` | `null` | 拖拽或重置列分隔线结束时触发。 |
| `OnBrowseFile` | `Action<PropertyGridItem, Action<string>>?` | `null` | 未提供条目级 `OnBrowse` 时，`FilePath` 行的全局浏览回调。 |
| `OnReady` | `Action<PropertyGrid>?` | `null` | 组件挂载完成后触发，传出实例供命令式调用或测试检查。 |
| `PropertyChanged` | `Action<string, object?>?` | `null` | 任意属性值被编辑或重置为 `DefaultValue` 时触发。 |
| `SelectedKeyChanged` | `Action<string>?` | `null` | 选中某条属性行时触发。 |
| `SortModeChanged` | `Action<PropertyGridSortMode>?` | `null` | 排序模式切换时触发。 |
| `Validator` | `Func<PropertyGridItem, object?, string?>?` | `null` | 除条目自身 `Validate` 外附加的全局校验回调。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配属性集合。 |
| `ActiveSelectedKey` | `string?` | `只读` | 当前实际选中的属性键名。 |
| `ActiveSortMode` | `PropertyGridSortMode` | `只读` | 当前生效的排序模式（`Categorized` 或 `Alphabetical`）。 |
| `BuildCount` | `int` | `只读` | `Build` 执行次数（拖拽分栏线期间保持不变）。 |
| `CurrentLabelWidth` | `double` | `只读` | 当前标签列宽度（逻辑像素）。 |
| `ErrorCount` | `int` | `只读` | 当前校验错误总数。 |
| `ProjectionCount` | `int` | `只读` | 已执行的分类/搜索/排序投影计算次数。 |
| `RealizedRowCount` | `int` | `只读` | 当前已挂载到 DOM 的属性行数（不含折叠行）。 |
| `TotalMatchedCount` | `int` | `只读` | 匹配当前搜索条件的属性总数（含折叠分类中的条目）。 |
| `ValidationErrors` | `IReadOnlyDictionary<string, string>` | `只读` | 按属性 `Key` 索引的当前校验错误快照。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整的弹簧动画与过渡效果。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，禁用空间弹簧。 |
| `Off` | `2` | 立即完成状态切换，禁用动画。 |

### `PropertyGridDensity`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Regular` | `0` | 标准行密度（40 px 行高）。 |
| `Compact` | `1` | 紧凑遥测行密度（30 px 行高）。 |

### `PropertyGridEditorContext`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Item` | `PropertyGridItem` | `—` | 当前正在构建的属性行描述符。 |
| `Value` | `object?` | `—` | 该属性当前的有效值。 |
| `IsReadOnly` | `bool` | `—` | 面板或当前条目是否处于只读状态。 |
| `IsModified` | `bool` | `—` | 当前值是否不同于 `Item.DefaultValue`。 |
| `SetValue` | `Action<object>` | `—` | 用于提交新属性值的回调委托。 |
| `ResetValue` | `Action` | `—` | 用于将该行重置为 `Item.DefaultValue` 的回调委托。 |

### `PropertyGridItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 传递给回调与校验映射的唯一属性键。 |
| `Label` | `string` | `—` | 显示在左侧标签列的可读名称。 |
| `Kind` | `PropertyGridKind` | `—` | 右侧值列渲染的内置行内编辑器类型。 |
| `Value` | `object?` | `null` | 属性的初始值或当前值。 |
| `Category` | `string` | `"General"` | `SortMode` 为 `Categorized` 时使用的分类标题。 |
| `Description` | `string?` | `null` | 选中时显示在底部说明栏的帮助文案。 |
| `DefaultValue` | `object?` | `null` | 用于计算修改指示点及重置操作的默认值。 |
| `Choices` | `IReadOnlyList<string>?` | `null` | 供 `Choice`、`SearchableChoice` 与 `Flags` 使用的可选项列表。 |
| `Min` | `double` | `0` | `Number` 与 `Slider` 编辑器的最小值下限。 |
| `Max` | `double` | `100` | `Number` 与 `Slider` 编辑器的最大值上限。 |
| `Step` | `double` | `1` | `Number` 与 `Slider` 编辑器的步进增量。 |
| `Unit` | `string?` | `null` | 显示在数值或滑块旁的可选单位后缀（如 `"px"`）。 |
| `ReadOnly` | `bool` | `false` | 单独禁用该属性行的编辑。 |
| `TypeName` | `string?` | `null` | 显示在底部说明栏的可选类型名称徽标。 |
| `EditorKey` | `string?` | `null` | 透传给 `CustomEditor` 的自定义编辑器标识键。 |
| `Order` | `int` | `0` | 分类内部的可选排序权重（0 表示保留声明顺序）。 |
| `Children` | `IReadOnlyList<PropertyGridItem>?` | `null` | 用于子对象或集合展开的可选嵌套子属性列表。 |
| `DefaultExpanded` | `bool` | `false` | 为 true 时嵌套的 `Children` 默认展开。 |
| `Validate` | `Func<object?, string?>?` | `null` | 可选单行校验回调，无效时返回错误消息，有效返回 null。 |
| `FileFilter` | `string?` | `null` | `PropertyGridKind.FilePath` 使用的可选文件格式过滤提示。 |

### `PropertyGridKind`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Text` | `0` | 单行文本输入框编辑器。 |
| `Number` | `1` | 支持范围、步进与单位后缀的数值编辑器。 |
| `Boolean` | `2` | 布尔开关编辑器。 |
| `Choice` | `3` | 基于 `Choices` 的下拉选择编辑器。 |
| `Color` | `4` | 带色块预览的十六进制颜色选择器。 |
| `Slider` | `5` | 结合数值显示的滑动条编辑器。 |
| `ReadOnly` | `6` | 不可编辑的格式化只读文本显示。 |
| `SearchableChoice` | `7` | 适合长 `Choices` 列表的可搜索下拉组合框编辑器。 |
| `Date` | `8` | 日期选择器编辑器。 |
| `DateTime` | `9` | 日期与时间组合编辑器。 |
| `Flags` | `10` | 基于 `Choices` 的多选标志位芯片编辑器。 |
| `FilePath` | `11` | 带 `OnBrowse` / `OnBrowseFile` 浏览触发按钮的文件路径编辑器。 |
| `List` | `12` | 可展开的列表/集合子项编辑器。 |

### `PropertyGridSortMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Categorized` | `0` | 在可折叠的分类标题下分组展示属性行。 |
| `Alphabetical` | `1` | 按字母顺序平铺展示所有匹配的属性行。 |

## 相关组件

- [输入框](/arc/input)、[数字输入框](/arc/number-field)、[开关](/arc/switch)、[下拉选择](/arc/select)、[取色器](/arc/color-picker) 与 [日期选择器](/arc/date-picker)：用于手工搭建表单的基础输入控件。
- [表格](/arc/table) 与 [数据网格](/arc/data-grid)：面向多条同构记录的横向表格展示。
- [树形视图](/arc/tree-view) 与 [树形表格](/arc/tree-table)：树形层级浏览与多列树表。
- [手风琴](/arc/accordion)：可折叠分组的内容面板。

## 源码

- `src/AwA.Arc.Extras/Editors/PropertyGrid.cs`
- `src/AwA.Arc.Extras/Editors/PropertyGrid/PropertyGridAdapter.cs`
- NuGet 包：`AwAUI.Arc`
