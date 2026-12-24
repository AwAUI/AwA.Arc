---
title: "提及输入框 (MentionInput)"
summary: "基于 TokenTextEditor 构建的多行编辑器，支持输入 @ 提及人员与 # 关联频道，并输出结构化 MentionValue。"
---

<Demo name="Incident reply composer & structured Mentions" />

## 何时使用

`MentionInput` 基于[令牌文本编辑器 (TokenTextEditor)](/arc/token-text-editor) 构建，用于撰写包含 `@人员` 与 `#频道` 引用的多行消息。当用户在词边界输入 `@` 或 `#` 时，编辑器会弹出不抢占焦点的候选项浮层，提供实时过滤与平滑滑动高亮，并在插入 `@Label` / `#Label` 文本的同时在 `MentionValue` 中精确追踪每个结构化提及的字符偏移量。

- **故障处理与工单回复编辑框**：让工程师输入 `"Thanks @Maya Chen, can @Jordan Lee check #releases?"` 并保留稳定的 `Mention.Id`，便于后端发送精确通知或渲染跳转链接。
- **支持 Enter 发送的即时聊天输入框**：开启 `IsSubmitOnEnter="true"`，在建议浮层未打开时按 `Enter` 提交 `MentionValue`，按 `Shift+Enter` 插入换行。
- **任务描述与评审备注**：将结构化人员指派嵌入自然语言描述，并通过 `MentionSerializer.Serialize(value)` 序列化为 `@[Label](id)` 与 `#[Label](id)` 存储格式。

## 何时不用

- **无需 `@` 或 `#` 引用的普通多行文本**：请使用[多行文本框 (Textarea)](/arc/textarea)。
- **需要自定义触发符号（如 `/` 斜杠命令或 `$` 变量）**：请直接使用[令牌文本编辑器 (TokenTextEditor)](/arc/token-text-editor) 配置自定义 `TokenTrigger`。
- **独立于句子之外的标签集合**：请使用[标签输入框 (TagInput)](/arc/tag-input)。
- **从大型目录中选取单一选项**：请使用[组合框 (Combobox)](/arc/combobox) 或[选择器 (Select)](/arc/select)。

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

<MentionInput People="@_people"
              Channels="@_channels"
              Value="@_draft.Value"
              ValueChanged="v => _draft.Value = v"
              OnMentionAdded="m => Console.WriteLine(m.Id)"
              MinLines="2"
              MaxLines="6"
              Placeholder="输入消息... 键入 @ 提及人员或 # 关联频道" />

@code {
    readonly IReadOnlyList<MentionPerson> _people =
    [
        new("u-maya", "Maya Chen", "资深工程师"),
        new("u-jordan", "Jordan Lee", "故障响应负责人"),
    ];

    readonly IReadOnlyList<MentionChannel> _channels =
    [
        new("c-releases", "releases", "生产环境发布与灰度通知"),
    ];

    readonly State<MentionValue> _draft = new(MentionValue.Empty);
}
```

### C# 代码用法

```csharp
using AwA.Arc;

var draft = new State<MentionValue>(MentionValue.Empty);

