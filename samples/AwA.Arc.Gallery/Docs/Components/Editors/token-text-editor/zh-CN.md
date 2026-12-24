---
title: "令牌文本编辑器"
summary: "多行文本编辑器，在纯文本之外追踪结构化 TokenSpan 区间，支持实时触发符查询检测、可移除令牌药丸栏、整块 Backspace 退格删除与 Enter 提交。"
---

<Demo name="Command & variable token composer" />

## 何时使用

`TokenTextEditor` 是一款在普通多行 `Text` 中同步维护结构化 `TokenSpan` 区间（如 `/command`、`@mention`、`#channel` 或 `$variable`）的输入组件。当周围文本发生增删时，它会自动调整后续令牌偏移量；若直接编辑令牌内部则会平滑退化为普通文本；打字时实时检测 `Triggers` 并触发 `TriggerChanged`；下方同步渲染可移除的令牌药丸栏（`ShowTokenBar`），并支持光标在令牌末尾时按 `Backspace` 整块删除以及按 `Enter` 提交。

- **带 `/` 命令与 `$` / `@` 引用的 AI 提示词输入框**：利用 `TokenTrigger`（`LineStart`、`AfterWhitespaceOrLineStart` 或 `Anywhere`）检测激活中的触发查询，并调用 `TokenTextEditor.ApplyInsertToken(...)` 将选中的候选项插入文本。
- **告警规则与模板编辑器**：将自然语言与结构化变量结合（例如 `Notify @oncall when $LATENCY > 250ms`），使业务处理端同时拿到完整 `Text` 字符串与强类型 `IReadOnlyList<TokenSpan>` 元数据。
- **自定义提及或引用选择器**：围绕 `TriggerChanged` 搭建自己的候选浮层，处理人员与频道之外的业务令牌类型。

## 何时不用

- **开箱即用的 `@人员` 与 `#频道` 自动补全输入框**：使用 [提及输入框](/arc/mention-input)。
- **无需追踪结构化令牌的普通多行文本**：使用 [多行文本框](/arc/textarea)。
- **不含周围自然语言正文的纯标签集合**：使用 [标签输入框](/arc/tag-input)。
- **带实时求值与函数挑选器的 Excel 风格表达式**：使用 [公式编辑器](/arc/formula-editor)。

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

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<TokenTextEditor Text="@_text.Value"
                 TextChanged="@(next => _text.Value = next)"
                 Tokens="@_tokens.Value"
                 TokensChanged="@(next => _tokens.Value = next)"
                 Triggers="@_triggers"
                 TriggerChanged="@OnTriggerChanged"
                 Placeholder="输入 / 选择命令，输入 $ 插入变量..."
                 MinLines="2"
                 MaxLines="6"
                 OnSubmit="@HandleSubmit" />
```

### 结合触发查询插入令牌的 C# 用法

```csharp
using AwA.Arc;

TokenTriggerState? activeTrigger = null;
string text = "";
IReadOnlyList<TokenSpan> tokens = [];

var editor = new TokenTextEditor
{
    Triggers =
    [
        new TokenTrigger('/', "Command", TokenTriggerPosition.LineStart),
        new TokenTrigger('$', "Variable", TokenTriggerPosition.AfterWhitespaceOrLineStart),
    ],
    TriggerChanged = state => activeTrigger = state,
    OnSubmit = (submittedText, submittedTokens) => Execute(submittedText, submittedTokens),
};

