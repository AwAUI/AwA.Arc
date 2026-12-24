---
title: "记录编辑器 (RecordEditor)"
summary: "支持零反射对象绑定、可编辑明细行、自动汇总计算、脏状态追踪与异步保存的主从单据编辑器。"
---

<Demo name="Master-detail invoice editor" />

## 何时使用

`RecordEditor` 是一个完整的主从业务单据编辑工作台。它通过无反射的 `RecordDocument` 绑定强类型 C# 对象或字典，渲染可配置的表头字段网格与可编辑明细行表格，按依赖顺序执行 `CalculatedFieldsEngine` 公式重算，基于快照比对追踪未保存修改，并在切换或关闭前弹出未保存确认框，同时托管整套异步校验与持久化生命周期。

- **销售发票、采购单与报价单**：在表头编辑客户与单据编号，在明细行编辑 SKU、数量、单价并实时重算只读金额与含税人民币大写合计。
- **报销单与财务凭证**：随时插入、复制或删除明细行，自动汇总小计与总额，并在校验失败时一键聚焦到首个错误字段或单元格。
- **主从单据审阅工作台**：通过 `AllowModeToggle` 在 `Create`、`Edit`、`View` 模式间切换，配合 `CanNavigatePrev` / `CanNavigateNext` 翻阅上下条记录并自动拦截未保存改动。
- **带参照选择的 ERP 单据**：将 `RecordFieldType.Lookup` 列接入可搜索的 `LookupItem` 数据集，在 `OnLineLookupSelected` 中自动带出单价或规格。

## 何时不用

- **无明细行与复杂生命周期的普通平面表单**（注册、个人设置或弹窗表单）：请使用[表单与表单项](/arc/form)或[表单字段](/arc/form-field)。
- **只需按键值对逐项编辑单个配置对象**：请使用[属性网格 (PropertyGrid)](/arc/property-grid)。
- **只读多行数据浏览、排序与分页**：请使用[表格 (Table)](/arc/table)或[数据网格 (DataGrid)](/arc/data-grid)。
- **按步骤引导的分步表单流程**：请使用[多步表单 (MultiStepForm)](/arc/multi-step-form)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与基础控件：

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

<RecordEditor Title="销售发票"
              Subtitle="INV-2026-0042"
              Document="@_doc"
              HeaderFields="@_headerFields"
              DetailColumns="@_detailColumns"
              Totals="@_totals"
              LineCalculations="@_lineCalc"
              OnRecalculate="@RecalculateTotals"
              OnSaveAsync="@SaveInvoiceAsync"
              class="w-full" />
```

### C# 代码用法

```csharp
using AwA.Arc;

var headerSchema = new RecordSchemaBuilder<InvoiceHeader>()
    .Field("number", h => h.Number, (h, v) => h.Number = v)
    .Field("customer", h => h.Customer, (h, v) => h.Customer = v)
    .Field("grandTotal", h => h.GrandTotal, (h, v) => h.GrandTotal = v)
    .Build();

var lineSchema = new RecordSchemaBuilder<InvoiceLine>()
    .Field("sku", l => l.Sku, (l, v) => l.Sku = v)
    .Field("qty", l => l.Qty, (l, v) => l.Qty = v)
    .Field("unitPrice", l => l.UnitPrice, (l, v) => l.UnitPrice = v)
    .Field("amount", l => l.Amount, (l, v) => l.Amount = v)
    .Build();

var doc = RecordDocument.ForObject(header, headerSchema, lines, lineSchema, id: "inv-2026-0042");
var lineCalc = new CalculatedFieldsEngine()
    .AddRule(CalculatedFieldRule.Decimal(
        "amount", ["qty", "unitPrice"],
        d => RecordValueConvert.ReadDecimal(d, "qty") * RecordValueConvert.ReadDecimal(d, "unitPrice"),
        precision: 2));

