---
title: "AI 内联编辑"
summary: "原地使用 AI 改写段落：输入改写指令或选择快捷预设，通过 WordDiff 在原文中以删除线与高亮新增词直观对比差异，并支持逐段或一键全部接受与拒绝。"
---

<Demo name="AI inline edit" />

## 何时使用

`AiInlineEdit` 让创作者无需离开当前段落即可完成 AI 辅助润色。用户可以输入自定义改写指令或一键切换预设（`Shorter`、`Clearer`、`Formal`），直接在段落内通过 `WordDiff` 查看逐词删除线与新增着色差异，并针对每一处改动单独决定接受或拒绝，或一键应用全部更改。

- **文档、邮件与发布说明润色**：在不脱离上下文的前提下精简、澄清或正式化段落表达。
- **人工把关的审阅流程**：在改写内容正式落盘前，逐处核对每个被替换的词组。
- **细粒度差异预览**：用词级增删对比替代整段静默覆盖，让修改一目了然。

## 何时不用

- **从零起草新提示词**：没有对照原文时，请使用 [AI 输入框](/arc/ai-composer) 或 [AI 对话](/arc/ai-chat)。
- **跨多段落的整页阅读与侧边协助**：需要阅读整篇文档并同时问答与改稿时，请使用 [AI 侧边面板](/arc/ai-side-panel)。
- **无 AI 参与的普通字段行内重命名**：请使用 [行内编辑](/arc/inline-edit)。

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
    <AiInlineEdit Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var inlineEdit = new AiInlineEdit
{
    Class = "max-w-3xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("AiInlineEdit");
```

## 结构与状态

### 内置交互流程与状态

- **顶部栏**：显示笔线图标、`"AI inline edit"` 标题、副标题，以及实时变更统计徽标（`"+<N> / -<M> words"`），当全部改动均已处理后自动切换为成功色调。
- **指令输入框与预设胶囊**：包含改写指令 `Input`、**Rewrite** 主按钮（会根据指令中的 `bullet`/`list`、`short`/`concise`/`brief`、`formal`/`executive`、`casual`/`friendly` 或自定义内容生成对应改写）以及 `Shorter`、`Clearer`、`Formal` 三个预设按钮；若当前已有逐块审阅记录，重新生成改写时会先将已接受的修改保留到基准段落中（拒绝或未决部分保持原文），再重新计算差异并清空裁决映射。
- **段落内联 `WordDiff`**：基于 `WordDiff.Compute(before, after)` 将相邻的删改合并为可审阅的变更块，删除片段应用 `.arc-ai-diff-del`（危险色浅底+删除线），新增片段应用 `.arc-ai-diff-ins`（成功色浅底+中等字重）；逐块接受或拒绝会立即在原文中收敛显示。
- **批量与逐块操作区**：展示 `"Changes · <pending> pending of <total>"` 计数与 **Reject all** / **Accept all** 按钮，二者仅对尚未裁决的剩余变更块生效（保留用户已单独确认或拒绝的区块）；下方逐行列出每处变更的前后对比及 **Reject** / **Accept** 按钮，裁决后变为 **Accepted** / **Rejected** 徽标。

### 组合与外壳属性

`AiInlineEdit` 使用 `BlockParts.Shell("arc-block-ai-inline-edit", Class, Rest, ...)` 包裹：`Class` 合并工具类至根容器，`Rest` 透传未匹配属性。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-foreground`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## 动效

- 预设切换胶囊使用 `.arc-block-pill` 的 `150ms` 过渡；`.arc-ai-diff-del` 始终附带 `line-through` 删除线样式。
- 响应 `ArcThemeManager.MotionLevel`：**Full** 播放标准过渡，**Reduced** 切换为 `120ms` 不透明度过渡并禁用位移，**Off** 立即生效无动画。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在生成预设改写、拒绝剩余修改（`"Rejected remaining edits."`）或接受剩余修改（`"Accepted remaining inline edits."`）后播报反馈。
- **非纯色差异区分**：删除文本同时具备删除线与危险色底，新增文本具备加粗与成功色底，每处变更在裁决后还会显示文字徽标（**Accepted** / **Rejected**）。
- **键盘导航**：`Tab` 依次流经指令输入框、**Rewrite** 按钮、预设胶囊（`aria-pressed="true|false"`）、**Reject all**、**Accept all** 以及每条变更的 **Reject** / **Accept** 按钮。

## 响应式

- 指令输入区、预设胶囊栏、批量操作头以及逐块对比行均配置 `flex-wrap`，在窄容器下自动折行避免裁切。
- 段落容器使用 `whitespace-pre-wrap`，确保在不同列宽下保持自然换行。

## API 参考

`AiInlineEdit` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [AI 侧边面板](/arc/ai-side-panel)：停靠在多段落文档旁的 AI 助手，支持页面问答与改写应用/撤销。
- [AI 输入框](/arc/ai-composer)：用于撰写全新提示词的输入面板，支持令牌、附件与模型参数控制。
- [提示词工作室](/arc/prompt-studio)：使用词级对比评估与迭代不同版本提示词模板。
- [行内编辑](/arc/inline-edit)：无需 AI 差异对比的轻量级行内标题/数值编辑原语。
- [差异编辑器](/arc/diff-editor)：面向代码与长文本的专职双栏对比视图。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiInlineEdit.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
