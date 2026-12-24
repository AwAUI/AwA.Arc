---
title: "数字筛选框"
summary: "带可循环比较操作符胶囊（=、≠、>、≥、<、≤、a..b）、Between 双输入区间、单位后缀与一键清空的紧凑型数字筛选组件。"
---

<Demo name="Live latency filter with Between range" />

## 何时使用

`NumberFilterBox` 是专为数值阈值与区间筛选设计的紧凑输入框。它将可点击循环的比较操作符按钮（`=`、`≥`、`≤`、`>`、`<`、`a..b`、`≠`）与单值或双值输入（`Between` 模式下自动切换为下限/上限双输入框）、可选尾部单位后缀（`ms`、`USD`、`%`、`Mbps`）以及一键清空按钮结合在一起，并提供静态辅助方法 `NumberFilterBox.Matches(...)` 供业务过滤逻辑直接复用。

- **服务延迟与 SLA 阈值筛选**：以毫秒为单位过滤接口 P95 延迟，支持 `GreaterThanOrEqual`（`≥`）单边过滤或 `Between`（`a..b`）区间过滤。
- **订单金额与账单检索**：配合 [文本筛选框](/arc/text-filter-box) 构建高密度条件栏，例如筛选 `Order amount ≥ 150 USD`。
- **错误预算与配额告警过滤**：为 `Error budget < 1.5 %` 等指标条件提供直观的单位后缀和清晰的比较符。

## 何时不用

- **表格上方预定义的离散快捷分面标签**：用户只需点选预设分段而非手动输入数值时，使用 [筛选工具栏](/arc/filter-toolbar) 或 [纸片组](/arc/chip-group)。
- **需要带刻度的可视化连续范围拖拽**：使用 [滑块](/arc/slider) 比手动键入起止数字更直观。
- **普通表单中的纯数值录入**：无需比较操作符时使用 [数字输入框](/arc/number-field)。
- **按文本模式筛选字段**：使用 [文本筛选框](/arc/text-filter-box)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与表格控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<NumberFilterBox Label="P95 latency"
                 Operator="@_op.Value"
                 OperatorChanged="@(next => _op.Value = next)"
                 Value="@_minLatency.Value"
                 ValueChanged="@(v => _minLatency.Value = v)"
                 UpperValue="@_maxLatency.Value"
                 UpperValueChanged="@(v => _maxLatency.Value = v)"
                 Unit="ms" />
```

### 命令式 C# 用法

```csharp
var filterBox = new NumberFilterBox
{
    Label = "P95 latency",
    DefaultOperator = NumberFilterOperator.Between,
    Value = 25,
    UpperValue = 180,
    Unit = "ms",
    ValueChanged = min => UpdateRange(min, currentMax),
    UpperValueChanged = max => UpdateRange(currentMin, max),
    OperatorChanged = op => UpdateOperator(op),
};