new RecordEditor
{
    Title = "销售发票",
    Subtitle = "INV-2026-0042",
    Document = doc,
    LineCalculations = lineCalc,
    HeaderFields =
    [
        new("number", "单据编号") { Required = true },
        new("customer", "客户名称") { Required = true },
    ],
    DetailColumns =
    [
        new("sku", "商品编码") { Required = true, Width = "130px" },
        new("qty", "数量", RecordFieldType.Number) { Min = 0.01, Width = "90px" },
        new("unitPrice", "单价", RecordFieldType.Money) { Width = "120px" },
        new("amount", "金额", RecordFieldType.Number) { ReadOnly = true, Width = "110px" },
    ],
    Totals =
    [
        new("grand", "价税合计", d => RecordValueConvert.ReadDecimal(d.Header, "grandTotal"),
            Currency: "CNY", IsGrandTotal: true, ShowChineseUppercase: true),
    ],
    OnSaveAsync = async (d, ct) => new RecordSaveResult(true, SavedTimestamp: DateTime.Now.ToString("HH:mm:ss")),
};
```

## 结构与状态

### 结构组成

1. **标题与操作栏**：展示 `Title`、可选 `Subtitle`、上一条/下一条切换按钮（启用时）、`Edit` / `View` 模式切换（`AllowModeToggle`）以及保存、还原、关闭按钮（支持通过 `ActionBarTemplate` 完全自定义）。
2. **表头字段网格**：按 `HeaderColumns`（`1..4` 列，默认 `2`）排列 `HeaderFields`，根据 `RecordFieldType`（`Text`、`Multiline`、`Number`、`Money`、`Date`、`Select`、`Boolean`、`Lookup`、`Custom`）自动渲染对应输入控件（也可用 `HeaderTemplate` 自定义）。
3. **明细行表格**（`data-slot="arc-record-editor-details"`）：渲染 `role="grid"` 表格（标题为 `DetailTitle`，默认 `"Line Items"`），包含列头、内联单元格编辑器及可编辑状态下的“向下插入行”“复制行”“删除行”操作按钮（支持 `DetailTemplate`）。
4. **合计汇总区**（`data-slot="arc-record-editor-totals"`）：按 `Totals` 定义渲染货币格式化数值（`MoneyCurrencies.Format`）、自定义格式、`IsGrandTotal` 强调行以及可选的人民币大写行（`ShowChineseUppercase` / `ChineseCurrencyDisplay`）。
5. **状态栏**（`data-slot="arc-record-editor-status"`、`role="status"`）：实时显示当前编辑模式、脏状态（`"Unsaved changes"` / `"All changes saved"`）、明细行数以及 `SaveState` 反馈（`Idle`、`Saving`、`Saved`、`Error`）。
6. **未保存离开确认框**：当 `IsDirty` 为 `true` 且调用 `RequestNavigatePrev()`、`RequestNavigateNext()`、`RequestClose()`、`RequestCancel()` 或 `RequestSwitchRecord()` 时弹出模态 `Dialog`，提供 **Keep editing**、**Discard** 与 **Save & continue** 三个选项。

### 模式、重算与生命周期

- **编辑模式**（`RecordEditorMode`）：`Create`、`Edit`（非受控默认）与 `View`（所有表头控件、明细单元格与行操作全部变为只读）。
- **公式重算**：`SetHeaderValue`、`SetLineValue`、`InsertLine`、`DeleteLine` 与 `DuplicateLine` 会自动执行 `LineCalculations` / `HeaderCalculations` 和 `OnRecalculate`，并与干净快照比对更新 `IsDirty`。
- **保存管线**（`SaveAsync`）：重新计算所有明细行与表头 -> 执行 `Validate()` -> 调用 `OnBeforeSave` 守卫 -> 执行 `OnSaveAsync` -> 成功后刷新基线快照并触发 `OnAfterSave`。

### 最佳实践

- 使用 `RecordDocument.ForObject` 绑定强类型对象时，务必同时传入 `LineFactory` 与 `LineCloner`，确保新增或复制出的明细行包装为正确类型的 `ObjectRecordData<TLine>`。
- 在 `OnSaveAsync` 中尊重传入的 `CancellationToken`，因为重复触发保存或组件卸载时会自动取消进行中的请求。
- 当 `SaveAsync()` 返回 `false` 或点击校验摘要项时调用 `FocusError()`，可将键盘焦点直接定位到首个出错的表头字段或明细单元格。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- `RecordEditor` 在更新字段、汇总金额与脏状态标记时直接即时刷新，避免拖慢高频单据录入；未保存确认模态对话框遵循 Arc 对话框动效与 `ArcThemeManager.MotionLevel`。

## 无障碍与键盘

- 明细行网格带有语义化的 `role="grid"`、`role="row"`、`role="columnheader"` 与 `role="gridcell"` 属性；状态栏带有 `role="status"` 与 `aria-live="polite"`，便于辅助技术平滑播报保存状态。
- 每条校验错误都带有稳定的 `FocusKey`（`header:{Key}` 或 `line:{Index}:{ColumnKey}`），调用 `FocusError()` 即可将键盘焦点准确移至对应控件。
- 在分栏或选项卡视图中同时放置多个 `RecordEditor` 时，请通过 `Rest` 传入清晰的 `aria-label`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在表头字段、明细单元格、行操作按钮与工具栏按钮间移动焦点 |
| `Escape` | 在未处于保存中状态时关闭未保存修改确认框 |

## API 参考

`RecordEditor` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowModeToggle` | `bool` | `true` | 是否在操作栏显示 Edit / View 模式切换按钮。 |
| `CanNavigateNext` | `bool` | `false` | 是否启用下一条记录导航按钮。 |
| `CanNavigatePrev` | `bool` | `false` | 是否启用上一条记录导航按钮。 |
| `DefaultMode` | `RecordEditorMode` | `RecordEditorMode.Edit` | 非受控模式下的初始编辑模式。 |
| `DetailTitle` | `string` | `"Line Items"` | 明细行区域上方的标题文字。 |
| `Document` | `RecordDocument?` | `null` | 承载表头与明细行记录的主从文档对象。 |
| `HeaderCalculations` | `CalculatedFieldsEngine?` | `null` | 表头编辑时按依赖顺序执行的计算引擎。 |
| `HeaderColumns` | `int` | `2` | 表头字段网格列数（`1..4`）。 |
| `LineCalculations` | `CalculatedFieldsEngine?` | `null` | 明细行编辑时按依赖顺序执行的计算引擎。 |
| `Mode` | `RecordEditorMode?` | `null` | 受控编辑器模式（`Create`、`Edit`、`View`）。 |
| `ShowCloseButton` | `bool` | `true` | 是否在操作栏显示关闭按钮。 |
| `ShowDetailSection` | `bool` | `true` | 提供列定义或自定义模板时是否显示明细行区域。 |
| `Subtitle` | `string?` | `null` | 显示在 `Title` 旁的可选副标题或单据编号。 |
| `Title` | `string?` | `null` | 编辑器头部栏显示的主标题。 |
| `DetailColumns` | `IReadOnlyList<RecordDetailColumnDefinition>` | `[]` | 可编辑明细网格列定义集合。 |
| `HeaderFields` | `IReadOnlyList<RecordFieldDefinition>` | `[]` | 可编辑表头字段定义集合。 |
| `Totals` | `IReadOnlyList<RecordTotalDefinition>` | `[]` | 汇总行定义集合，支持货币格式与人民币大写输出。 |
| `ActionBarTemplate` | `Func<RecordEditorActionsContext, Node>?` | `null` | 可选的自定义操作栏模板。 |
| `DetailTemplate` | `Func<RecordEditorDetailContext, Node>?` | `null` | 可选的自定义明细行区域模板。 |
| `HeaderTemplate` | `Func<RecordDocument, RecordEditorMode, Node>?` | `null` | 可选的自定义表头字段区域模板。 |
| `LineCloner` | `Func<IRecordData, IRecordData>?` | `null` | 复制现有明细行时调用的克隆工厂。 |
| `LineFactory` | `Func<IRecordData>?` | `null` | 插入新明细行时调用的行创建工厂。 |
| `ModeChanged` | `Action<RecordEditorMode>?` | `null` | 编辑模式切换时触发的回调。 |
| `OnAfterSave` | `Action<RecordDocument, RecordSaveResult>?` | `null` | 保存成功后触发的生命周期回调。 |
| `OnBeforeSave` | `Func<RecordDocument, CancellationToken, Task<bool>>?` | `null` | 调用 `OnSaveAsync` 前的可选守卫回调；返回 `false` 将取消保存。 |
| `OnCancel` | `Action?` | `null` | 取消操作通过未保存确认守卫后触发。 |
| `OnClose` | `Action?` | `null` | 关闭操作通过未保存确认守卫后触发。 |
| `OnDirtyChanged` | `Action<bool>?` | `null` | `IsDirty` 状态变化时触发的生命周期回调。 |
| `OnLineDeleted` | `Action<int, IRecordData>?` | `null` | 删除明细行后触发（参数为行索引与行数据）。 |
| `OnLineDuplicated` | `Action<int, IRecordData>?` | `null` | 复制明细行后触发（参数为新行索引与复制数据）。 |
| `OnLineInserted` | `Action<int, IRecordData>?` | `null` | 插入明细行后触发（参数为新行索引与行数据）。 |
| `OnLineLookupSelected` | `Action<IRecordData, int, string, LookupItem>?` | `null` | 明细行选中参照项时触发的回调。 |
| `OnNavigateNext` | `Action?` | `null` | 下一条导航通过未保存确认守卫后触发。 |
| `OnNavigatePrev` | `Action?` | `null` | 上一条导航通过未保存确认守卫后触发。 |
| `OnReady` | `Action<RecordEditor>?` | `null` | 组件挂载就绪后触发的可选回调。 |
| `OnRecalculate` | `Action<RecordDocument>?` | `null` | 任意表头或明细变更后触发的自定义重算回调。 |
| `OnSaveAsync` | `Func<RecordDocument, CancellationToken, Task<RecordSaveResult>>?` | `null` | 点击保存时执行的异步持久化处理器。 |
| `StatusBarTemplate` | `Func<RecordEditorStatusContext, Node>?` | `null` | 可选的自定义状态栏模板。 |
| `TotalsTemplate` | `Func<RecordEditorTotalsContext, Node>?` | `null` | 可选的自定义汇总区域模板。 |
| `ValidateRecord` | `Func<RecordDocument, IReadOnlyList<RecordValidationError>>?` | `null` | 可选的整单级别自定义校验回调，返回附加错误列表。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根元素的未匹配属性字典。 |
| `Errors` | `IReadOnlyList<RecordValidationError>` | `[]` | 只读属性，返回最近一次校验产生的错误列表。 |
| `IsDirty` | `bool` | `false` | 只读属性，指示当前文档相对干净快照是否存在未保存改动。 |
| `IsUnsavedPromptOpen` | `bool` | `false` | 只读属性，指示未保存确认对话框当前是否打开。 |
| `SaveState` | `RecordSaveState` | `RecordSaveState.Idle` | 只读属性，返回当前异步保存状态（`Idle`、`Saving`、`Saved`、`Error`）。 |

