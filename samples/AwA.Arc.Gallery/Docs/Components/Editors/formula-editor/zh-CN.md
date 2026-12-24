---
title: "公式编辑器"
summary: "基于 CodeEditor 与纯 C# FormulaEngine 构建的 Excel 风格公式编辑器，支持实时求值预览、变量与函数挑选器、波浪线诊断、自动补全与参数签名提示。"
---

<Demo name="Excel-style formula editor" />

## 何时使用

`FormulaEditor` 将配置了 `"formula"` Monarch 词法规则的嵌入式 `CodeEditor` 与纯 C#、零反射的 `FormulaEngine` 求值引擎结合在一起。它提供语法高亮、括号配对指示、变量与函数自动补全、函数调用签名提示、基于 `EditorDocument.SetDiagnostics` 的实时波浪线诊断、实时求值预览栏，以及可筛选的变量/函数插入面板。

- **定价、折扣与税费规则配置**：让业务人员编写如 `ROUND((subtotal - discount) * (1 + taxRate), 2)` 的公式，并借助 `SampleValues` 实时预览计算结果与推断类型。
- **计算列与工作流条件校验**：在保存表达式之前，实时校验语法、函数参数个数与已声明变量名，避免运行时才暴露错误。
- **无代码公式引导编辑**：启用 `ShowPickerPanel = true`，让用户通过分类标签与搜索筛选直接点击插入函数模板或变量到光标处（`InsertToken`）。
- **只读审阅视图**：设置 `ReadOnly = true` 即可安全展示已有公式、诊断信息与求值结果而不允许修改。

## 何时不用

- **编写 C#、TypeScript、SQL 或 JSON 等通用源码**：使用 [代码编辑器](/arc/code-editor)。
- **对比两个版本的公式或脚本差异**：使用 [差异编辑器](/arc/diff-editor)。
- **在自然语言输入框中插入 `@` 提及或 `/` 命令徽标**：使用 [令牌文本编辑器](/arc/token-text-editor)。
- **输入单个数字或进行数值拖拽微调**：使用 [数字输入框](/arc/number-field) 或 [数值滑动输入框](/arc/scrub-input)。

## 用法

安装 `AwAUI.Arc.Editor.Controls` 并在应用启动时注册 Arc 主题令牌与编辑器控件：

```bash
dotnet add package AwAUI.Arc.Editor.Controls
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcEditorControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<FormulaEditor DefaultValue="ROUND((subtotal - discount) * (1 + taxRate), 2)"
               Variables="@_variables"
               SampleValues="@_samples"
               ShowPickerPanel="true"
               ShowPreviewBar="true"
               ShowErrorBar="true"
               OnValueChange="@(expr => _formula.Value = expr)"
               OnEvaluationChange="@(eval => HandleResult(eval))" />
```

### C# 命令式用法

```csharp
using AwA.Arc;

var variables = new FormulaVariable[]
{
    new("subtotal", FormulaValueKind.Number, "税前订单小计", FormulaValue.FromNumber(1200)),
    new("discount", FormulaValueKind.Number, "固定折扣金额", FormulaValue.FromNumber(150)),
    new("taxRate", FormulaValueKind.Number, "税率（小数表示）", FormulaValue.FromNumber(0.08)),
};

var samples = new Dictionary<string, FormulaValue>(StringComparer.OrdinalIgnoreCase)
{
    ["subtotal"] = FormulaValue.FromNumber(1200),
    ["discount"] = FormulaValue.FromNumber(150),
    ["taxRate"] = FormulaValue.FromNumber(0.08),
};

var formulaEditor = new FormulaEditor
{
    DefaultValue = "ROUND((subtotal - discount) * (1 + taxRate), 2)",
    Variables = variables,
    SampleValues = samples,
    ShowPickerPanel = true,
    ShowPreviewBar = true,
    ShowErrorBar = true,
    OnEvaluationChange = result =>
    {
        if (result.Success)
        {
            Console.WriteLine($"求值结果 ({result.InferredType}): {result.Value.ToDisplayString()}");
        }
    },
};
```

### 结构与功能

1. **顶部状态栏**：显示 `fx` 标识、当前光标所在函数调用的参数签名提示（`FormulaEngine.GetActiveCall`）以及匹配括号状态（`GetMatchingBracketAt`）。
2. **嵌入式 `CodeEditor` 编辑区**（`EditorHeight`，默认 `"84px"`）：提供 `"formula"` 词法高亮、括号配对、自动补全（`GetCompletionsAt`）、参数提示（`GetSignatureHelpAt`）和实时诊断波浪线。
3. **诊断错误栏**（`ShowErrorBar`）：当 `eval.Diagnostics.Count > 0` 时，在编辑区下方展示词法、语法与类型检查错误消息。
4. **实时求值预览栏**（`ShowPreviewBar`）：在受控的深度、节点数与步数上限（`FormulaEngine.DefaultMaxDepth`、`DefaultMaxNodes`、`DefaultMaxSteps`）内结合 `SampleValues` 安全求值，并展示结果 `FormulaValue` 与 `InferredType`。
5. **变量与函数挑选面板**（`ShowPickerPanel`）：支持按名称筛选的 `functions` / `variables` 标签面板，点击条目即可通过 `InsertToken(text)` 插入到光标位置。