// 用户从建议列表中选择一项时，将触发区间替换为结构化令牌：
if (activeTrigger is not null)
{
    (text, tokens) = TokenTextEditor.ApplyInsertToken(
        text, tokens, activeTrigger, id: "build", label: "build");
}
```

### 只读与禁用状态

设置 `ReadOnly = true` 可以不带移除按钮地展示已保存模板；执行命令期间可设置 `Disabled = true` 锁定编辑器。

<Demo name="Read-only & disabled states" />

### 结构与交互机制

1. **多行输入框**（`UITextArea`，`Role.TextBox`）：按 `22 px` 行高在 `MinLines`（默认 `2`）至 `MaxLines`（默认 `6`）之间自适应高度，完整保留原生光标、输入法组合、剪贴板和选区能力。
2. **令牌药丸栏**（`ShowTokenBar = true`）：在输入框下方渲染与 `Tokens` 同步的可换行 `arc-token-pill` 徽标条（`"Channel"` 类型采用中性表面底色，其余类型采用 `--arc-accent-subtle`），可编辑状态下每个药丸均附带带无障碍名称的 `"Remove {tok.Label}"` 移除按钮。
3. **触发符检测**（`DetectTrigger`）：从光标沿当前行向前扫描（跳过已存在的令牌区间），命中有效触发规则时通过 `TriggerChanged` 发出 `TokenTriggerState`（退出或关闭时发出 `null`）。
4. **整块退格删除与偏移协调**：当文本恰好结束于某令牌的 `End` 边界时，按 `Backspace` 会整块移除该令牌及其尾随空格；在其他位置编辑时自动平移后续 `TokenSpan` 的起止偏移，若编辑落在令牌内部则自然解散该令牌。

### 设计令牌

该组件及其样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 聚焦边框色与禁用态透明度遵循 Arc 主题标准颜色过渡；令牌药丸即时插入和移除，避免分散注意力。

## 无障碍与键盘

- **语义角色**：内部多行输入框具备 `textbox` 语义。
- **ARIA 属性**：每个令牌移除按钮均设有 `"Remove {Label}"` `aria-label`；当外部未包裹 `<Field>` 标签时，建议通过 `Rest` 为根容器传入 `aria-label`。
- 外接建议菜单浮层时，可通过 `OnEditorKeyDown` 拦截 `ArrowUp`、`ArrowDown`、`Enter` 或 `Escape` 并调用 `e.PreventDefault()`，优先将按键交给候选浮层处理。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| 键入已配置的 `TokenTrigger.Symbol` | 满足 `Position` 规则时通过 `TriggerChanged` 激活实时 `TokenTriggerState` 查询。 |
| `Backspace`（位于令牌结尾边界） | 整块移除末尾 `TokenSpan` 及其尾随空格。 |
| `Enter` | 当 `SubmitOnEnter` 为 true 且未按 `Shift` 时触发 `OnSubmit(Text, Tokens)`。 |
| `Shift+Enter` | 插入换行符而不触发提交。 |

## API 参考

`TokenTextEditor` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultText` | `string` | `""` | 非受控模式下的初始纯文本内容。 |
| `Disabled` | `bool` | `false` | 禁用输入、药丸移除与提交操作，并置灰容器表面。 |
| `EditorRef` | `Ref<Element>?` | `null` | 绑定到内部 textarea 元素的可选外部引用。 |
| `MaxLines` | `int` | `6` | 出现滚动条前的最大可见行数。 |
| `MinLines` | `int` | `2` | 最小可见行数（`>= 1`）。 |
| `Placeholder` | `string?` | `"Type a message..."` | 内容为空时显示的占位提示文本。 |
| `ReadOnly` | `bool` | `false` | 保持文本可选可复制，同时禁止编辑并隐藏药丸移除按钮。 |
| `ShowTokenBar` | `bool` | `true` | 是否在输入框下方显示与 `Tokens` 同步的可移除令牌药丸栏。 |
| `SubmitOnEnter` | `bool` | `true` | 为 true 时，不按 `Shift` 直接按 `Enter` 将触发 `OnSubmit`。 |
| `Text` | `string?` | `null` | 受控纯文本内容（包含令牌对应字符）。 |
| `DefaultTokens` | `IReadOnlyList<TokenSpan>?` | `null` | 非受控模式下的初始 `TokenSpan` 列表。 |
| `Tokens` | `IReadOnlyList<TokenSpan>?` | `null` | 与 `Text` 同步的受控 `TokenSpan` 区间列表。 |
| `Triggers` | `IReadOnlyList<TokenTrigger>` | `[]` | 键入时扫描的触发符定义列表，用于生成 `TokenTriggerState` 查询。 |
| `OnEditorKeyDown` | `Action<KeyEvent>?` | `null` | 在内置按键处理之前触发的拦截器（调用 `e.PreventDefault()` 可消费事件）。 |
| `OnSubmit` | `Action<string, IReadOnlyList<TokenSpan>>?` | `null` | 提交时触发，传入当前 `(text, tokens)`。 |
| `TextChanged` | `Action<string>?` | `null` | 纯文本内容发生变化时触发。 |
| `TokensChanged` | `Action<IReadOnlyList<TokenSpan>>?` | `null` | 令牌区间列表发生变化时触发。 |
| `TriggerChanged` | `Action<TokenTriggerState?>?` | `null` | 当前激活的 `TokenTriggerState` 变化时触发（关闭时传入 `null`）。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配属性集合。 |