## 配套类型

### `LookupColumn`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 从每个 `LookupItem` 中提取值的字段键。 |
| `Header` | `string` | `—` | 参照弹窗表格中显示的列标题。 |
| `Width` | `string?` | `null` | 可选 CSS 列宽。 |
| `AlignEnd` | `bool` | `false` | 为 `true` 时将列单元格右对齐。 |
| `ValueAccessor` | `Func<LookupItem, string>?` | `null` | 可选自定义读取函数，用于格式化单元格显示文本。 |

### `LookupItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 写入字段或单元格值的唯一键。 |
| `Code` | `string` | `—` | 与 `Name` 并列显示的业务编码。 |
| `Name` | `string` | `—` | 参照表格与控件回显使用的主名称。 |
| `Mnemonic` | `string?` | `null` | 可选助记码或拼音检索字符串。 |
| `Description` | `string?` | `null` | 可选辅助描述文本。 |
| `IsEnabled` | `bool` | `true` | 是否允许用户选中该参照条目。 |
| `Fields` | `IReadOnlyDictionary<string, string>?` | `null` | 供 `LookupColumn` 展示的额外键值列字典。 |

### `RecordDetailCellContext`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Column` | `RecordDetailColumnDefinition` | `—` | 当前单元格所属列的架构定义。 |
| `Line` | `IRecordData` | `—` | 当前行对应的明细记录数据。 |
| `LineIndex` | `int` | `—` | 当前行在 `Document.Lines` 中的从零开始索引。 |
| `Document` | `RecordDocument` | `—` | 所属主从单据文档。 |
| `Mode` | `RecordEditorMode` | `—` | 当前编辑器模式（`Create`、`Edit` 或 `View`）。 |
| `IsReadOnly` | `bool` | `—` | 综合编辑器模式与列 `ReadOnly` 的有效只读标志。 |
| `Error` | `string?` | `null` | 当前单元格的校验错误信息（若无则为 `null`）。 |
| `SetValue` | `Action<object?>` | `—` | 更新当前单元格值并触发公式重算的回调。 |

