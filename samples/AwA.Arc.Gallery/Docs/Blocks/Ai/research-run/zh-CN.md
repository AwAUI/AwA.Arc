---
title: "深度研究"
summary: "多阶段深度研究工作流区块：包含 5 阶段步骤条、研究计划清单、带摘录笔记的交互式来源卡片以及可联动高亮来源的带引用综合报告。"
---

<Demo name="Research run" />

## 何时使用

`ResearchRun` 展示深度研究智能体从复杂问题出发、逐步产出带引用报告的全过程。顶部 5 阶段 `Stepper`（`Plan`、`Search`、`Read`、`Synthesize`、`Report`）协调左侧的研究计划清单和来源笔记卡片，与右侧支持一键复制且带编号引用胶囊的综合报告实时联动。

- **深度研究与技术调研门户**：直观呈现智能体如何拆解检索计划、阅读一手资料、提炼笔记并汇总成带引用的结论报告。
- **需要严格溯源的尽调或架构评估简报**：评审者可点击报告正文中内联的编号引用胶囊（`[1]`、`[2]`、`[3]`），高亮定位左侧对应的来源卡片与摘录笔记。
- **分阶段回放与进度检查**：点击顶部 `Stepper` 任意步骤或标题栏右侧的“Stage: <Title>”按钮，可逐阶段查看研究计划完成状态的变化。
- **按主题定制的研究看板**：通过 `Topic` 属性传入自定义研究课题，保留结构化的五阶段研究布局。

## 何时不用

- **只需针对单个问题给出带引用的快速回答**：请使用 [AI 回答](/arc/ai-answer)，适合单次问答的摘要、来源卡片与行内引用展示。
- **需要展示修改文件或执行命令的工具型智能体**：请使用 [智能体运行](/arc/agent-run)。
- **并行调度与监控多个智能体任务**：请使用 [智能体任务](/arc/agent-tasks) 或 [智能体编排](/arc/agent-orchestrator)。
- **单纯展示检索结果列表**：请使用 [搜索结果](/arc/search-results)。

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

<div class="mx-auto w-full max-w-5xl">
    <ResearchRun Topic="对比 .NET 11 门户中的 NativeAOT 冷启动延迟与编译期样式开销" />
</div>
```

### 命令式 C# 用法

```csharp
var research = new ResearchRun
{
    Topic = "Evaluating NativeAOT & compiled styling for full-stack .NET 11 design-system portals",
    Class = "mx-auto w-full max-w-5xl",
};
```

## 结构与状态

### 工作流结构

`ResearchRun` 通过 `BlockParts.Shell`（`data-slot="arc-block-research-run"`）与 `BlockParts.HeaderBar`（`ArcIcons.BookOpen` 图标徽章、“Research run”标题、`Topic` 副标题以及用于切换阶段的次要按钮 `"Stage: <Title>"`）组织界面：

1. **5 阶段 `Stepper`**：依次展示 `Plan`（`Scope queries`）、`Search`（`Gather sources`）、`Read`（`Extract facts`）、`Synthesize`（`Cross-check`）与 `Report`（`Cited brief`）。点击任意步骤可通过 `OnStepClick` 直接切换 `_stageIndex`。
2. **研究计划清单（左侧 `lg:col-span-2` 上部）**：列出三条调研步骤，根据当前阶段（`stage > i || stage == 4`）自动切换完成态绿勾（`ArcIcons.CircleCheck`）与待办圆圈（`ArcIcons.Circle`）。
3. **来源与提炼笔记（左侧 `lg:col-span-2` 下部）**：渲染可点击的来源卡片按钮（`[1]`、`[2]`、`[3]`），包含编号徽章、标题、域名、`"Read"` 成功状态徽章与 `"Note: ..."` 摘录，点击可切换 `_focusedSource`。
4. **综合研究报告（右侧 `lg:col-span-3`）**：顶部显示当前聚焦提示（`"Focused source [N]"` 或 `"Click a citation to inspect source"`）与 `CopyButton`（`"Copy brief"` / `"Copied"`），正文内嵌可点击的 `AiBlockParts.CitationPill` 引用胶囊（`1`、`2`、`3`），与 `_focusedSource` 双向同步。

### 引用与来源联动高亮

点击报告正文中的引用胶囊 `1`、`2` 或 `3` 时，`_focusedSource` 会切换为对应编号，同时点亮该引用胶囊（`bg-accent text-accent-foreground`）以及左侧对应的来源卡片（`border-accent bg-accent-subtle/35 shadow-resting`）；再次点击已聚焦的来源卡片可取消高亮。

### 组合与通用属性

`Class` 通过 `BlockParts.Cn` 合并到外层 `BlockParts.Shell`，`Rest` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-foreground`、`--arc-shadow-resting`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 左侧来源卡片应用 `.arc-ai-card` 类（`160ms` `--ease-arc-standard` 过渡边框、背景与阴影），报告中的引用胶囊应用 `.arc-ai-cite` 类（`140ms` `--ease-arc-standard` 过渡背景、文字与边框色）。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 将卡片过渡降级为 `120ms` 纯透明度变化，**Off** 立即禁用 `.arc-ai-card` 与 `.arc-ai-cite` 的所有过渡动画。

## 无障碍与键盘

- **礼貌式实时播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在切换研究阶段时自动播报 `"Viewing research stage: <Title>."`。
- **语义化引用与来源按钮**：所有来源卡片与 `AiBlockParts.CitationPill` 均渲染为 `<button type="button">`，引用胶囊同时维护 `aria-pressed="true|false"` 表明当前聚焦状态。
- **键盘操作**：`Tab` 可依次遍历头部阶段切换按钮、`Stepper` 步骤项、来源卡片、`CopyButton` 以及报告中的内联引用胶囊；`Enter` 或 `Space` 可切换阶段、聚焦来源或复制研究简报。

## API 参考

`ResearchRun` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Topic` | `string` | `"Evaluating NativeAOT & compiled styling for full-stack .NET 11 design-system portals"` | 展示在标题栏副标题中的研究问题或主题描述。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 相关组件

- [AI 回答](/arc/ai-answer)：面向单次提问的回答页面，包含推理摘要、来源卡片与行内引用。
- [智能体运行](/arc/agent-run)：展示工具调用型智能体编辑文件与执行命令的运行轨迹。
- [智能体任务](/arc/agent-tasks)：追踪多个并行研究或执行任务的多智能体看板。
- [来源卡片](/arc/source-cards)：独立展示网页或文档引用来源的卡片网格。
- [步骤条](/arc/stepper)：`ResearchRun` 顶部使用的多阶段进度指示基础组件。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ResearchRun.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
