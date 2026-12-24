---
title: "多行文本框 (Textarea)"
summary: "多行纯文本编辑器，支持按行数计算最小高度、MaxLength 截断限制、实时等宽字数统计与校验状态。"
---

<Demo name="Preview" />

## 何时使用

`Textarea` 是用于撰写备注、评论、描述与多段纯文本的标准控件。它在原生 `AwAUI.UI.TextArea` 上封装了 Arc 的 `border-border-strong` 外框，按 `Rows` 自动计算初始最小高度（`Rows * 22 + 20` px），支持在输入时执行 `MaxLength` 硬性截断，并在开启 `ShowCount="true"` 时在右下方渲染等宽字符计数（达到上限时自动转为 `text-danger`）。

- **工单回复与内部备注**：采集多句回复内容、退款原因或故障摘要，提供舒适的纵向输入高度（如 `Rows="4"` 或更高）。
- **个人简介、发布说明与商品描述**：结合 `MaxLength` 与 `ShowCount="true"`，在用户输入时实时反馈 `"142 / 200"`，明确字数上限。
- **只读或归档的多行文本展示**：通过 `ReadOnly="true"` 或 `Disabled="true"` 展示不可修改的历史变更记录或审计备注。

## 何时不用

- **姓名、邮箱或 URL 等单行文本**：请使用[输入框 (Input)](/arc/input)，避免误按回车换行且支持 `Leading`/`Trailing` 插槽。
- **需要超出上限后仍保留文本并仅做视觉警告的软限制**：请将原生 `AwAUI.UI.TextArea` 放入[表单字段 (FormField)](/arc/form-field) 中，以实现不截断的溢出提示。
- **需要 `@人员` 与 `#频道` 自动补全令牌的消息编辑**：请使用[提及输入框 (MentionInput)](/arc/mention-input) 或[令牌文本编辑器 (TokenTextEditor)](/arc/token-text-editor)。
- **需要标题、列表、链接或富文本排版**：请使用[富文本编辑器 (RichTextEditor)](/arc/rich-text-editor) 或[Markdown 渲染 (Markdown)](/arc/markdown)。
- **卡片或标题上的点击原位编辑**：请使用[原位编辑 (InlineEdit)](/arc/inline-edit)。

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

<FormItem Label="版本发布说明" For="release-notes" Required="true">
    <Textarea Id="release-notes"
              Value="@_notes.Value"
              ValueChanged="v => _notes.Value = v"
              Placeholder="撰写版本发布说明..."
              Rows="4"
              MaxLength="200"
              ShowCount="true" />
</FormItem>

@code {
    readonly State<string> _notes = new("AwA.Arc brings tactile spring physics and OKLCH design tokens to AwAUI.");
}
```

### C# 代码用法

```csharp
using AwA.Arc;

var notes = new State<string>("");