### `RecordDetailColumnDefinition`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 读写明细 `IRecordData` 时使用的字段键。 |
| `Header` | `string` | `—` | 明细网格中显示的列标题。 |
| `Type` | `RecordFieldType` | `RecordFieldType.Text` | 该列单元格使用的编辑器控件类型。 |
| `Width` | `string?` | `null` | 可选显式 CSS 列宽（如 `"130px"`）；为 `null` 时按弹性比例分配剩余宽度。 |
| `AlignEnd` | `bool` | `false` | 为 `true` 时右对齐数值或金额列标题与内容。 |
| `Required` | `bool` | `false` | 在 `Validate()` 时检查该列不能为空。 |
| `ReadOnly` | `bool` | `false` | 锁定该列禁止编辑（常用于计算金额列）。 |
| `DefaultValue` | `object?` | `null` | 插入新明细行时赋予该列的默认值。 |
| `Options` | `IReadOnlyList<SelectOption>?` | `null` | 当 `Type` 为 `RecordFieldType.Select` 时使用的选项列表。 |
| `LookupItems` | `IReadOnlyList<LookupItem>?` | `null` | 当 `Type` 为 `RecordFieldType.Lookup` 时使用的静态参照数据。 |
| `LookupColumns` | `IReadOnlyList<LookupColumn>?` | `null` | 参照弹窗的列布局定义。 |
| `LookupLoader` | `LookupAsyncLoader?` | `null` | 用于远程检索或动态过滤的异步加载回调。 |
| `OnLookupSelected` | `Action<IRecordData, LookupItem>?` | `null` | 列级参照选中回调，参数为当前行数据与所选 `LookupItem`。 |
| `Currency` | `string` | `"USD"` | 当 `Type` 为 `RecordFieldType.Money` 时使用的 ISO 货币代码。 |
| `DisplayDigits` | `int?` | `null` | `Money` 类型展示小数位数。 |
| `StorageDigits` | `int?` | `null` | `Money` 类型存储保留小数位数。 |
| `Precision` | `int?` | `null` | `Number` 类型输入框的小数精度。 |
| `Min` | `double?` | `null` | 数值输入及 `Validate()` 校验允许的最小值。 |
| `Max` | `double?` | `null` | 数值输入及 `Validate()` 校验允许的最大值。 |
| `Step` | `double` | `1` | 数值编辑器的步进增量。 |

