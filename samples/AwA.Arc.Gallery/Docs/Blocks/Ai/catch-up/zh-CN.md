---
title: "动态回顾"
summary: "“你离开期间”的工作区 AI 摘要卡片：顶部展示全局概览与一键全部已读按钮，支持按 Highlights、Mentions 与 Decisions 分组筛选，并可逐条切换已读状态。"
---

<Demo name="Catch up" />

## 何时使用

`CatchUp` 专为汇总用户暂离期间错过的工作区动态而设计。它顶部提供跨频道提炼的高管概览横幅与 **Mark all read** 一键清空按钮，中部支持按 `All`、`Highlights`、`Mentions` 与 `Decisions` 分组及数量筛选，下方每条摘要卡片均附带作者 `Avatar`、来源频道、相对时间、分类徽标与单条已读切换按钮。

- **离开工作区后的首屏摘要**：在周末、休假或跨时区回归后，一眼看清待拍板的决定和 `@you` 提及事项。
- **每日异步站会简报**：将重要进展、待确认风险与已定结论收拢在同一信息流中。
- **高效分拣清理**：通过分组胶囊直达 `Mentions` 或 `Decisions`，逐条标记已读或一键归档全部条目。

## 何时不用

- **持续推送的实时通知中心**：请使用 [通知中心](/arc/notification-center) 或 [动态通知中心](/arc/activity-notification-center)。
- **需要按时间完整保留每条原始事件的审计日志**：请使用 [时间轴](/arc/timeline) 或 [动态信息流](/arc/activity-feed)。
- **单条瞬时状态反馈**：请使用 [轻提示](/arc/toast) 或 [警告框](/arc/alert)。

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
    <CatchUp Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var catchUp = new CatchUp
{
    Class = "max-w-3xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("CatchUp");
```

## 结构与状态

### 内置交互流程与状态

- **顶部栏**：显示收件箱图标、`"Catch up"` 标题、总结范围副标题（`"While you were away (last 4 hours) · Synthesized from 38 messages across 5 channels."`），以及随未读数动态禁用并切换为 **"All caught up"** 的 **Mark all read** 按钮。
- **高管概览横幅**：搭配星标图标在浅色强调面板中浓缩展示核心变化。
- **分组筛选胶囊**：通过 `BlockParts.PillButton` 提供 `All`、`Highlights`、`Mentions` 与 `Decisions` 四个分组及各自计数。
- **摘要条目卡片**：展示由 `BlockParts.InitialsOf` 生成首字母的 `Avatar`、作者姓名、等宽频道名、相对时间、分类 `Badge`（Decisions 为 `Success`，Mentions 为 `Warning`，Highlights 为 `Secondary`）以及 **Mark read** / **Read** 切换按钮；已读条目会降低不透明度并切换为柔和底色以示区分。

### 组合与外壳属性

`CatchUp` 使用 `BlockParts.Shell("arc-block-catch-up", Class, Rest, ...)` 包裹：`Class` 合并工具类至根容器，`Rest` 透传未匹配属性。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## 动效

- 摘要卡片应用 `.arc-ai-card` 的 `160ms` 边框、背景与阴影过渡；筛选胶囊应用 `.arc-block-pill`（`150ms`）。
- 响应 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 切换为 `120ms` 不透明度淡入淡出，**Off** 立即更新无动画。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在切换单条已读状态或执行全部标为已读时播报反馈。
- **按压态与禁用态**：筛选胶囊设置 `type="button"` 与 `aria-pressed="true|false"`；未读数为 0 时自动禁用 **Mark all read** 按钮；装饰性图标均标记 `aria-hidden="true"`。
- **键盘导航**：`Tab` 依次移动至 **Mark all read**、分组筛选胶囊及各条目右侧的已读切换按钮。

## 响应式

- 顶部栏按钮、分组筛选条及条目元数据行（作者、频道、时间、分组徽标）均配置 `flex-wrap` 与 `min-w-0`，在窄栏与移动端下自然折行。

## API 参考

`CatchUp` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [通知中心](/arc/notification-center)：实时推送的工作区通知抽屉与收件箱面板。
- [AI 洞察卡片](/arc/ai-insight-card)：用于解释单个业务指标波动原因及建议行动的卡片。
- [时间轴](/arc/timeline)：按时间顺序记录完整历史事件的列表视图。
- [动态信息流](/arc/activity-feed)：不含 AI 汇总的实时工作区动态列表。
- [评论线程](/arc/comment-thread)：针对单条决定或需求展开的嵌套讨论串。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/CatchUp.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