new Textarea
{
    Id = "release-notes",
    Value = notes.Value,
    ValueChanged = v => notes.Value = v,
    Placeholder = "撰写版本发布说明...",
    Rows = 4,
    MaxLength = 200,
    ShowCount = true,
};
```

### 状态展示

使用 `Invalid="true"` 启用危险色边框（`border-danger`）与 `aria-invalid="true"`；使用 `ReadOnly="true"` 允许选中与复制但禁止编辑；使用 `Disabled="true"` 降低透明度（`opacity-60`）并锁定输入。

<Demo name="States" />

## 结构与状态

### 结构组成

1. **多行文本编辑器**（`data-slot="arc-textarea"`、`role="textbox"`）：渲染 `AwAUI.UI.TextArea`，应用 `rounded-control border border-border-strong bg-surface p-3 text-sm`，设置 `rows="{Rows}"` 与 `min-height: {Rows * 22 + 20}px`。
2. **外层包装器**（`data-slot="arc-textarea-wrapper"`）：开启 `ShowCount="true"` 时将编辑器与计数行包裹在 `flex w-full flex-col gap-1.5` 中并将 `Class` 合并到包装器；关闭 `ShowCount` 时 `Class` 直接合并到编辑器本身。
3. **等宽字符计数器**（`data-slot="arc-textarea-count"`）：在 `ShowCount="true"` 时渲染于编辑器下方右对齐位置，显示 `"{count} / {MaxLength}"`（未设 `MaxLength` 时仅显示 `"{count}"`），当 `count >= MaxLength` 时从 `text-muted` 变为 `text-danger`。

### 交互状态

- **硬性 `MaxLength` 截断**：当设置 `MaxLength >= 0` 时，除输出 `maxlength` 属性外，还在 `OnInput` 中对 `e.Value` 进行截断并在发生截断时调用 `Invalidate()` 同步视图。
- **受控 / 非受控**（`Value` 与内部 `ControllableState<string>`）：传入 `Value` + `ValueChanged` 由外部管理文本，或省略 `Value` 交由组件自行维护。
- **无效 / 只读 / 禁用**：`Invalid` 设置 `data-invalid="true"`、`aria-invalid="true"` 与危险色边框；`ReadOnly` 保持聚焦与复制能力；`Disabled` 应用 `pointer-events-none bg-surface-muted opacity-60`。

### 文案规范与最佳实践

- 始终通过[表单与表单项 (Form & FormItem)](/arc/form)、[表单字段 (FormField)](/arc/form-field) 或[字段与外框 (Field & FieldFrame)](/arc/field) 提供可见标签，不要仅依赖 `Placeholder` 说明字段含义。
- 若跨平台比较或持久化文本内容，建议在提交层统一规范 `\r\n` 与 `\n` 换行符。
- 根据预期篇幅合理设置 `Rows`（简短备注可用 `Rows="3"`，长摘要建议 `Rows="6"`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## 动效

- 在静止、悬停、`focus-visible` 与无效状态之间平滑过渡 `border-color` 与 `background-color`，不改变控件几何尺寸。

## 无障碍与键盘

- 设置 `role="textbox"`，在 `Invalid="true"` 时设置 `aria-invalid="true"`，并在配置 `MaxLength` 时输出 `maxlength`。
- 将 `Id` 与 `FormItem.For` / `Field.For` 配对（或通过 `Rest` 传入 `aria-label` / `aria-describedby`），确保屏幕阅读器完整播报标签与错误提示。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 移入或移出多行文本框（`Disabled="true"` 时跳过）。 |
| `Enter` | 在当前光标位置插入换行符。 |
| 导航与剪贴板快捷键 | 原生多行光标移动（`Up`/`Down`/`Home`/`End`）、文本选区、撤销/重做及复制粘贴快捷键。 |

## API 参考

`Textarea` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | 禁用文本输入、应用 `opacity-60` 并阻止指针交互。 |
| `Id` | `string?` | `null` | 赋予内部 `<textarea>` 的元素 ID，用于 `<label for="...">` 关联。 |
| `Invalid` | `bool` | `false` | 应用危险色边框（`border-danger`）并设置 `aria-invalid="true"`。 |
| `MaxLength` | `int?` | `null` | 可选的最大字符数限制，在输入时截断并配合 `ShowCount` 展示上限。 |
| `Placeholder` | `string?` | `null` | 编辑框为空时显示的弱化提示文本。 |
| `ReadOnly` | `bool` | `false` | 禁止编辑内容，但保留聚焦、选中与复制功能。 |
| `Rows` | `int` | `4` | 最小可见行数，用于计算 `min-height`（`Rows * 22 + 20` px；最小为 1）。 |
| `ShowCount` | `bool` | `false` | 在编辑器下方显示实时等宽字符计数（`"n / MaxLength"` 或 `"n"`）。 |
| `Value` | `string?` | `null` | 受控模式下的多行文本值。 |
| `ValueChanged` | `Action<string>?` | `null` | 文本编辑时触发并传回（截断后）最新字符串的回调。 |
| `Class` | `string?` | `null` | 当 `ShowCount="true"` 时合并到外层包装器，否则直接合并到编辑器元素。 |
| `Ref` | `Ref<Element>?` | `null` | 转发至内部 `AwAUI.UI.TextArea` 元素的引用对象。 |
| `Rest` | `AttributeDictionary?` | `null` | 合并到内部 `AwAUI.UI.TextArea` 元素的未匹配属性字典。 |

## 相关组件

- [输入框 (Input)](/arc/input)：支持 `Outline`/`Ghost` 外观与 `Leading`/`Trailing` 插槽的单行输入框。
- [表单字段 (FormField)](/arc/form-field)：带预留不跳动校验消息行与软上限溢出提示的单字段包装器。
- [提及输入框 (MentionInput)](/arc/mention-input)：支持 `@人员` 与 `#频道` 自动补全令牌的多行编辑器。
- [富文本编辑器 (RichTextEditor)](/arc/rich-text-editor)：支持标题、列表与行内样式的富文本编辑器。

## 源码

- `src/AwA.Arc.Primitives/TextFields/Textarea.cs`
- NuGet 包：`AwAUI.Arc`
