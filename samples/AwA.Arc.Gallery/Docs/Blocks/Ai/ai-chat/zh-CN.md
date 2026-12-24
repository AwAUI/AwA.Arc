---
title: "AI 对话"
summary: "完整的助手对话界面：顶部提供模型与推理强度胶囊和新建对话按钮，支持多会话切换、可折叠推理过程、工具芯片、编号引用、消息复制/点赞操作以及底部消息输入框。"
---

<Demo name="AI chat" />

## 何时使用

`AiChat` 在单个区块中提供完整的多轮助手对话体验：顶部栏集成 `ModelPill` 模型选择胶囊与 **New chat** 按钮，支持就地展开 `ModelMenu` 切换模型与推理强度；下方提供多会话切换胶囊、包含可折叠推理详情与工具徽标的对话消息流、编号引用以及底部消息发送栏。

- **产品主助手页面**：在工作台页面、抽屉或弹窗中直接嵌入开箱即用的多轮 AI 助手。
- **多会话工程与运维协作**：让用户在多个上下文线程（如 `"AOT trim audit"` 与 `"Release notes v4.18"`）之间快速切换或一键开启新会话。
- **透明的推理与工具核验**：支持展开 `"Thought for 1.8s"` 查看推理依据、查看调用的工具标签（如 `search_code`、`inspect_csproj`）以及核对引用编号。
- **消息质量反馈与复用**：每条助手回复均提供一键 `CopyButton` 与点赞/点踩切换按钮。

## 何时不用

- **只需要提示词输入框**：不需要会话列表与消息线程时，请使用 [AI 输入框](/arc/ai-composer)。
- **单问题文章式深度解答**：需要来源卡片与句子级引用联动高亮时，请使用 [AI 回答](/arc/ai-answer)。
- **人与人之间的即时聊天**：团队协作或客服沟通请使用 [聊天线程](/arc/chat-thread) 或 [客服对话](/arc/support-conversation)。
- **独立设置页中的模型配置**：请使用 [模型选择器](/arc/model-picker)。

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

<div class="mx-auto max-w-4xl">
    <AiChat Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var chat = new AiChat
{
    Class = "max-w-4xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("AiChat");
```

## 结构与状态

### 内置交互流程与状态

- **顶部控制栏**：显示消息图标、`"AI chat"` 标题、动态副标题（`"<会话标题> · <N> messages"`）、展示当前模型与 `AiModelEffort` 的 `ModelPill`，以及 **New chat** 按钮。
- **内联模型菜单**：点击 `ModelPill` 后在顶部栏下方展开 `ModelMenu`，可从 `AiModelCatalog.DefaultModels` 中选择模型并调整 `AiModelEffort`（`Low`、`Medium`、`High`）。
- **会话切换条**：为每个 `ChatSession` 渲染 `BlockParts.PillButton` 胶囊；点击 **New chat** 会立即创建并切换到新会话。
- **消息线程**：用户消息右对齐显示在强调色浅底气泡中；助手消息位于左对齐卡片中，包含可折叠推理开关、工具执行 `Badge`、自动换行正文、编号引用徽标，以及 `CopyButton` 和赞/踩按钮。
- **底部发送栏**：由支持回车提交的 `Input` 与 **Send** 主按钮组成，发送后追加用户消息与结合当前模型及推理强度的模拟助手回复。

### 组合与外壳属性

`AiChat` 使用 `BlockParts.Shell("arc-block-ai-chat", Class, Rest, ...)` 包裹：`Class` 合并工具类至根容器，`Rest` 透传未匹配属性。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## 动效

- 会话切换胶囊与模型胶囊应用 `.arc-block-pill` 的 `150ms` 色彩过渡；外层卡片遵循 `.arc-block-card` 过渡令牌。
- 响应 `ArcThemeManager.MotionLevel`：**Full** 播放完整过渡，**Reduced** 切换为 `120ms` 不透明度过渡并移除变换，**Off** 立即更新无动画。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），播报新建会话（`"Created new chat thread."`）、切换模型及收到回复状态。
- **按钮语义与按压态**：会话胶囊设置 `type="button"` 与 `aria-pressed="true|false"`；推理折叠触发器使用原生 `<button type="button">`；装饰性图标均标记 `aria-hidden="true"`。
- **键盘操作**：`Tab` 依次遍历模型胶囊、新建会话按钮、会话胶囊、各条消息的推理折叠与操作按钮，以及底部 `Input` 与 **Send** 按钮；在输入框中按 `Enter` 提交消息。

## 响应式

- 顶部操作区、会话胶囊条、工具标签与引用徽标均采用 `flex-wrap`，在窄容器下自动折行而不产生横向溢出。
- 用户气泡最大宽度为 `max-w-[85%]`，助手回复卡片最大宽度为 `max-w-[92%]`，消息区最小高度为 `min-h-[280px]`。

## API 参考

`AiChat` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [AI 输入框](/arc/ai-composer)：支持斜杠命令、`@` 提及令牌、附件芯片、工具开关与发送/停止切换的独立提示框。
- [AI 回答](/arc/ai-answer)：面向单次问答的文章式布局，提供来源卡片与引用高亮。
- [模型选择器](/arc/model-picker)：用于设置页或表单中的独立模型与推理强度选择控件。
- [聊天线程](/arc/chat-thread)：不含 AI 推理与模型选择的人与人聊天界面。
- [助手记忆](/arc/agent-memory)：管理助手跨会话保留的记忆条目。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiChat.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
