---
title: "文本筛选框"
summary: "带可循环字符串比较操作符胶囊（Contains、Equals、Starts、Ends、Excludes）与一键清空按钮的紧凑文本筛选组件。"
---

<Demo name="Live service filter with operator cycling" />

## 何时使用

`TextFilterBox` 将紧凑的文本输入框、可点击循环切换的字符串比较操作符胶囊（`Contains`、`Equals`、`Starts`、`Ends`、`Excludes`）以及条件显示的清空按钮集成为一体，并提供静态方法 `TextFilterBox.Matches(...)` 执行统一的不区分大小写序列匹配，适用于服务目录、文件检索与多列高级筛选栏。

- **微服务与资源目录过滤**：通过 `Contains`、`StartsWith`（`Starts`）或 `NotContains`（`Excludes`）灵活筛选服务名或容器标签，无需并排堆砌多个输入框。
- **文件路径与命名空间过滤**：快速按前缀（`AwA.Arc`）、后缀（`.awaui`）或排除模式（`legacy`）过滤代码与资源条目。
- **列级高级筛选面板**：在 [数据表格](/arc/table) 上方与 [数字筛选框](/arc/number-filter-box) 组合，提供比全局搜索更精细的字符串匹配方式。

## 何时不用

- **整页通用的单字段搜索框**：不需要切换比较操作符时使用 [搜索框](/arc/search-field)。
- **从已知离散枚举值中选择**（如状态、负责人、环境）：使用 [筛选工具栏](/arc/filter-toolbar)、[选择器](/arc/select) 或 [纸片组](/arc/chip-group)。
- **数值比较或区间筛选**：使用 [数字筛选框](/arc/number-filter-box)。
- **表单中的常规文本录入**：使用 [输入框](/arc/input) 或 [多行文本框](/arc/textarea)。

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

<TextFilterBox Label="Service name"
               Placeholder="Filter services..."
               Value="@_query.Value"
               ValueChanged="@(v => _query.Value = v)"
               Operator="@_op.Value"
               OperatorChanged="@(next => _op.Value = next)" />
```

### 命令式 C# 用法

```csharp
var filter = new TextFilterBox
{
    Label = "Service name",
    DefaultOperator = TextFilterOperator.StartsWith,
    DefaultValue = "AwA.Arc",
    ValueChanged = q => ApplyTextFilter(q),
    OperatorChanged = op => ApplyOperator(op),
};