new MentionInput
{
    People =
    [
        new("u-maya", "Maya Chen", "资深工程师"),
        new("u-jordan", "Jordan Lee", "故障响应负责人"),
    ],
    Channels =
    [
        new("c-releases", "releases", "生产环境发布与灰度通知"),
    ],
    Value = draft.Value,
    ValueChanged = v => draft.Value = v,
    IsSubmitOnEnter = true,
    OnSubmit = val =>
    {
        string serialized = MentionSerializer.Serialize(val);
        draft.Value = MentionValue.Empty;
    },
};
```

### 按 Enter 发送的聊天框

启用 `IsSubmitOnEnter="true"` 后，按 `Enter` 可直接发送消息，按 `Shift+Enter` 插入换行。当建议浮层处于打开状态时，按 `Enter` 或 `Tab` 会优先选中高亮候选项，避免误发半截提及文本。

<Demo name="Submit on Enter chat thread" />

### 禁用状态

设置 `Disabled="true"` 可锁定会话输入，同时保留已有文本与提及徽章的可读性。

<Demo name="Disabled state" />

## 结构与状态

### 结构组成

1. **令牌文本编辑器**（`arc-token-text-editor`）：在 `MinLines` 与 `MaxLines` 之间自适应增高（`22px * visibleLines + 12px`），并在编辑时自动维护或消解 `TokenSpan` 偏移。
2. **内联令牌条**（`data-slot="arc-token-editor-tokens"`）：在编辑区下方展示当前激活的 `@Person`（强调色胶囊）与 `#Channel`（柔和底色胶囊）标签，并附带移除按钮（`aria-label="Remove {Label}"`）。在令牌末尾按 `Backspace` 可整块原子删除该提及及其尾随空格。
3. **建议弹出层**（`data-slot="arc-mention-suggestions"`）：锚定在编辑器下方（`SideOffset = 6`、`rounded-[18px]`、`shadow-floating`），且不抢占文本焦点（禁用 `OnOpenAutoFocus` / `OnCloseAutoFocus`）。
4. **候选列表行**（`data-slot="arc-mention-suggestion-item"`）：展示姓名首字母头像或 `#` 图标、名称以及 `Role` / `Description` 副标题，由 `ArcListHighlight` 驱动高亮滑块。
5. **空匹配提示**：当触发查询无结果时显示 `No people match "{query}"` 或 `No channels match "{query}"`。

### 触发规则与序列化

- 在空白字符或行首输入 `@` 触发 `Person` 候选，查询词内最多允许包含 `1` 个空格（如 `@maya chen`）；输入 `#` 触发 `Channel` 候选，查询词不允许包含空格。
- 选中候选项后会自动插入 `@Label ` 或 `#Label `（必要时补全尾随空格），更新 `MentionValue`、触发 `OnMentionAdded`，并将焦点保留在编辑器中。
- `MentionSerializer.Serialize(value)` 将结构化提及序列化为 `@[Label](Id)` 与 `#[Label](Id)` 存储标记文本。

### 交互状态

- **受控 / 非受控**（`Value` 与 `DefaultValue`）：传入 `Value` + `ValueChanged` 由父组件管理状态，或传入 `DefaultValue` 由组件自行管理。
- **禁用状态**（`Disabled`）：降低编辑器透明度（`opacity-50`），隐藏令牌移除按钮，并阻止打开建议浮层。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## 动效

- 建议浮层通过 `animate-arc-menu-in` 弹出，候选行高亮通过 `ArcListHighlight`（`MoveTo(..., isScrollable: true)`）平滑滑动切换。
- 通过 `ArcListHighlight` 与弹出层过渡令牌响应 `ArcThemeManager.MotionLevel`。

## 无障碍与键盘

- 建议列表项渲染 `role="option"`，并以 `aria-selected="true"` / `"false"` 同步当前激活行。
- 内联令牌的删除按钮带有 `aria-label="Remove {Label}"`。
- 建议浮层打开或关闭时阻止自动抢占焦点（禁用 `OnOpenAutoFocus` / `OnCloseAutoFocus`），确保键盘输入与鼠标选定后光标始终留在编辑框内。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| 空白或行首输入 `@` / `#` | 打开人员或频道建议浮层。 |
| `ArrowDown` / `ArrowUp`（浮层打开时） | 上下移动高亮项，并在首尾之间循环。 |
| `Enter` / `Tab`（浮层打开时） | 插入当前高亮的提及令牌，触发 `OnMentionAdded` 并保持焦点在编辑器中。 |
| `Escape`（浮层打开时） | 关闭当前触发的建议浮层。 |
| `Enter`（浮层关闭且 `IsSubmitOnEnter = true`） | 通过 `OnSubmit` 提交当前 `MentionValue`。 |
| `Shift+Enter` | 插入换行而不触发提交。 |
| 令牌紧邻处按 `Backspace` | 整块删除前一个提及令牌及其尾随空格。 |

## API 参考