## 配套类型

### `TokenSpan`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `string` | `—` | 令牌语义分类（如 `"Command"`、`"Variable"`、`"Channel"`）。 |
| `Id` | `string` | `—` | 用于序列化或业务查找的稳定标识符。 |
| `Label` | `string` | `—` | 渲染在文本与药丸中的显示名称（不含触发符号前缀）。 |
| `Start` | `int` | `—` | 令牌在 `Text` 中从零开始的包含起始字符偏移。 |
| `End` | `int` | `—` | 令牌在 `Text` 中的不包含结束字符偏移。 |
| `Length` | `int` | `—` | 计算得到的令牌字符跨度长度（`End - Start`）。 |

### `TokenTrigger`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Symbol` | `char` | `—` | 启动查询的触发字符（如 `'/'`、`'@'` 或 `'$'`）。 |
| `Kind` | `string` | `—` | 由该触发符插入令牌时赋予的 `Kind` 分类名。 |
| `Position` | `TokenTriggerPosition` | `AfterWhitespaceOrLineStart` | 限定触发字符允许生效的位置规则。 |
| `AllowSpacesInQuery` | `bool` | `false` | 是否允许在查询词中包含空格（上限由 `MaxQuerySpaces` 控制）。 |
| `MaxQuerySpaces` | `int` | `1` | 开启 `AllowSpacesInQuery` 时查询中允许的最大空格数。 |
| `IsEnabled` | `bool` | `true` | 是否启用该触发符规则的扫描匹配。 |

### `TokenTriggerPosition`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Anywhere` | `0` | 无论前一个字符是什么都可触发查询。 |
| `AfterWhitespaceOrLineStart` | `1` | 仅在文本开头、换行符之后或空白字符之后触发查询。 |
| `LineStart` | `2` | 仅在文本首个字符或紧跟换行符之后触发查询。 |

### `TokenTriggerState`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Trigger` | `TokenTrigger` | `—` | 当前命中的 `TokenTrigger` 定义。 |
| `Start` | `int` | `—` | 触发符号在 `Text` 中从零开始的索引位置。 |
| `End` | `int` | `—` | 标记当前查询结尾的光标字符索引。 |
| `Query` | `string` | `—` | 触发符号之后已键入的查询子串（`Text[Start+1..End]`）。 |

## 相关组件

- [提及输入框](/arc/mention-input)：内置 `@人员` 与 `#频道` 候选菜单的即用型组件。
- [多行文本框](/arc/textarea)：不含令牌追踪的普通多行文本输入控件。
- [标签输入框](/arc/tag-input)：无正文环绕的离散多标签输入控件。
- [公式编辑器](/arc/formula-editor)：带变量/函数挑选面板与实时求值的表达式编辑器。
- [AI 输入框](/arc/ai-composer)：集成附件、工具选择与模型切换的完整 AI 提示词输入框。

## 源码

- `src/AwA.Arc.Primitives/SpecialInputs/TokenTextEditor.cs`
- NuGet 包：`AwAUI.Arc`
