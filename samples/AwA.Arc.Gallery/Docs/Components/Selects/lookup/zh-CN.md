---
title: "表格查找"
summary: "支持编码/名称/助记码搜索、分页、最近使用、收藏夹与快速新建的多列表格下拉及弹窗选择器。"
---

<Demo name="Dropdown multi-column lookup" />

## 何时使用

`Lookup` 是一款面向结构化主数据的企业级记录选择器，适用于单行文本标签不足以区分记录的场景。用户可以在对齐的多列表格（如 `编码`、`名称`、`助记码` 及自定义列）中浏览数据，使用本地或异步远程分页检索，在 **All**、**Recent** 与 **Favorites** 标签页间切换，并可一键将下拉表格放大为模态对话框。

- **会计科目与成本中心选择**：财务人员可通过科目编码（如 `6100`）、名称或助记首字母（`OPEX`）在等宽对齐列中精准定位。
- **组织机构、仓库与网点选取**：运营人员按编码或大区筛选网点，收藏常用节点，并从最近使用列表中快速回选。
- **海量远程 ERP / CRM 目录**：接入 `LoadAsync` 实现带防抖与 `CancellationToken` 取消支持的远程分页查询（`LookupQuery` / `LookupPageResult`），内置加载指示与失败重试。
- **弹窗草稿式批量多选**：配置 `Mode="LookupMode.Modal"` 与 `SelectionMode="LookupSelectionMode.Multiple"`，让用户在点击 **Confirm** 前自由调整多选草稿。
- **检索未命中时快速新建**：通过 `OnQuickCreate` 或 `QuickCreateSlot`，直接带入当前搜索词创建缺失记录。

## 何时不用

- **简短的单列选项**：只有 3–10 个带标题和简单描述的选项时，请使用 [下拉选择](/arc/select)。
- **轻量单列搜索下拉**：不需要多列表格、分页或弹窗确认时，请使用 [组合框](/arc/combobox)。
- **轻量多选标签**：仅需从扁平列表多选并折叠展示芯片时，请使用 [多选](/arc/multi-select)。
- **页面内常驻浏览的数据表格**：用于直接阅读、排序和行内操作而非表单选值时，请使用 [数据表格](/arc/data-grid) 或 [表格](/arc/table)。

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

<Lookup Items="_branches"
        Columns="_columns"
        PageSize="5"
        Value="@_selectedKey.Value"
        ValueChanged="v => _selectedKey.Value = v"
        Placeholder="选择分支机构..."
        SearchPlaceholder="搜索编码、名称或助记码..." />