// 使用内置静态方法评估候选字符串：
bool matches = TextFilterBox.Matches(service.Name, query, op);
```

### 结构剖析

1. **字段标签**（`Label`）：可选渲染在输入框上方的 `text-xs font-medium text-secondary` 标题。
2. **操作符胶囊或筛选图标**（`ShowOperator`、`data-slot="arc-text-filter-operator"`）：当 `ShowOperator` 为 `true` 时，展示依次循环 `Contains` → `Equals` → `Starts` → `Ends` → `Excludes` 的胶囊按钮；为 `false` 时改为展示静态的 `ArcIcons.Filter` 图标。
3. **文本输入框**（`data-slot="arc-text-filter-input"`）：占据剩余宽度的弹性输入框，绑定 `Value` / `DefaultValue` 与 `ValueChanged`，默认占位符为 `"Filter text..."`。
4. **清空按钮**（`data-slot="arc-text-filter-clear"`）：当输入非空且 `!Disabled` 时在行尾显示，点击后清空文本为 `""` 并保留当前选中的操作符。

### 操作符配置、隐藏操作符与禁用状态

可通过 `DefaultOperator` 或受控 `Operator` 指定前缀、后缀及排除匹配模式；将 `ShowOperator` 设为 `false` 可简化为带筛选图标的纯子串匹配框；设置 `Disabled="true"` 则锁定当前筛选条件。

<Demo name="Operators, operator-hidden & disabled" />

```csharp
new TextFilterBox { Label = "Namespace prefix", DefaultOperator = TextFilterOperator.StartsWith, DefaultValue = "AwA.Arc" };
new TextFilterBox { Label = "Exclude pattern", DefaultOperator = TextFilterOperator.NotContains, DefaultValue = "legacy" };
new TextFilterBox { Label = "Plain match (no pill)", ShowOperator = false, DefaultValue = "tokens" };
new TextFilterBox { Label = "Locked filter", DefaultValue = "prod-*", Disabled = true };
```

### 交互状态与匹配规则

- **受控与非受控**：传入 `Value` + `ValueChanged`（及 `Operator` + `OperatorChanged`）由外部托管状态，或使用 `DefaultValue` / `DefaultOperator` 由组件内部管理。
- **禁用状态**（`Disabled`）：同时禁用操作符按钮（`disabled:opacity-40`）和文本输入，并隐藏清空按钮。
- **匹配语义**：当搜索词 `needle` 为 `null` 或空字符串时，`TextFilterBox.Matches` 返回 `true`；非空时对所有五种操作符执行 `StringComparison.OrdinalIgnoreCase` 比较。

### 组合与通用属性

所有 AwA.Arc 控件均支持统一的 AwAUI 组合挂钩：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 操作符按钮与清空按钮在悬停及点击时采用平滑色彩过渡（`transition-colors`），切换操作符不会造成布局跳动。

## 无障碍与键盘

- **ARIA 与属性**：清空按钮设置 `aria-label="Clear text filter"`；操作符胶囊通过 `title` 提供 `"Operator: <Label> (click to cycle)"` 提示；根节点暴露 `data-operator` 属性。
- **键盘焦点**：`Tab` 依次移动至操作符胶囊、文本输入框和清空按钮，聚焦时呈现 `focus-visible:ring-2 focus-visible:ring-focus-ring`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在操作符按钮、文本输入框与清空按钮之间移动焦点。 |
| `Enter` / `Space` | 聚焦操作符按钮时循环切换比较模式；聚焦清空按钮时清空输入文本。 |

## API 参考

`TextFilterBox` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultOperator` | `TextFilterOperator` | `TextFilterOperator.Contains` | 非受控模式下的初始字符串比较操作符。 |
| `DefaultValue` | `string` | `""` | 非受控模式下的初始筛选文本。 |
| `Disabled` | `bool` | `false` | 禁用文本编辑与操作符切换。 |
| `Label` | `string?` | `null` | 渲染在筛选框上方的可选字段标签。 |
| `Operator` | `TextFilterOperator?` | `null` | 受控模式下的当前比较操作符。 |
| `Placeholder` | `string` | `"Filter text..."` | 输入框占位提示文本。 |
| `ShowOperator` | `bool` | `true` | 是否显示可点击切换的操作符胶囊（为 false 时显示静态筛选图标）。 |
| `Value` | `string?` | `null` | 受控模式下的筛选文本。 |
| `OperatorChanged` | `Action<TextFilterOperator>?` | `null` | 比较操作符变化时触发的回调。 |
| `ValueChanged` | `Action<string>?` | `null` | 筛选文本变化时触发的回调。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根渲染元素的未匹配属性字典。 |

## 配套类型

### `TextFilterOperator` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Contains` | `0` | 包含匹配（不区分大小写），按钮标签为 `"Contains"`。 |
| `Equals` | `1` | 精确相等匹配（不区分大小写），按钮标签为 `"Equals"`。 |
| `StartsWith` | `2` | 前缀匹配（不区分大小写），按钮标签为 `"Starts"`。 |
| `EndsWith` | `3` | 后缀匹配（不区分大小写），按钮标签为 `"Ends"`。 |
| `NotContains` | `4` | 排除匹配（不包含指定文本，不区分大小写），按钮标签为 `"Excludes"`。 |

## 相关组件

- [数字筛选框](/arc/number-filter-box)：支持单值比较与 `Between`（`a..b`）区间的数字筛选框。
- [筛选工具栏](/arc/filter-toolbar)：集筛选标签、两步菜单、搜索框与全部清除按钮于一体的工具栏。
- [数据表格](/arc/table)：可配合 `TextFilterBox.Matches` 对字符串列执行实时过滤。
- [搜索框](/arc/search-field)：不含比较操作符切换的通用搜索输入框。

## 源码

- `src/AwA.Arc.Tables/Tables/TextFilterBox.cs`
- NuGet 包：`AwAUI.Arc`