### `RecordDocument`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | 可选的逻辑单据标识符。 |
| `Header` | `IRecordData` | `—` | 承载表头字段的无反射记录数据。 |
| `Lines` | `List<IRecordData>` | `—` | 有序的明细行记录列表。 |

### `RecordEditorActionsContext`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Mode` | `RecordEditorMode` | `—` | 当前编辑器模式（`Create`、`Edit` 或 `View`）。 |
| `IsDirty` | `bool` | `—` | 相对干净快照是否存在未保存改动。 |
| `SaveState` | `RecordSaveState` | `—` | 当前异步保存状态（`Idle`、`Saving`、`Saved`、`Error`）。 |
| `CanPrev` | `bool` | `—` | 是否允许跳转上一条记录。 |
| `CanNext` | `bool` | `—` | 是否允许跳转下一条记录。 |
| `Save` | `Action` | `—` | 触发 `SaveAsync()` 执行保存。 |
| `Revert` | `Action` | `—` | 将表头与明细行还原至上次干净快照。 |
| `Cancel` | `Action` | `—` | 触发带未保存守卫的 `RequestCancel()`。 |
| `Close` | `Action` | `—` | 触发带未保存守卫的 `RequestClose()`。 |
| `Prev` | `Action` | `—` | 触发带未保存守卫的 `RequestNavigatePrev()`。 |
| `Next` | `Action` | `—` | 触发带未保存守卫的 `RequestNavigateNext()`。 |
| `SetMode` | `Action<RecordEditorMode>` | `—` | 切换编辑器模式或触发 `ModeChanged`。 |

### `RecordEditorDetailContext`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Document` | `RecordDocument` | `—` | 正在编辑的主从单据文档。 |
| `Mode` | `RecordEditorMode` | `—` | 当前编辑器模式。 |
| `IsReadOnly` | `bool` | `—` | 当 `Mode == RecordEditorMode.View` 时为 `true`。 |
| `InsertLine` | `Action<int?>` | `—` | 在指定索引插入新行（传入 `null` 时追加到末尾）。 |
| `DeleteLine` | `Action<int>` | `—` | 删除指定零基索引处的明细行。 |
| `DuplicateLine` | `Action<int>` | `—` | 复制指定索引处的明细行并插入其下方。 |

### `RecordEditorMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Create` | `0` | 新建单据模式，允许编辑表头与明细行。 |
| `Edit` | `1` | 修改已有单据模式（非受控默认模式）。 |
| `View` | `2` | 只读查看模式，禁用表头输入、明细编辑与行增删操作。 |