### 交互状态

- **受控与非受控模式**：同时设置 `Value` 与 `OnValueChange` 由父级托管状态；仅传 `DefaultValue` 时由内部维护文本（通过 `CurrentText` 读取最新公式）。
- **未声明变量策略**：默认（`AllowUnknownVariables = false`）情况下，引用未声明的标识符会发出错误诊断；设为 `true` 可放行动态变量。
- **只读模式（`ReadOnly`）**：同步将底层 `EditorDocument` 与 `CodeEditor` 设为只读，并禁用挑选器插入操作。

### 设计令牌

`FormulaEditor` 及其内置 `CodeEditor` 引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 光标闪烁及补全/签名浮层继承自内置 `CodeEditor` 与 `ArcThemeManager.MotionLevel`。
- 挑选器标签页切换与诊断结果刷新均即时响应，不会引起布局抖动。

## 无障碍与键盘

- **语义角色**：`group`（通过 `AriaLabel` 命名，默认 `"Formula editor"`），嵌入式编辑区具备 `textbox` 语义。
- **ARIA 属性**：`aria-invalid`、`aria-label`、`aria-live`、`aria-selected`。
- 在同一规则配置页中放置多个公式编辑器时，建议分别设置清晰的 `AriaLabel`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Ctrl+Space`（`Cmd+Space`） | 打开函数与变量自动补全建议列表。 |
| `Ctrl+Shift+Space` | 触发当前函数调用的参数签名提示。 |
| `Tab` / `Enter`（补全列表内） | 接受高亮选中的函数或变量补全项。 |
| `Escape` | 关闭打开的补全或参数签名浮层。 |

## API 参考

`FormulaEditor` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowUnknownVariables` | `bool` | `false` | 忽略未在 `Variables` / `SampleValues` 中声明的标识符错误。 |
| `AriaLabel` | `string` | `"Formula editor"` | 公式编辑器分组区域的无障碍名称。 |
| `DefaultValue` | `string` | `""` | 非受控模式下的初始公式表达式文本。 |
| `EditorHeight` | `string` | `"84px"` | 嵌入式 `CodeEditor` 编辑区的 CSS 高度（最小 `56px`）。 |
| `ReadOnly` | `bool` | `false` | 为 true 时禁止编辑公式或通过挑选面板插入内容。 |
| `ShowErrorBar` | `bool` | `true` | 是否在编辑区下方显示语法/语义诊断错误栏。 |
| `ShowPickerPanel` | `bool` | `true` | 是否显示可搜索的变量与函数插入面板。 |
| `ShowPreviewBar` | `bool` | `true` | 是否显示实时求值结果与推断类型预览栏。 |
| `Value` | `string?` | `null` | 非 null 时作为受控公式表达式文本。 |
| `SampleValues` | `IReadOnlyDictionary<string, FormulaValue>?` | `null` | 供实时求值预览使用的示例变量值字典。 |
| `Variables` | `IReadOnlyList<FormulaVariable>?` | `null` | 暴露给挑选面板、自动补全与类型检查的变量目录。 |
| `OnEvaluationChange` | `Action<FormulaEvaluationResult>?` | `null` | 每次公式求值结果更新时触发。 |
| `OnValueChange` | `Action<string>?` | `null` | 公式文本发生变化时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配属性集合。 |
| `CurrentText` | `string` | `只读` | 底层文档中当前的公式表达式文本。 |
| `Document` | `EditorDocument?` | `只读` | 支撑嵌入式 `CodeEditor` 的 `EditorDocument` 实例。 |
| `LastEvaluation` | `FormulaEvaluationResult` | `只读` | 最近一次解析、类型检查与求值结果。 |

## 配套类型

### `EditorDocument`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Resource` | `Uri` | `—` | 标识该公式文档的唯一资源 URI。 |
| `LanguageId` | `string` | `"formula"` | 绑定到该文档的语言 ID。 |
| `IsDisposed` | `bool` | `—` | 文档已被释放时为 true。 |
| `IsReadOnly` | `bool` | `false` | 文档是否禁止编辑。 |
| `ViewCount` | `int` | `—` | 当前附加并观察该文档的编辑器视图数量。 |
| `Version` | `int` | `—` | 单调递增的文档编辑版本号。 |
| `AlternativeVersion` | `int` | `—` | 跨撤销/重做步骤更新的备选版本号。 |
| `LineCount` | `int` | `—` | 文档总行数。 |
| `Length` | `int` | `—` | 文档的 UTF-16 字符总长度。 |
| `EndOfLine` | `string` | `—` | 行尾换行符字符串（`"\n"` 或 `"\r\n"`）。 |
| `EndOfLineSequence` | `EndOfLineSequence` | `LF` | 当前生效的行尾序列枚举。 |
| `CanUndo` | `bool` | `—` | 是否存在可撤销的编辑步骤。 |
| `CanRedo` | `bool` | `—` | 是否存在可重做的编辑步骤。 |

