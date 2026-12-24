---
title: "AI 输入框"
summary: "AI 应用的富提示输入框：支持快捷斜杠命令与 @ 提及令牌芯片、可完成的附件上传芯片、工具开关、模型与推理强度选择菜单、字数上限计数器以及发送/停止切换按钮。"
---

<Demo name="AI composer" />

## 何时使用

`AiComposer` 是面向 AI 应用的完整提示词输入面板。它将多行 `Textarea` 与快捷 `/command` 及 `@mention` 令牌切换胶囊、可移除的激活令牌芯片、带完成/删除操作的附件芯片、工具开关（`Web`、`Code`、`Files`）、内联 `ModelPill` 与 `ModelMenu`（支持选择模型与 `AiModelEffort`）、受 `MaxCharacters` 约束的实时字数计数器，以及触发 `OnSend` 的 **Send** / **Stop** 状态按钮整合在一起。

- **对话或助手底部输入区**：在消息流下方或独立工作区中放置完整提示框，并通过 `OnSend` 回调获取拼接后的令牌与提示文本。
- **结构化命令与上下文工作流**：让用户在自由输入之外快速切换 `/summarize`、`/code`、`/cite` 与 `@runbooks`、`@metrics` 令牌。
- **带附件的提示提交**：展示已上传与上传中（`"Uploading 64%"`）的文件芯片，支持完成模拟上传、追加附件或逐个移除。
- **行内调整模型与工具能力**：无需跳转到设置页即可切换联网/代码/文件工具和推理强度（`Low`、`Medium`、`High`）。

## 何时不用

- **简单单行输入或搜索框**：不需要多行输入、令牌和工具开关时，请使用 [输入框](/arc/input) 或 [搜索框](/arc/search-field)。
- **评论区的 `@` 成员或频道提及**：请使用 [提及输入框](/arc/mention-input)。
- **仅需底层带令牌文本编辑器**：请使用 [令牌文本编辑器](/arc/token-text-editor) 自行搭建外框。
- **包含完整消息历史的多轮聊天**：请使用 [AI 对话](/arc/ai-chat)。

## 用法

安装 `AwAUI.Arc.Blocks.Ai`，并在应用启动时注册 Arc 主题令牌与 AI 区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<div class="mx-auto max-w-3xl">
    <AiComposer MaxCharacters="2000"
                OnSend="@HandlePromptSubmit" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var composer = new AiComposer
{
    MaxCharacters = 4000,
    OnSend = payload => Console.WriteLine($"Prompt submitted: {payload}"),
    Class = "max-w-3xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("AiComposer");
```

## 结构与状态

### 内置交互流程与状态

- **快捷令牌与激活芯片**：顶部提供 `/summarize`、`/code`、`/cite`、`@runbooks`、`@metrics` 快捷开关；已激活的令牌以独立芯片展示，斜杠命令采用强调色浅底，提及采用中性底色，点击即可移除。
- **附件芯片栏**：展示已就绪文件（含文件大小）与上传中文件（`"Uploading 64%"` 与 **Finish** 按钮），右侧均有删除按钮；点击工具栏 **Attach** 会追加新附件。
- **多行提示 `Textarea`**：默认 3 行高度，绑定 `MaxLength = MaxCharacters`（默认 `4000`）。
- **底部工具栏**：左侧为 `Web`、`Code`、`Files` 工具开关与 **Attach** 按钮；右侧为 `ModelPill`、等宽数字计数器（`"<len> / <MaxCharacters>"`）与 **Send** / **Stop** 按钮。
- **发送 / 停止与状态条**：当提示为空白时 **Send** 自动禁用；点击 **Send** 后拼接激活令牌与正文并调用 `OnSend?.Invoke(payload)`，按钮切换为危险样式的 **Stop**，下方显示带有 **Streaming** 徽标的状态条。
- **内联 `ModelMenu`**：点击 `ModelPill` 会在工具栏下方展开模型列表与 `AiModelEffort` 推理强度选择。

### 组合与外壳属性

`AiComposer` 使用 `BlockParts.Shell("arc-block-ai-composer", Class, Rest, ...)` 包裹：`Class` 合并工具类至根容器，`Rest` 透传未匹配属性。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## 动效

- 快捷令牌与工具开关使用 `.arc-block-pill` 的 `150ms` 过渡；外层卡片遵循 `.arc-block-card` 过渡令牌。
- 响应 `ArcThemeManager.MotionLevel`：**Full** 播放标准过渡，**Reduced** 退化为 `120ms` 不透明度过渡并禁用位移变换，**Off** 立即更新无动画。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），播报提交（`"Prompt submitted."`）与停止生成（`"Stopped generation."`）状态。
- **按钮与计数语义**：快捷令牌和工具开关设置 `type="button"` 与 `aria-pressed="true|false"`；字符计数器使用 `tabular-nums`，避免输入过程中数字跳动。
- **键盘导航**：`Tab` 依次遍历快捷令牌、激活芯片、附件操作、`Textarea`、工具开关、**Attach**、`ModelPill` 与 **Send** / **Stop** 按钮。

## 响应式

- 快捷令牌条、激活芯片行、附件行以及底部工具栏左右两侧均采用 `flex-wrap`，在侧边栏或窄屏下可自然折行。
- `Textarea` 占满容器宽度，字数计数器随输入实时更新。

## API 参考

`AiComposer` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `MaxCharacters` | `int` | `4000` | 提示 `Textarea` 允许的最大字符数，同时用于底部字数计数器上限显示。 |
| `OnSend` | `Action<string>?` | `null` | 用户点击 **Send** 时触发的回调，参数为激活令牌与输入正文拼接后的提示字符串。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [AI 对话](/arc/ai-chat)：包含会话列表、消息线程、模型切换与反馈操作的完整对话面板。
- [模型选择器](/arc/model-picker)：适合设置在应用设置页中的独立模型与推理强度选择器。
- [令牌文本编辑器](/arc/token-text-editor)：需要自定义外壳时的底层令牌文本编辑器。
- [提及输入框](/arc/mention-input)：带 `@人员` 与 `#频道` 自动补全的评论框。
- [助手记忆](/arc/agent-memory)：管理助手跨会话保留的记忆事实。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiComposer.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