### `RecordEditorStatusContext`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Mode` | `RecordEditorMode` | `—` | 当前编辑器模式。 |
| `IsDirty` | `bool` | `—` | 是否存在未保存改动。 |
| `SaveState` | `RecordSaveState` | `—` | 当前异步保存反馈状态。 |
| `SaveMessage` | `string?` | `null` | 最近一次保存尝试返回的状态或错误提示文本。 |
| `LineCount` | `int` | `—` | `Document.Lines` 当前包含的明细行总数。 |
| `ErrorCount` | `int` | `—` | 最近一次 `Validate()` 产生的校验错误数量。 |

### `RecordEditorTotalsContext`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Document` | `RecordDocument` | `—` | 用于计算汇总金额的主从单据文档。 |
| `Values` | `IReadOnlyList<ValueTuple<RecordTotalDefinition, decimal>>` | `—` | 每个 `Totals` 定义计算得到的 `(定义, 数值)` 元组列表。 |

### `RecordFieldContext`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Field` | `RecordFieldDefinition` | `—` | 当前表头字段的架构定义。 |
| `Header` | `IRecordData` | `—` | 编辑器背后的表头记录对象。 |
| `Document` | `RecordDocument` | `—` | 所属主从单据文档。 |
| `Mode` | `RecordEditorMode` | `—` | 当前编辑器模式。 |
| `IsReadOnly` | `bool` | `—` | 综合编辑器模式与 `Field.ReadOnly` 的有效只读标志。 |
| `Error` | `string?` | `null` | 当前表头字段的校验错误信息（若无则为 `null`）。 |
| `SetValue` | `Action<object?>` | `—` | 更新表头字段值并触发公式重算的回调。 |

### `RecordFieldDefinition`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | 读写 `Document.Header` 时使用的字段键。 |
| `Label` | `string` | `—` | 显示在表头输入框上方的标签文字。 |
| `Type` | `RecordFieldType` | `RecordFieldType.Text` | 该表头字段使用的编辑器控件类型。 |
| `Placeholder` | `string?` | `null` | 可选的输入框占位文本。 |
| `Description` | `string?` | `null` | 显示在字段下方的辅助说明文字。 |
| `Required` | `bool` | `false` | 在 `Validate()` 时检查该字段不能为空。 |
| `ReadOnly` | `bool` | `false` | 锁定该表头字段禁止用户编辑。 |
| `Span` | `int` | `1` | 在 `HeaderColumns` 网格中占据的列跨度。 |
| `Options` | `IReadOnlyList<SelectOption>?` | `null` | 当 `Type` 为 `RecordFieldType.Select` 时使用的选项列表。 |
| `LookupItems` | `IReadOnlyList<LookupItem>?` | `null` | 当 `Type` 为 `RecordFieldType.Lookup` 时使用的静态参照数据。 |
| `LookupColumns` | `IReadOnlyList<LookupColumn>?` | `null` | 参照弹窗的列布局定义。 |
| `LookupLoader` | `LookupAsyncLoader?` | `null` | 用于远程检索或动态过滤的异步加载回调。 |
| `OnLookupSelected` | `Action<IRecordData, LookupItem>?` | `null` | 为该表头字段选中参照条目时触发的回调。 |
| `Currency` | `string` | `"USD"` | 当 `Type` 为 `RecordFieldType.Money` 时使用的 ISO 货币代码。 |
| `DisplayDigits` | `int?` | `null` | `Money` 类型展示小数位数。 |
| `StorageDigits` | `int?` | `null` | `Money` 类型存储保留小数位数。 |
| `Precision` | `int?` | `null` | `Number` 类型输入框的小数精度。 |
| `Min` | `double?` | `null` | `Validate()` 校验允许的最小值。 |
| `Max` | `double?` | `null` | `Validate()` 校验允许的最大值。 |
| `Step` | `double` | `1` | 数值编辑器的步进增量。 |

## 相关组件

- [表单与表单项](/arc/form)：带有标签、必填标识与校验提示的结构化表单容器。
- [表单字段](/arc/form-field)：自带无障碍属性绑定、字数统计与成功态的单字段包装器。
- [属性网格](/arc/property-grid)：面向结构化配置对象的键值属性编辑器。
- [表格](/arc/table)：适合只读浏览与排序的多行记录表格。

## 源码

- `src/AwA.Arc.Primitives/Forms/RecordEditor.cs`
- NuGet 包：`AwAUI.Arc`
