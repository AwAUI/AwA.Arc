---
title: "评测套件"
summary: "面向提示词与模型的回归评测套件：对比基准版本与候选版本的通过率及百分点变化，按通过、失败、退步、修复状态筛选用例，并在详情检查器中切换逐词差异与并排输出对比。"
---

<Demo name="Eval suite" />

## 何时使用

`EvalSuite` 用于在提示词或模型版本上线前对比基准版本（`v2.3 production`）与递增候选版本（`v2.4`、`v2.5`、`v2.6`…）在回归测试集上的表现。顶部三格 KPI 卡片汇总基准通过率、候选通过率及百分点变化，以及退步与修复用例数量；下方工具栏提供状态筛选胶囊（`All`、`Regressed`、`Fixed`、`Passing`、`Failing`）和对比模式切换（`Word diff`、`Side by side`）。点击 `Run eval` 会按 3 阶段循环推进候选迭代：第 2 轮修复 PII 脱敏退步（`ev-3`），第 3 轮进一步修复严格 JSON 提取失败（`ev-5`），随后按模 3 循环重置。

- **上线前的提示词与护栏回归验证**：确认退款审批阈值、PII 隐私脱敏、Webhook 重试说明等关键用例在版本迭代中没有出现退步。
- **跨版本输出差异审查**：通过 `PASS` / `FAIL` 并排对比或 `AiBlockParts.RenderWordDiffInline` 逐词高亮差异定位具体措辞变化。
- **快速定位退步用例**：通过带计数的筛选胶囊一键聚焦所有 `Regressed` 或 `Failing` 用例。

## 何时不用

- **无标准答案的双模型盲测投票**：请使用 [Model arena](/arc/model-arena)。
- **单条提示词的快速编写与试跑**：请使用 [Prompt studio](/arc/prompt-studio)。
- **每个用例包含大量数值指标列的宽表**：请使用 [Table](/arc/table) 或 [Data grid](/arc/data-grid)。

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

<EvalSuite Class="max-w-6xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new EvalSuite
{
    Class = "max-w-6xl",
}
```

### 结构与对比模式

- **头部栏**：显示对比图标、`"Eval suite"` 标题、副标题以及 `Run eval (#N)` 主按钮；再次运行会递增运行计数与候选版本号（`v2.{3 + runCount}`），并按 `(runCount - 1) % 3` 推进修复阶段（第 2 轮将 `ev-3` 转为 `Fixed`，第 3 轮同时将 `ev-5` 转为 `Fixed`，第 4 轮恢复初始基线集）。
- **KPI 指标条（`grid-cols-1 sm:grid-cols-3`）**：展示 `Baseline pass rate`（`v2.3 production`）、带正负百分点差值的 `Candidate pass rate`，以及 `Regressions` 与已修复数量。
- **筛选与视图栏**：左侧提供五个带计数的状态筛选胶囊，右侧提供 `Word diff` 与 `Side by side` 视图切换。
- **用例列表与详情检查器（`lg:grid-cols-5`）**：左侧列表展示用例标题、截断后的输入和状态徽章（`Passing`、`Fixed`、`Regressed`、`Failing`）；右侧详情展示完整标题、状态徽章、`Prompt input`，以及 `Word diff`（逐词增删高亮）或并排的 `Baseline (v2.3)` / `Candidate (v2.{3 + runCount})` 输出与 `PASS` / `FAIL` 标记。当当前筛选条件下无匹配用例时，列表与检查器均展示空状态提示及 `Show all cases` 重置胶囊。

### 设计令牌

本区块与 `AwAUI.Arc.Blocks.Ai` 引用的语义令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-danger`、`--arc-danger-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-success-subtle`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-warning`

## 动效

- 用例列表项通过 `.arc-ai-card` 在 `160ms var(--ease-arc-standard)` 内过渡悬停与选中态样式。
- 筛选胶囊与视图切换胶囊通过 `.arc-block-pill` 在 `150ms` 内过渡状态，KPI 卡片平滑过渡颜色。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 模式降级为 `120ms` 透明度渐变，**Off** 模式立即生效。

## 无障碍与键盘

- 逐词差异不依赖单一颜色表达：`.arc-ai-diff-del` 同时叠加删除线（`line-through`）与危险底色，`.arc-ai-diff-ins` 同时使用加粗字重与成功底色。
- 所有筛选胶囊与视图切换按钮均使用 `type="button"` 与 `aria-pressed`，每条用例按钮具备 `:focus-visible` 焦点环。
- 内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）在评测轮次完成时播报通知。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `Run eval`、状态筛选胶囊、`Word diff` / `Side by side` 切换按钮与用例列表之间移动焦点。 |
| `Enter` 或 `Space` | 执行新一轮评测、切换状态筛选、切换差异模式或在检查器中打开聚焦的用例。 |

## API 参考

`EvalSuite` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配的 HTML/UI 属性并透传到渲染的根元素。 |

## 相关组件

- [Prompt studio](/arc/prompt-studio)：在运行套件评测前编写和调试单条系统提示词。
- [Model arena](/arc/model-arena)：两个模型的盲测对比与偏好投票。
- [Agent builder](/arc/agent-builder)：在实时测试对话旁配置智能体指令、工具与知识来源。
- [Table](/arc/table)：展示包含多列数值指标的评测结果矩阵。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/EvalSuite.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
