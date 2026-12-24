---
title: "智能体构建器"
summary: "在实时测试对话旁配置 AI 智能体：名称与说明、带估算 token 计数的系统指令、模型选择、带开关的工具列表、就地完成索引的知识来源、带放弃与保存草稿的底部栏，以及带状态徽章的发布操作。"
---

<Demo name="Agent builder" />

## 何时使用

`AgentBuilder` 将左侧的智能体配置工作台与右侧的实时测试沙盒并排呈现，让构建者无需切换页面即可调整智能体身份、系统指令、模型、工具权限与知识来源。任何修改都会把头部状态徽章切换为 `Draft changes`，并在底部弹出包含 `Discard` 与 `Save draft` 的保存栏；右侧测试沙盒会在每次发送测试提示时实时反映当前所选模型、已启用工具数与知识文件数量。

- **AI 平台中的智能体配置工作台**：在客服、研发或运维后台中创建与调试专用助手。
- **提示词、模型与工具联合调优**：切换 `AiModelCatalog.DefaultModels` 中的模型、实时观察系统指令的 `est. tokens` 估算变化、开关工具并在右侧立即验证回复效果。
- **知识库驱动的智能体搭建**：附加知识文档、完成就地索引并在测试对话中验证检索引用。

## 何时不用

- **针对固定测试集做回归评测**：请使用 [Eval suite](/arc/eval-suite) 或 [Prompt studio](/arc/prompt-studio) 对比不同提示词版本的通过率与差异。
- **仅需在聊天中切换模型**：请使用轻量的 [Model picker](/arc/model-picker) 或 [Model menu](/arc/model-menu)。
- **面向终端用户的对话界面**：请使用 [AI chat](/arc/ai-chat)，而非面向配置者的构建沙盒。
- **多智能体协同或有向图编排**：请使用 [Agent orchestrator](/arc/agent-orchestrator) 或 [Workflow canvas](/arc/workflow-canvas)。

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

### 声明式 `.awaui`

```xml
@using AwA.Arc.Blocks

<AgentBuilder Class="max-w-6xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentBuilder
{
    Class = "max-w-6xl",
}
```

### 结构

- **头部栏**：显示滑块图标、`"Agent builder"` 标题、状态徽章（`Published`、`Draft changes` 或 `Unpublished`）以及 `Publish` 发布按钮。
- **左侧配置面板**：
  - **身份与模型**：`Agent name` 输入框、`Model` 下拉选择器（来自 `AiModelCatalog.DefaultModels`，显示提供商与上下文窗口大小）以及单行 `Description` 输入框。
  - **系统指令**：4 行 `Textarea`，右上角通过 `AiModelCatalog.EstimateTokens` 实时计算并展示 `est. tokens`。
  - **工具**：两列工具网格（`Knowledge Search`、`Ticket Lookup`、`Status Page API`、`Refund Trigger`），每项配备 `Switch` 开关并统计已启用比例（如 `3/4 enabled`）。
  - **知识来源**：列出文件名、分块数量、`Indexed` / `Indexing` 状态徽章，进行中的条目提供 `Finish` 完成按钮，标题旁提供 `Add source` 添加新文档。
- **右侧实时测试沙盒**：显示当前模型简称与 `Reset chat` 按钮、用户与智能体对话气泡，以及支持回车提交（`OnSubmit`）的提示词输入框和 `Test` 按钮。
- **未保存更改栏**：当草稿偏离已保存快照时在底部出现，提供 `Discard`（恢复名称、说明与指令快照）和 `Save draft`。

### 设计令牌

本区块与 `AwAUI.Arc.Blocks.Ai` 引用的语义令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-warning`

## 动效

- 配置卡片与消息气泡复用 `.arc-ai-card` 过渡（`160ms var(--ease-arc-standard)`），内嵌的 `Switch` 与 `Select` 原语遵循主题弹簧动效。
- 编辑表单字段时，底部保存栏会随状态动态出现并更新头部发布徽章。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 模式降级为 `120ms` 透明度渐变并关闭位移，**Off** 模式立即生效。

## 无障碍与键盘

- 每个工具切换均使用标准 Arc `Switch` 原语并带有键盘焦点环；所有操作按钮按自然 DOM 顺序可达。
- 内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）会在完成索引、生成测试回复、发布、保存草稿与放弃更改时播报状态。
- 状态徽章同时结合圆点、语义色调与文字标签（`Published`、`Draft changes`、`Indexed`、`Indexing`），不单独依赖颜色传递信息。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次遍历 `Publish`、名称/模型/说明/指令输入框、工具开关、知识来源操作、沙盒输入框、`Test` 与底部保存栏。 |
| `Space` | 切换当前聚焦的工具 `Switch`，或触发聚焦的按钮。 |
| 在沙盒输入框按 `Enter` | 通过 `OnSubmit` 立即发送测试提示词。 |
| 在 `Model` 下拉框按 `ArrowUp` / `ArrowDown` | 在 `Select` 列表中浏览并切换模型选项。 |

## API 参考

`AgentBuilder` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配的 HTML/UI 属性并透传到渲染的根元素。 |

## 相关组件

- [Agent gallery](/arc/agent-gallery)：可按分类筛选、搜索高亮并查看能力与权限详情的现成智能体商店。
- [Prompt studio](/arc/prompt-studio)：用于编写与对比系统提示词及变量的提示词工作台。
- [Eval suite](/arc/eval-suite)：用于对比基准版本与候选版本通过率及逐词差异的评测套件。
- [Knowledge base](/arc/knowledge-base)：管理知识库文档上传、分阶段向量化进度与检索预览。
- [Model picker](/arc/model-picker)：按上下文长度、延迟与价格选择和比较 AI 模型。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentBuilder.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