@code {
    readonly State<string> _selectedKey = new("bj");
    readonly LookupColumn[] _columns =
    [
        new("code", "编码", Width: "100px"),
        new("name", "名称"),
        new("region", "区域", Width: "96px"),
    ];
    readonly LookupItem[] _branches =
    [
        new("bj", "ORG-001", "北京总部", "BJHQ", Fields: new Dictionary<string, string?> { ["region"] = "华北" }),
        new("sh", "ORG-002", "上海研发", "SHRD", Fields: new Dictionary<string, string?> { ["region"] = "华东" }),
    ];
}
```

### 编程式 C# 用法

```csharp
var lookup = new Lookup
{
    Items = branches,
    Columns =
    [
        new("code", "编码", Width: "100px"),
        new("name", "名称"),
        new("mnemonic", "助记码", Width: "96px"),
    ],
    PageSize = 8,
    DebounceMs = 150,
    MnemonicMatcher = (item, query) =>
        item.Mnemonic?.Contains(query, StringComparison.OrdinalIgnoreCase) == true,
    OnQuickCreate = query => OpenCreateBranchDialog(query),
    ItemSelected = item => Console.WriteLine(item?.Name ?? "已清空"),
};
```

### 结构说明

1. **触发器**：`role="combobox"` 按钮；单选模式下显示 `"{Code} · {Name}"`，多选模式下显示可移除标签与 `"+N"` 折叠徽章（`MaxVisibleChips`），并包含可选清除按钮（`IsClearable`）及下拉/放大镜图标。
2. **搜索与扩展栏**：打开后自动聚焦的搜索输入框（`aria-autocomplete="list"`），支持异步加载旋转指示器、一键清空搜索按钮，以及将下拉面板切换为模态框的展开按钮（`AllowExpandToModal`）。
3. **范围标签页**（`ShowRecent`、`ShowFavorites`）：支持在 `All`、`Recent (N)` 与 `Favorites (N)` 之间切换，自动记录最多 `MaxRecentItems` 条最近选择。
4. **多列表格区域**：具备语义化表头与可滚动行（`role="grid"`、`role="columnheader"`、`role="gridcell"`），多选模式下附带复选框列，开启收藏时附带星标切换按钮。
5. **页脚与弹窗操作区**：展示总记录数或 `QuickCreateSlot` / `OnQuickCreate` 入口、多页时的分页翻页器，以及弹窗模式下的 **Cancel** / **Confirm** 草稿提交按钮。

### 模态弹窗多选

设置 `Mode = LookupMode.Modal` 与 `SelectionMode = LookupSelectionMode.Multiple` 后，触发器会打开居中的模态表格选择器（最大宽度 `min(780px, calc(100%-2rem))`，最大高度 `85vh`）。弹窗内的勾选先暂存为草稿，直到点击 **Confirm** 才写入 `Values` / `Value`；点击 **Cancel** 或按 `Escape` 则放弃草稿改动。即便默认使用 `Dropdown` 模式，只要保持 `AllowExpandToModal = true`，用户也可随时点击右上角扩展图标切换为弹窗视图。

<Demo name="Modal multi-select" />

### 异步远程加载与助记码匹配

- 配置 `LoadAsync`（`LookupAsyncLoader`）即可通过 `LookupQuery(SearchText, PageIndex, PageSize)` 按页拉取远程数据并返回 `LookupPageResult(Items, TotalCount)`。
- 内置防抖（`DebounceMs`，默认 `150` ms）与 `CancellationToken` 自动取消机制，可自动丢弃过期请求；加载失败时展示 `role="alert"` 错误条与 **Retry** 重试按钮。
- 通过 `MnemonicMatcher` 可注入拼音首字母、五笔或自定义模糊匹配规则，与内置针对 `Code`、`Name`、`Mnemonic`、`Description` 及 `Fields` 的子串匹配组合生效。

## 动效

- 下拉表格面板使用 `animate-arc-menu-in` / `animate-arc-menu-out` 过渡，模态框背景遮罩与对话框容器使用 `animate-arc-backdrop-in` / `animate-arc-dialog-in`。
- 行高亮背景、多选复选框与星标收藏按钮在悬停、激活与选中态之间平滑过渡。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用面板与弹窗进出场动画，**Reduced** 退化为短促淡入淡出，**Off** 立即完成显示与隐藏。

## 无障碍与键盘

- **语义角色**：触发器为 `combobox`，筛选页签为 `tablist` / `tab`，表格为 `grid` / `columnheader` / `row` / `gridcell`，错误提示为 `alert`，结果数播报使用 `status`（`aria-live="polite"`）。
- **ARIA 属性**：`aria-expanded`、`aria-haspopup`（`"grid"` 或 `"dialog"`）、`aria-controls`、`aria-activedescendant`、`aria-autocomplete`、`aria-multiselectable`、`aria-rowindex`、`aria-colindex`、`aria-checked`、`aria-selected` 与 `aria-pressed`。
- 提供 `Open(LookupMode?)` 与 `Close()` 实例方法，便于外部以编程方式打开指定视图或关闭并清理待处理异步请求。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` / `ArrowUp` / `Enter` / `Space`（触发器） | 按当前 `Mode` 打开查找选择器并聚焦搜索框。 |
| `ArrowDown` / `ArrowUp`（展开时） | 在当前页的表格行之间上下移动激活行高亮。 |
| `Home` / `End`（展开时） | 跳转到当前页的第一行或最后一行。 |
| `PageDown` / `PageUp`（展开时） | 存在多页时向后或向前翻页。 |
| `Enter`（展开时） | 选中当前激活行（单选下拉模式立即提交；弹窗或多选模式切换/确认选择）。 |
| `Escape`（展开时） | 搜索框有内容时先清空关键字；为空时关闭选择器并将焦点返回触发器。 |

## API 参考

