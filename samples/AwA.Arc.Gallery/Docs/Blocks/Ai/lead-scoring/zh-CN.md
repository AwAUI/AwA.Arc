---
title: "线索评分"
summary: "透明可解释的 AI 销售线索评分工作台：支持按阶段筛选与搜索、Hot/Warm/Cold 分数段徽标、批量勾选切换阶段，以及 Fit / Engagement / Intent 三维度拆解面板。"
---

<Demo name="Lead scoring" />

## 何时使用

`LeadScoring` 为销售与增长运营团队提供公开透明的线索排序工作台，而非晦涩的黑盒打分。列表默认按分值降序排列，支持按阶段标签（`All`、`Qualified`、`Nurture`、`Disqualified`）与公司/联系人关键词过滤，支持勾选多行后通过批量操作栏统一切换阶段，并在右侧拆解面板展示 `ICP Fit`、`Product Engagement`、`Buying Intent` 进度条与关键 AI 信号。

- **日常 SDR / AE 线索分拣**：快速锁定 `Hot`（>= 80 分）高意向客户，结合具体信号推进至 `Qualified`。
- **可解释评分复盘**：向团队或管理者清晰展示每条线索在契合度、互动度与购买意向上的具体分值构成。
- **批量阶段流转**：勾选多条线索并利用顶部批量操作栏（**Move to Qualified** / **Move to Nurture**）一次性调整管道阶段。

## 何时不用

- **跨列拖放式管道管理**：请使用 [看板](/arc/kanban-board)。
- **已签约客户的健康度与续约风险评估**：请使用 [客户健康度](/arc/account-health)。
- **需要多列字段检索的完整 CRM 通讯录**：请使用 [CRM 联系人](/arc/crm-contacts) 或 [表格](/arc/table)。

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

<div class="mx-auto max-w-5xl">
    <LeadScoring Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var leadScoring = new LeadScoring
{
    Class = "max-w-5xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("LeadScoring");
```

## 结构与状态

### 内置交互流程与状态

- **顶部栏**：显示柱状图图标、`"Lead scoring"` 标题、副标题以及实时统计合格线索数的 `"<N> qualified"` 成功徽标。
- **阶段筛选与搜索栏**：左侧为带数量统计的 `All`、`Qualified`、`Nurture`、`Disqualified` 阶段胶囊，右侧为支持匹配公司与联系人的 `SearchField`。
- **线索排行列表（`lg:col-span-3`）**：按分值降序展示过滤后的线索，每行包含多选勾选框、公司与联系人信息、当前阶段 `Badge` 以及带分段文字的分数徽标（`Hot`、`Warm`、`Cold`）；勾选至少一行后在列表上方展开批量操作栏。
- **评分拆解面板（`lg:col-span-2`）**：展示当前选中线索的公司与联系人、总分徽标（`<Score>/100 · <Band>`）、三项 `BlockParts.ProgressBar` 维度的分值条、`"Key AI signal"` 关键信号卡片，以及单条阶段按钮（**Qualify**、**Nurture**、**Disqualify**）。

### 组合与外壳属性

`LeadScoring` 使用 `BlockParts.Shell("arc-block-lead-scoring", Class, Rest, ...)` 包裹：`Class` 合并工具类至根容器，`Rest` 透传未匹配属性。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## 动效

- 线索卡片应用 `.arc-ai-card` 的 `160ms` 边框、背景与阴影过渡；阶段胶囊应用 `.arc-block-pill`（`150ms`）；维度进度条使用 `.arc-block-bar`（`320ms` 平滑宽度过渡）。
- 响应 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 切换为 `120ms` 不透明度淡入淡出并取消位移，**Off** 立即更新无动画。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在单条或批量移动线索阶段后播报 `"Moved N lead(s) to ..."`。
- **按压态与非纯色表达**：阶段胶囊设置 `type="button"` 与 `aria-pressed="true|false"`；分值均采用 `tabular-nums` 等宽数字，分数段在语义颜色外均明确附带 `Hot`、`Warm`、`Cold` 文字。
- **键盘导航**：`Tab` 依次移动至阶段胶囊、`SearchField`、批量操作栏按钮（出现时）、每行勾选框以及右侧拆解面板的阶段操作按钮。

## 响应式

- 主体采用 `grid-cols-1 lg:grid-cols-5` 布局：在 `1024px`（`lg`）以下，右侧评分拆解面板自动堆叠至列表下方；在宽屏下恢复 `3:2` 左右分栏。
- 阶段筛选胶囊、批量操作栏与动作按钮组均配置 `flex-wrap`，公司与联系人名称使用 `truncate` 防止小屏溢出。

## API 参考

`LeadScoring` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [通话洞察](/arc/call-insights)：结合情绪时间轴、同步文字记录与行动清单的通话分析工作台。
- [客户健康度](/arc/account-health)：面向签约后客户续约风险与挽回动作的健康度面板。
- [CRM 联系人](/arc/crm-contacts)：完整的多栏 CRM 联系人管理屏幕。
- [看板](/arc/kanban-board)：支持跨阶段拖拽卡片的可视化管道视图。
- [表格](/arc/table)：需要自定义多列排序与单元格渲染时的基础表格组件。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/LeadScoring.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
