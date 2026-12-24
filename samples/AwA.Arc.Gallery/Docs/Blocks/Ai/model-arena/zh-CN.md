---
title: "模型竞技场"
summary: "盲测 A/B 模型对比区块：同一提示词并排生成双模型回答，附带首字延迟、速率与单次费用指标，投票后揭晓模型身份并实时更新 ELO 排行榜。"
---

<Demo name="Model arena" />

## 何时使用

`ModelArena` 用真实的人类偏好回答“哪一个模型更适合我们的业务场景？”，而非只看静态跑分。同一条提示词会并排呈现两份匿名候选回答，并附带首字时间（TTFT）、输出速率与估算费用；在评审者投票前，模型名称与提供方身份始终保持隐藏。

- **评估新模型或新提供方**：用真实工程、客服或 SQL 迁移问题进行盲测对比，排除品牌偏好干扰。
- **把响应质量与延迟、成本放一起权衡**：每张回答卡片底部直接展示首字延迟（`ms`）、生成速率（`tok/s`）和单次估算费用（`$0.0000`）。
- **沉淀团队级模型战绩**：每次投票都会实时刷新胜率与 ELO 排行（`#1`–`#4`），覆盖 `Claude Sonnet 4.5`、`GPT-5.2`、`Claude Opus 4.5` 与 `Gemini 2.5 Pro`。
- **交互式演示与评测台展示**：可直接在卡片内编辑提示词、重新发起对局或切换内置测试轮次，快速搭建盲测演示流程。

## 何时不用

- **单助手多轮对话场景**：请使用 [AI 对话](/arc/ai-chat)，它提供完整的对话消息流、可折叠推理过程与引用标签。
- **对大批量测试集做自动化断言打分**：请使用 [评测套件](/arc/eval-suite)，适合批量跑分与自动回归校验。
- **在设置页或工具栏中选择默认模型与推理强度**：请使用 [模型选择器](/arc/model-picker) 或 [模型菜单](/arc/model-menu)。
- **编辑带变量的提示词模板并对比版本输出差异**：请使用 [提示词工作室](/arc/prompt-studio)，它专注于 `{{variable}}` 模板、测试用例与版本基线对比。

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

<div class="mx-auto w-full max-w-4xl">
    <ModelArena Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
var arena = new ModelArena
{
    Class = "mx-auto w-full max-w-4xl",
    Rest = new AttributeDictionary
    {
        ["aria-label"] = "匿名模型盲测竞技场",
    },
};
```

## 结构与状态

### 布局与对局流程

1. **顶部标题栏**：包含 `Trophy` 图标徽章、“Model arena”标题与副标题，以及右侧的“Next battle”次要按钮（带 `RefreshCw` 图标），点击可切换到下一组预置题目并恢复该提示词已有的投票结果（若尚未投票则保持盲测态）。
2. **提示词输入行**：由 `ControlSize.Small` 的 `Input` 与“Run battle”主按钮组成。输入一条新的非空提示词后点击可从模型池（`Claude Sonnet 4.5`、`GPT-5.2`、`Gemini 2.5 Pro`、`Claude Opus 4.5`）抽取两个模型生成新的匿名对局；若重复提交当前已激活的同一提示词，则会保留既有投票状态以防止重复刷分。
3. **双栏候选对比区**：采用 `grid-cols-1 md:grid-cols-2` 响应式网格并排展示 `Model A` 与 `Model B`。投票前显示“Model A / Model B”与“Anonymous”徽章；投票后揭晓真实模型名称、带圆点的提供方徽章，并为胜出方应用 `border-success bg-success-subtle/20` 高亮边框。
4. **遥测指标页脚**：每张回答卡片底部以等宽数字（`tabular-nums`）显示 `TTFT <ms> ms`、`<tok/s> tok/s` 与 `$<cost>`。
5. **投票操作条**：提供“A is better”、“B is better”、“Tie”和“Both bad”四个按钮；本轮投票后自动禁用，避免重复计票。
6. **实时 ELO 排行榜**：按 `Elo` 从高到低排列，显示名次（`#1`–`#4`）、模型名称、胜率百分比以及 `ELO` 徽章（榜首使用 `BadgeVariant.Secondary`）。

### 交互状态

- **盲测态（投票前）**：模型名称与提供方分别显示为 `Model A`、`Model B` 与 `Anonymous`，四个投票按钮均处于可点击状态。
- **揭晓态（投票后）**：任一投票按钮触发后按提示词记录投票结果，立即揭晓双方模型与提供方，胜出卡片呈现绿色成功边框，参赛场次与 ELO 分数实时更新（单方胜出时胜方 `+8`、负方 `-6`），该提示词下的投票按钮保持禁用态，直至通过“Run battle”提交新提示词或通过“Next battle”切换到未投票的轮次。

### 组合与通用属性

`ModelArena` 底层通过 `BlockParts.Shell`（`data-slot="arc-block-model-arena"`）包裹。`Class` 通过 `BlockParts.Cn` 将额外 Tailwind/Arc 工具类合并到根容器，`Rest` 将未匹配属性（如 `id`、`data-*` 或 `aria-label`）透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-foreground`、`--arc-success`、`--arc-success-subtle`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 候选回答卡片带有 `.arc-ai-card` 类，在投票揭晓胜出方时以 `160ms`（`--ease-arc-standard`）平滑过渡 `border-color`、`background-color` 与 `box-shadow`。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放完整卡片过渡，**Reduced** 退化为 `120ms` 纯透明度过渡并移除位移动画（`[data-arc-motion=reduced]`），**Off** 立即禁用所有过渡（`[data-arc-motion=off]`）。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在投票揭晓双模型身份或切换下一轮对局时自动向屏幕阅读器播报结果。
- **键盘操作**：可通过 `Tab` 依次聚焦“Next battle”按钮、提示词 `Input`、“Run battle”按钮及四个投票按钮，使用 `Enter` 或 `Space` 激活，按钮具备清晰的 `focus-visible:ring-2` 焦点环。
- **非纯色状态区分**：盲测/揭晓状态、胜方徽章（`BadgeVariant.Success`）以及禁用投票按钮均通过明确文本与属性表达，不依赖单一颜色传达信息。

## API 参考

`ModelArena` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 相关组件

- [模型选择器](/arc/model-picker)：组合触发胶囊、结构化菜单与成本延迟摘要的完整模型选择区块。
- [提示词工作室](/arc/prompt-studio)：支持彩色 `{{variable}}` 芯片、测试用例与版本输出对比的模板编辑器。
- [评测套件](/arc/eval-suite)：面向多用例自动回归与指标统计的系统化评测面板。
- [AI 对话](/arc/ai-chat)：支持流式回复、推理过程折叠与编号引用的多轮助手对话界面。
- [深度研究](/arc/research-run)：包含阶段步骤条、研究计划、来源笔记与带引用报告的多阶段研究工作流。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ModelArena.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