`Lookup` 的公开属性、只读状态与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<LookupItem>` | `[]` | 本地数据集，用于过滤、最近使用与收藏解析。 |
| `Columns` | `IReadOnlyList<LookupColumn>?` | `Code/Name/Mnemonic` | 下拉或弹窗表格中渲染的列定义列表。 |
| `LoadAsync` | `LookupAsyncLoader?` | `null` | 可选的带防抖与取消支持的异步分页加载委托。 |
| `MnemonicMatcher` | `Func<LookupItem, string, bool>?` | `null` | 自定义拼音/首字母匹配谓词（与默认匹配取逻辑或）。 |
| `Mode` | `LookupMode` | `LookupMode.Dropdown` | 展示表面模式：`Dropdown`（下拉）或 `Modal`（弹窗）。 |
| `AllowExpandToModal` | `bool` | `true` | 在下拉模式下是否显示“放大为弹窗”按钮。 |
| `SelectionMode` | `LookupSelectionMode` | `LookupSelectionMode.Single` | 选择基数模式：`Single`（单选）或 `Multiple`（多选）。 |
| `Value` | `string?` | `null` | 单选模式下的受控选中项键。 |
| `DefaultValue` | `string` | `""` | 单选非受控模式下的默认选中键。 |
| `ValueChanged` | `Action<string>?` | `null` | 单选结果变化时触发的回调。 |
| `ItemSelected` | `Action<LookupItem?>?` | `null` | 单选选中（或清空时传入 `null`）时返回完整 `LookupItem` 的回调。 |
| `Values` | `IReadOnlyList<string>?` | `null` | 多选模式下的受控选中项键列表。 |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | 多选非受控模式下的默认选中键列表。 |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | 多选结果列表变化时触发的回调。 |
| `RecentKeys` | `IReadOnlyList<string>?` | `null` | 受控的最近使用记录键列表。 |
| `DefaultRecentKeys` | `IReadOnlyList<string>?` | `null` | 非受控模式下的初始最近使用键列表。 |
| `RecentKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | 最近使用列表更新时触发的回调。 |
| `MaxRecentItems` | `int` | `5` | 最多保留的最近使用记录数量。 |
| `ShowRecent` | `bool` | `true` | 是否显示 **Recent** 筛选标签页。 |
| `FavoriteKeys` | `IReadOnlyList<string>?` | `null` | 受控的收藏记录键列表。 |
| `DefaultFavoriteKeys` | `IReadOnlyList<string>?` | `null` | 非受控模式下的初始收藏键列表。 |
| `FavoriteKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | 切换收藏星标时触发的回调。 |
| `ShowFavorites` | `bool` | `true` | 是否显示行内收藏星标与 **Favorites** 筛选标签页。 |
| `DebounceMs` | `int` | `150` | 触发 `LoadAsync` 之前的输入防抖延迟毫秒数（`0` 表示立即执行）。 |
| `PageSize` | `int` | `10` | 本地或远程分页每页显示行数（`<= 0` 关闭本地分页）。 |
| `MaxVisibleChips` | `int` | `2` | 多选模式下触发器内最多展示的芯片数，超出折叠为 `+N`。 |
| `IsClearable` | `bool` | `true` | 有选中项时是否在触发器右侧显示一键清除按钮。 |
| `QuickCreateLabel` | `string` | `"Create new"` | 配置 `OnQuickCreate` 时默认快速新建按钮的文本前缀。 |
| `OnQuickCreate` | `Action<string>?` | `null` | 可选的快速新建回调，接收当前搜索字符串。 |
| `QuickCreateSlot` | `Func<string, Node>?` | `null` | 可选的自定义快速新建节点工厂，接收当前搜索字符串。 |
| `Placeholder` | `string` | `"Select record..."` | 未选中记录时触发器显示的占位文本。 |
| `SearchPlaceholder` | `string` | `"Search code, name, mnemonic..."` | 选择器顶部搜索输入框的占位文本。 |
| `EmptyText` | `string` | `"No matching records."` | 无匹配记录时显示的空状态提示。 |
| `ModalTitle` | `string` | `"Select Record"` | 弹窗模式顶部标题栏文字。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 触发器尺寸预设（`Small`、`Medium`、`Large`）。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘交互并降低触发器不透明度。 |
| `OnReady` | `Action<Lookup>?` | `null` | 组件完成首次初始化后触发，传出 `Lookup` 实例。 |
| `Class` | `string?` | `null` | 合并到触发器根元素的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的未匹配特性集合。 |
| `IsOpen` | `bool` | `false`（只读） | 选择器下拉层或模态框当前是否处于打开状态。 |
| `IsLoading` | `bool` | `false`（只读） | 当前是否有正在进行中的异步 `LoadAsync` 请求。 |
| `ActiveSurface` | `LookupMode` | `LookupMode.Dropdown`（只读） | 当前激活的展示表面模式（`Dropdown` 或 `Modal`）。 |

## 配套类型

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸触发器高度（`--arc-control-sm`），适合工具栏。 |
| `Medium` | `1` | 标准表单触发器高度（`--arc-control-md`）。 |
| `Large` | `2` | 较大尺寸触发器高度（`--arc-control-lg`）。 |

### `LookupMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Dropdown` | `0` | 锚定在触发器下方的多列表格下拉弹出层。 |
| `Modal` | `1` | 居中展示的模态表格对话框，支持 **Cancel** / **Confirm** 草稿确认流。 |

### `LookupSelectionMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Single` | `0` | 单行选择模式，同步 `Value` 与 `ItemSelected`。 |
| `Multiple` | `1` | 多行复选模式，同步 `Values` 并在触发器中渲染芯片。 |

### `LookupColumn`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 列字段键名；未设置 `ValueAccessor` 时通过 `LookupItem.GetField(Key)` 读取。 |
| `Header` | `string` | `—` | 表格顶部显示的表头标题文本。 |
| `Width` | `string?` | `null` | 可选 CSS 固定列宽（如 `"100px"`）；为 `null` 时自动弹性填充（`flex-1`）。 |
| `AlignEnd` | `bool` | `false` | 是否右对齐表头与单元格并启用等宽数字（`tabular-nums`）。 |
| `ValueAccessor` | `Func<LookupItem, string>?` | `null` | 可选的无反射单元格文本取值委托。 |

### `LookupItem`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 记录唯一键，选中后写入 `Value` 或 `Values`。 |
| `Code` | `string` | `—` | 简短记录编码（单选触发器中与名称拼接显示，并对应 `"code"` 列）。 |
| `Name` | `string` | `—` | 记录主显示名称（对应 `"name"` 列）。 |
| `Mnemonic` | `string?` | `null` | 可选助记码、快捷缩写或拼音首字母（对应 `"mnemonic"` 列）。 |
| `Description` | `string?` | `null` | 可选补充描述，默认搜索时一并匹配。 |
| `IsEnabled` | `bool` | `true` | 控制该记录行是否允许被选中。 |
| `Fields` | `IReadOnlyDictionary<string, string?>?` | `null` | 按 `LookupColumn.Key` 索引的扩展列字段字典。 |

### `LookupQuery` 与 `LookupPageResult`（记录 / 委托）

| 类型 | 签名 | 说明 |
| --- | --- | --- |
| `LookupQuery` | `record LookupQuery(string SearchText, int PageIndex, int PageSize)` | 传给 `LoadAsync` 的搜索关键词与零基分页参数。 |
| `LookupPageResult` | `record LookupPageResult(IReadOnlyList<LookupItem> Items, int TotalCount)` | `LoadAsync` 返回的当前页数据及匹配总记录数。 |
| `LookupAsyncLoader` | `delegate Task<LookupPageResult>(LookupQuery query, CancellationToken cancellationToken)` | 在 `DebounceMs` 后触发的可取消异步分页加载委托。 |

## 相关组件

- [组合框](/arc/combobox)：适用于扁平单列目录的轻量级可搜索下拉控件。
- [下拉选择](/arc/select)：适用于无需搜索的简短固定列表。
- [多选](/arc/multi-select)：单行内嵌芯片与可选实时过滤的多选下拉框。
- [数据表格](/arc/data-grid)：用于在页面内直接浏览、排序与筛选结构化数据集。
- [树选择](/arc/tree-select)：支持级联勾选与祖先保留过滤的层级树下拉选择器。

## 源码

- `src/AwA.Arc.Primitives/Selects/Lookup.cs`
- `src/AwA.Arc.Primitives/Selects/LookupModels.cs`
- NuGet 包：`AwAUI.Arc`