`MentionInput` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultValue` | `MentionValue?` | `null` | 非受控模式下的初始 `MentionValue`。 |
| `Disabled` | `bool` | `false` | 禁用文本编辑、令牌删除及建议弹出层。 |
| `IsSubmitOnEnter` | `bool` | `false` | 为 `true` 时，在浮层关闭状态下按 `Enter`（不含 `Shift`）将触发 `OnSubmit`。 |
| `MaxLines` | `int` | `6` | 开始内部纵向滚动前的最大可见行数。 |
| `MaxSuggestions` | `int` | `6` | 弹出层中最多显示的匹配人员或频道数量。 |
| `MinLines` | `int` | `2` | 决定编辑器初始高度的最小可见行数。 |
| `Placeholder` | `string` | `"Write a message... type @ to mention or # for channels"` | 输入为空时显示的占位提示。 |
| `Value` | `MentionValue?` | `null` | 受控模式下的 `MentionValue`（包含纯文本与结构化 `Mention` 区间）。 |
| `Channels` | `IReadOnlyList<MentionChannel>` | `[]` | 输入 `#` 后参与过滤的频道候选项集合。 |
| `People` | `IReadOnlyList<MentionPerson>` | `[]` | 输入 `@` 后参与过滤的人员候选项集合。 |
| `OnMentionAdded` | `Action<Mention>?` | `null` | 选中并插入一条提及建议时触发的回调。 |
| `OnSubmit` | `Action<MentionValue>?` | `null` | 当 `IsSubmitOnEnter` 为 `true` 且按下 `Enter` 提交时触发的回调。 |
| `ValueChanged` | `Action<MentionValue>?` | `null` | 文本或提及列表发生任何变更时触发的回调。 |
| `Class` | `string?` | `null` | 合并到外层 `TokenTextEditor` 容器的附加 Tailwind 样式类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至外层容器元素的未匹配属性字典。 |

## 配套类型

### `Mention` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Kind` | `MentionKind` | `—` | 提及类型：`Person`（`@`）或 `Channel`（`#`）。 |
| `Id` | `string` | `—` | 所引用人员或频道的稳定唯一标识。 |
| `Label` | `string` | `—` | 显示在 `@` 或 `#` 之后的名称文本。 |
| `Start` | `int` | `—` | 触发符在 `MentionValue.Text` 中的起始字符索引（含）。 |
| `End` | `int` | `—` | 标签结束后的字符索引（不含）。 |
| `Text` | `string` | `—` | 完整令牌文本（`@Label` 或 `#Label`）。 |

### `MentionChannel` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 存入 `Mention.Id` 的稳定频道标识。 |
| `Name` | `string` | `—` | 显示在 `#` 后并参与搜索匹配的频道名称。 |
| `Description` | `string?` | `null` | 显示在频道名下方的可选描述文本，同样参与关键字过滤。 |

### `MentionKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Person` | `0` | 由 `@` 触发的人员提及。 |
| `Channel` | `1` | 由 `#` 触发的频道提及。 |

### `MentionPerson` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 存入 `Mention.Id` 的稳定人员标识。 |
| `Name` | `string` | `—` | 用于建议列表、首字母头像及 `@Label` 令牌的显示名称。 |
| `Role` | `string?` | `null` | 显示在姓名下方的可选职位或团队说明，同样参与过滤。 |

### `MentionValue` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `""` | 包含内联 `@Label` 与 `#Label` 文本的完整字符串。 |
| `Mentions` | `IReadOnlyList<Mention>` | `[]` | 按起始偏移量排序的只读 `Mention` 结构列表。 |

## 相关组件

- [令牌文本编辑器 (TokenTextEditor)](/arc/token-text-editor)：底层多行令牌编辑器，支持自定义任意 `TokenTrigger` 规则。
- [多行文本框 (Textarea)](/arc/textarea)：无提及触发与令牌追踪的纯多行文本框。
- [标签输入框 (TagInput)](/arc/tag-input)：用于收集独立于正文之外的标签、邮箱或关键词列表。
- [评论串 (CommentThread)](/arc/comment-thread)：完整的嵌套评论展示与回复组件。

## 源码

- `src/AwA.Arc.Primitives/SpecialInputs/MentionInput.cs`
- `src/AwA.Arc.Primitives/SpecialInputs/TokenTextEditor.cs`
- NuGet 包：`AwAUI.Arc`
