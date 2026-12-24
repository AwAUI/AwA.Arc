---
title: "搜索框 (SearchField)"
summary: "基于 Input 构建的常驻搜索输入框，自带前置放大镜图标、空态快捷键徽章与一键清空按钮。"
---

<Demo name="Filter list" />

## 何时使用

`SearchField` 是用于在页面上直接筛选当前可见表格、列表、日志或设置项的标准常驻搜索框。它基于[输入框 (Input)](/arc/input)（`InputType="search"`）构建，左侧固定前置搜索图标，输入为空时在右侧展示可选的 `Kbd` 快捷键徽章（`ShortcutHint`），一旦输入字符即平滑切换为无障碍 `Clear search` 清空按钮，并在点击清空后自动将焦点交还输入框。

- **原位筛选表格、列表或目录**：放在[表格 (Table)](/arc/table) 或[数据网格 (DataGrid)](/arc/data-grid) 上方，在 `ValueChanged` 回调中即时收窄可见行。
- **按编号或关键词回车检索**：绑定 `OnSubmit`，让用户在输入完编号（如 `inv_2026_0412`）后按下 `Enter` 触发详情跳转或服务端查询。
- **带全局快捷键提示的工具栏**：设置 `ShortcutHint="⌘K"` 或 `"/"`，在不影响输入区域的前提下向用户提示快捷唤起方式。

## 何时不用

- **页眉中平时收起为圆形图标、点击后展开结果面板**：请使用[展开式搜索 (ExpandingSearch)](/arc/expanding-search)。
- **需要挂载自定义非抢焦下拉结果浮层**：请使用[搜索弹出框 (SearchBox)](/arc/search-box)。
- **从固定选项列表中选择并保存表单值**：请使用[组合框 (Combobox)](/arc/combobox) 或[选择器 (Select)](/arc/select)。
- **用于收集需要保存的普通表单字段（如姓名或标题）**：请使用[输入框 (Input)](/arc/input) 或[多行文本框 (Textarea)](/arc/textarea)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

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

<SearchField Value="@_query.Value"
             ValueChanged="v => _query.Value = v"
             OnSubmit="RunSearch"
             Placeholder="筛选组件..."
             ShortcutHint="⌘K" />

@code {
    readonly State<string> _query = new("");
    void RunSearch(string term) => Console.WriteLine(term);
}
```

### C# 代码用法

```csharp
using AwA.Arc;

var query = new State<string>("");

new SearchField
{
    Value = query.Value,
    ValueChanged = v => query.Value = v,
    OnSubmit = term => RunSearch(term),
    Placeholder = "筛选组件...",
    ShortcutHint = "⌘K",
    Size = ControlSize.Medium,
};
```

### 尺寸预设

支持 `ControlSize.Small`（36 px，适合紧凑筛选栏）、`ControlSize.Medium`（44 px，默认）以及 `ControlSize.Large`（50 px，适合目录或帮助中心主搜索栏）。

<Demo name="Sizes" />

## 结构与状态

### 结构组成

1. **底层 `Input` 外壳**（`data-slot="arc-search-field"`）：使用 `InputType="search"` 与 `FieldVariant.Outline` 外观，高度由 `Size` 控制。
2. **前置搜索图标**：不可收缩的 16 px `ArcIcons.Search` 图标，采用 `text-muted` 弱化色且禁用指针穿透（`pointer-events-none`）。
3. **尾部动态插槽**：当查询非空且未禁用时显示 `Clear search` 图标按钮（`data-slot="arc-search-clear"`、`size-6 -mr-1 rounded-pill`）；当查询为空且设置了 `ShortcutHint` 时显示 `<Kbd Text="@ShortcutHint" />` 快捷键徽章。

### 交互状态

- **受控 / 非受控**（`Value` 与内部 `ControllableState<string>`）：传入 `Value` + `ValueChanged` 由外部管理查询词，或省略 `Value` 并监听 `ValueChanged` / `OnSubmit`。
- **禁用状态**（`Disabled`）：隐藏清空按钮、降低输入外壳透明度（`opacity-50`）并阻止输入交互。

### 最佳实践

- 查询远程接口时对 `ValueChanged` 做防抖处理，或改用 `OnSubmit` 触发请求，避免高速输入产生乱序响应。
- 将 `Placeholder` 写为具体的筛选范围提示（如 `"按客户名称或编号筛选..."`），并在筛选表格或列表时在旁展示匹配条数。
- 当周围没有可见标题或标签时，配合[字段与外框 (Field & FieldFrame)](/arc/field) 或通过 `Rest` 传入 `aria-label`。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-sm`, `--arc-control-md`, `--arc-control-lg`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## 动效

- 边框悬停与聚焦状态继承自 `Input` 的平滑 `border-color` 与 `box-shadow` 过渡，不引起工具栏尺寸跳动。

## 无障碍与键盘

- 在 `Input` 内渲染原生 `<input type="search">`，并将 `Rest` 属性（如 `aria-label`、`id`）透传至输入元素。
- 尾部清空按钮带有 `aria-label="Clear search"`，点击清空后会自动重新聚焦搜索输入框。
- 前置搜索图标设置 `pointer-events-none`，不占用额外键盘 `Tab` 停靠点。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在搜索输入框、清空按钮（显示时）与相邻控件间移动焦点。 |
| `Enter` | 携带当前查询词触发 `OnSubmit`。 |
| 清空按钮上按 `Enter` / `Space` | 清空查询、触发 `ValueChanged("")` 并把焦点交还输入框。 |

## API 参考

`SearchField` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | 禁用搜索输入并隐藏清空按钮。 |
| `Placeholder` | `string?` | `"Search..."` | 查询为空时显示的占位提示文本。 |
| `ShortcutHint` | `string?` | `null` | 查询为空时显示在尾部插槽中的可选 `Kbd` 快捷键徽章。 |
| `Size` | `ControlSize` | `Medium` | 控件高度预设（`Small`、`Medium` 或 `Large`）。 |
| `Value` | `string?` | `null` | 受控模式下的搜索查询字符串。 |
| `OnSubmit` | `Action<string>?` | `null` | 用户在搜索框中按 `Enter` 提交时触发的回调。 |
| `ValueChanged` | `Action<string>?` | `null` | 查询更新或清空时触发的回调。 |
| `Class` | `string?` | `null` | 合并到底层 `Input` 外壳的附加 Tailwind/Arc 样式类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至内部输入元素的未匹配属性字典。 |

## 配套类型

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸，36 px 高度（`--arc-control-sm`），适合密集工具栏与筛选条。 |
| `Medium` | `1` | 默认尺寸，44 px 高度（`--arc-control-md`），适合常规列表与表格搜索。 |
| `Large` | `2` | 醒目尺寸，50 px 高度（`--arc-control-lg`），适合独立搜索页或帮助中心。 |

## 相关组件

- [搜索弹出框 (SearchBox)](/arc/search-box)：带不抢占焦点的自定义锚定弹出面板的搜索框。
- [展开式搜索 (ExpandingSearch)](/arc/expanding-search)：静止为圆形图标、展开后提供排序与分组结果的搜索控件。
- [筛选工具栏 (FilterToolbar)](/arc/filter-toolbar)：组合搜索框、多维筛选与排序控件的工具栏容器。
- [输入框 (Input)](/arc/input)：无搜索专属按钮的通用单行文本输入框。

## 源码

- `src/AwA.Arc.Primitives/TextFields/SearchField.cs`
- NuGet 包：`AwAUI.Arc`