### `EndOfLineSequence`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `LF` | `0` | Unix 换行符（`\n`）。 |
| `CRLF` | `1` | Windows 回车换行符（`\r\n`）。 |

### `FormulaDiagnostic`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Start` | `int` | `—` | 诊断范围的从零开始 UTF-16 起始偏移。 |
| `Length` | `int` | `—` | 诊断范围的字符长度。 |
| `Message` | `string` | `—` | 可读的语法、类型或求值错误说明。 |
| `Severity` | `CodeEditorDiagnosticSeverity` | `Error` | 映射到编辑区波浪线与错误栏徽标的严重级别。 |
| `Code` | `string?` | `null` | 可选的诊断规则或错误代码。 |

### `FormulaEvaluationResult`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Success` | `bool` | `—` | 解析、类型检查与求值均无错误时为 true。 |
| `Value` | `FormulaValue` | `—` | 运行时求值结果（`Success` 为 false 时为错误值）。 |
| `InferredType` | `FormulaValueKind` | `—` | 表达式静态推断或实际求得的 `FormulaValueKind`。 |
| `Diagnostics` | `IReadOnlyList<FormulaDiagnostic>` | `—` | 词法、语法与求值阶段产生的诊断列表。 |
| `Tokens` | `IReadOnlyList<FormulaToken>` | `—` | 由 `FormulaEngine.Tokenize` 生成的词法令牌流。 |

### `FormulaToken`（struct）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `FormulaTokenKind` | `—` | 令牌类别（数字、字符串、布尔、标识符、函数、运算符、括号、逗号、空白、错误）。 |
| `Start` | `int` | `—` | 公式文本中从零开始的 UTF-16 起始偏移。 |
| `Length` | `int` | `—` | 以 UTF-16 代码单元计的令牌长度。 |
| `Text` | `string` | `—` | 原始令牌子串。 |
| `End` | `int` | `—` | 结束偏移（`Start + Length`）。 |

### `FormulaValue`（struct）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `FormulaValueKind` | `—` | 区分空值、数字、字符串、布尔值或错误值。 |
| `NumberValue` | `double` | `0.0` | `Kind` 为 `FormulaValueKind.Number` 时的数值载荷。 |
| `TextValue` | `string` | `""` | 字符串或错误消息载荷，或其他类型的显示文本。 |
| `BoolValue` | `bool` | `false` | `Kind` 为 `FormulaValueKind.Boolean` 时的布尔载荷。 |
| `IsError` | `bool` | `—` | 当 `Kind` 为 `FormulaValueKind.Error` 时为 true。 |
| `IsEmpty` | `bool` | `—` | 当 `Kind` 为 `FormulaValueKind.Empty` 时为 true。 |

### `FormulaValueKind`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Empty` | `0` | 未初始化或空公式结果。 |
| `Number` | `1` | 有限双精度浮点数值。 |
| `String` | `2` | UTF-16 字符串值。 |
| `Boolean` | `3` | 逻辑布尔值 `TRUE` 或 `FALSE`。 |
| `Error` | `4` | 求值或类型检查错误结果。 |

### `FormulaVariable`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 在公式表达式中引用的变量标识符名称。 |
| `Type` | `FormulaValueKind` | `—` | 声明的数值类型，用于静态类型检查与挑选面板徽标。 |
| `Description` | `string?` | `null` | 显示在自动补全和变量挑选面板中的说明文本。 |
| `SampleValue` | `FormulaValue?` | `null` | 用于实时求值预览的可选默认示例值。 |

## 相关组件

- [代码编辑器](/arc/code-editor)：支持 89 种语言与 LSP 集成的完整 Monaco 架构源码编辑器。
- [差异编辑器](/arc/diff-editor)：支持 `F7` 导航与变更块回退的并排/内联差异对比编辑器。
- [令牌文本编辑器](/arc/token-text-editor)：支持触发查询与结构化 `TokenSpan` 药丸的多行编辑器。
- [数字输入框](/arc/number-field)：带步进控制与格式化的数值输入控件。

## 源码

- `src/AwA.Arc.Editor.Controls/FormulaEditor/FormulaEditor.cs`
- `src/AwA.Arc.Editor.Controls/FormulaEditor/FormulaEngine.cs`
- NuGet 包：`AwAUI.Arc.Editor.Controls`