// 使用内置匹配方法统一评估候选值：
bool passes = NumberFilterBox.Matches(endpoint.P95Ms, op, minVal, maxVal);
```

### 结构剖析

1. **字段标签**（`Label`）：可选渲染在输入框上方的 `text-xs font-medium text-secondary` 标题。
2. **操作符胶囊**（`data-slot="arc-number-filter-operator"`）：等宽数字对齐的紧凑按钮，依次显示 `=`、`≠`、`>`、`≥`、`<`、`≤` 或 `a..b`。点击按 `Equals` → `GreaterThanOrEqual` → `LessThanOrEqual` → `GreaterThan` → `LessThan` → `Between` → `NotEquals` 顺序循环切换。
3. **主数值输入框**（`data-slot="arc-number-filter-input"`）：按不变文化格式解析浮点数并回调 `ValueChanged`；默认占位符为 `Placeholder`（`"Value"`），在 `Between` 模式下自动显示 `"Min"`。
4. **区间分隔符与上限输入框**（`data-slot="arc-number-filter-upper"`）：当 `Operator == NumberFilterOperator.Between` 时渲染，中间以短破折号 `–` 分隔，右侧输入框使用 `UpperPlaceholder`（默认 `"Max"`）并绑定 `UpperValue` / `UpperValueChanged`。
5. **单位后缀与清空按钮**（`Unit`、`data-slot="arc-number-filter-clear"`）：显示可选单位文字（如 `ms`、`USD`、`%`）；任一输入非空且 `!Disabled` 时在尾部显示清空按钮。

### 单边操作符与单位后缀

可将受控 `Operator` 或 `DefaultOperator` 搭配 `Unit`（如 `ms`、`USD`、`%`、`Mbps`）用于财务或 SLA 阈值筛选，或设置 `Disabled="true"` 锁定固定配置。

<Demo name="Single-bound operators & units" />

```csharp
new NumberFilterBox { Label = "Order amount", DefaultOperator = NumberFilterOperator.GreaterThanOrEqual, Value = 150, Unit = "USD" };
new NumberFilterBox { Label = "Error budget", DefaultOperator = NumberFilterOperator.LessThan, Value = 1.5, Unit = "%" };
new NumberFilterBox { Label = "Bandwidth window", DefaultOperator = NumberFilterOperator.Between, Value = 100, UpperValue = 800, Unit = "Mbps" };
```

### 交互状态与匹配规则

- **聚焦边框**：聚焦任意数字输入框时，外框触发 `focus-within:border-accent` 与 `focus-within:ring-2 focus-within:ring-focus-ring`。
- **禁用状态**（`Disabled`）：禁用操作符切换与数值编辑，隐藏清空按钮并将操作符胶囊半透明弱化（`disabled:opacity-40`）。
- **求值语义**：`NumberFilterBox.Matches` 在 `value` 为 `null`（或 `Between` 模式下上下限均为 `null`）时直接返回 `true`；`Equals`/`NotEquals` 采用 `1e-9` 浮点容差；`Between` 模式允许只填写单侧边界。

### 组合与通用属性

所有 AwA.Arc 控件均支持统一的 AwAUI 组合挂钩：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 操作符切换按钮与清空按钮在悬停及按压时应用平滑色彩过渡（`transition-colors`），切换时不会引发布局宽度抖动。

## 无障碍与键盘

- **ARIA 与属性**：清空按钮设置 `aria-label="Clear number filter"`；操作符按钮通过 `title` 提示 `"Operator: <Op> (click to cycle)"`；根元素暴露 `data-operator` 属性。
- **键盘焦点**：`Tab` 依次流经操作符胶囊、主输入框、区间上限输入框和清空按钮，聚焦时呈现 `focus-visible:ring-2 focus-visible:ring-focus-ring`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在操作符按钮、数值输入框及清空按钮之间移动焦点。 |
| `Enter` / `Space` | 聚焦操作符按钮时循环切换比较操作符；聚焦清空按钮时重置数值。 |

## API 参考

`NumberFilterBox` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultOperator` | `NumberFilterOperator` | `NumberFilterOperator.GreaterThanOrEqual` | 非受控模式下的初始比较操作符。 |
| `Disabled` | `bool` | `false` | 禁用数值输入与操作符切换。 |
| `Label` | `string?` | `null` | 渲染在筛选框上方的可选字段标签。 |
| `Operator` | `NumberFilterOperator?` | `null` | 受控模式下的当前比较操作符。 |
| `Placeholder` | `string` | `"Value"` | 主数值输入框占位符（`Between` 模式下自动显示 `"Min"`）。 |
| `Unit` | `string?` | `null` | 显示在输入框右侧的单位后缀（如 `"ms"`、`"USD"`、`"%"`）。 |
| `UpperPlaceholder` | `string` | `"Max"` | `Between` 模式下上限输入框的占位符。 |
| `UpperValue` | `double?` | `null` | `Operator` 为 `Between` 时的上限数值。 |
| `Value` | `double?` | `null` | 主数值（在 `Between` 模式下表示下限数值）。 |
| `OperatorChanged` | `Action<NumberFilterOperator>?` | `null` | 比较操作符变化时触发的回调。 |
| `UpperValueChanged` | `Action<double?>?` | `null` | `Between` 模式下上限数值变化时触发的回调。 |
| `ValueChanged` | `Action<double?>?` | `null` | 主数值变化时触发的回调。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根渲染元素的未匹配属性字典。 |

## 配套类型

### `NumberFilterOperator` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Equals` | `0` | 等于 `Value`（`=`，含 `1e-9` 浮点比较容差）。 |
| `NotEquals` | `1` | 不等于 `Value`（`≠`）。 |
| `GreaterThan` | `2` | 严格大于 `Value`（`>`）。 |
| `GreaterThanOrEqual` | `3` | 大于或等于 `Value`（`≥`）。 |
| `LessThan` | `4` | 严格小于 `Value`（`<`）。 |
| `LessThanOrEqual` | `5` | 小于或等于 `Value`（`≤`）。 |
| `Between` | `6` | 落在闭区间 `[Value, UpperValue]` 内（`a..b`）；允许仅填写单侧边界。 |

## 相关组件

- [文本筛选框](/arc/text-filter-box)：带字符串比较操作符切换的紧凑型文本筛选输入。
- [筛选工具栏](/arc/filter-toolbar)：集筛选标签、两步菜单、搜索框与清空按钮于一体的工具栏。
- [数据表格](/arc/table)：可结合 `NumberFilterBox.Matches` 对行数据执行实时数值过滤。
- [数字输入框](/arc/number-field)：面向表单录入、不含比较操作符的数值输入框。
- [滑块](/arc/slider)：适合连续区间可视拖拽的范围输入控件。

## 源码

- `src/AwA.Arc.Tables/Tables/NumberFilterBox.cs`
- NuGet 包：`AwAUI.Arc`
