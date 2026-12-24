---
title: "极光首屏"
summary: "位于动态 GradientMesh 极光背景之上的全幅首屏区块，包含标题、行动按钮以及可实时交互分诊的磨砂玻璃工单窗口。"
---

<Demo name="Aurora hero" />

## 何时使用

`AuroraHero` 将氛围感极光背景与可交互的产品分诊预览合二为一，适合作为开发者工具、SaaS 或 AI 工作流落地页的第一屏。四组渐变色彩节点在眉标徽章、主副标题与行动按钮背后缓缓流动，下方的玻璃质感分诊窗口支持单条切换分派、一键自动分派全部工单以及重播队列。

- **以自动化路由为核心卖点的旗舰 SaaS / 开发者工具发布页**：直观演示新进工单如何分类并分配到对应团队。
- **需要氛围光影的深色优先或双主题落地页**：借助 `GradientMesh` 呈现丰富层次，并提供右上角 `"Aurora motion"` 开关实时控制背景动画。
- **可互动的首屏产品演示**：访客可以直接点击每行的 `"Route"` 按钮或 `"Auto-route all"`，立即看到已分派计数更新与无障碍播报。

## 何时不用

- **需要在实时仪表盘、工作流路由和编辑排版三种舞台间切换**：请使用 [首屏区块（Hero section）](/arc/hero-section)。
- **核心目标是收集候补名单邮箱地址**：请使用 [首屏注册（Hero signup）](/arc/hero-signup)，它内置邮箱校验、原地确认提示和头像证明行。
- **同一页面放置多个首屏**：`AuroraHero` 驱动持续动画的 `GradientMesh` 背景，适合作为页面开篇的主首屏。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册一次 Arc 主题令牌与营销区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<AuroraHero Eyebrow="INTRODUCING ARC TRIAGE"
            Headline="Route every issue before your team wakes up"
            Subheadline="Aurora-lit clarity for product engineering: classify, assign, and verify incoming reports in milliseconds." />
```

### 命令式 C# 用法

```csharp
var hero = new AuroraHero
{
    Eyebrow = "AUTONOMOUS TRIAGE · V2",
    Headline = "Every incoming report finds its owning team",
    Subheadline = "Classify, prioritize, and assign production issues in milliseconds.",
    Class = "rounded-surface overflow-hidden",
};
```

## 结构与状态

### 结构组成

1. **极光背景（`ArcGradientMesh`）**：基于 `#0B1120` 底色与青、靛蓝、翠绿、紫罗兰四组 `GradientMeshPoint` 绘制 `GradientMeshMode.Background`（`Grain = 0.08`、`opacity-35`），由 `"Aurora motion"` `Switch` 实时启停动画。
2. **文案与行动区**：顶部显示带状态圆点的强调 `Badge`（`Eyebrow`）与 `"Aurora motion"` 开关，随后是 `Headline`、`Subheadline` 以及 `"Start free trial"`（一键全部分派）和 `"Replay queue"`（重置回仅 `ARC-841` 已分派）按钮。
3. **磨砂玻璃分诊窗口（`arc-mkt-glass`）**：顶部包含 `"Live triage queue"` 标题、实时 `"N / 4 routed"` 计数徽标及 `"Auto-route all"` 按钮；列表展示 4 条 `AuroraTriageItem`（`ARC-841` 至 `ARC-844`），每行附带优先级徽标（`Urgent` 危险色、`High` 警告色、其余次要色）、归属团队徽标与 `"Route"` / `"Routed ✓"` 切换按钮。
4. **实时播报区域（`BlockAnnouncer`）**：在单条分派、批量自动分派或重置队列时向屏幕阅读器播报当前状态。

### 组合与外壳属性

`AuroraHero` 遵循 AwAUI 外壳规范：`Class` 将额外工具类合并至 `BlockParts.Shell`（`arc-block-hero-aurora`），`Rest` 透传未匹配属性。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **极光网格漂移**：`GradientMesh.IsAnimated` 默认开启（`true`），可通过右上角 `"Aurora motion"` `Switch` 随时暂停或恢复背景光带流动。
- **即时状态反馈**：点击单行 `"Route"`、`"Start free trial"` / `"Auto-route all"` 或 `"Replay queue"` 时，列表徽标状态与已分派计数会立即同步更新。

## 无障碍与键盘

- **实时区域播报**：通过 `BlockAnnouncer` 播报每条工单的分派/取消分派结果及队列重置消息。
- **语义清晰的标签与控件**：优先级与团队信息同时包含文字标签与语义配色 `Badge`，所有交互元素均基于 Arc 原生 `Button` 和 `Switch`。
- **高对比度保证**：磨砂玻璃面板与行背景使用 OKLCH 语义令牌，在浅色与深色模式下保持清晰可读。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `"Aurora motion"` 开关、`"Start free trial"`、`"Replay queue"`、`"Auto-route all"` 以及每行的 `"Route"` / `"Routed ✓"` 按钮间移动焦点。 |
| `Enter` / `Space` | 切换 `"Aurora motion"` 开关或触发当前聚焦的操作/分派按钮。 |

## API 参考

`AuroraHero` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Eyebrow` | `string` | `"INTRODUCING ARC TRIAGE"` | 显示在主标题上方强调色徽标中的眉标短语。 |
| `Headline` | `string` | `"Route every issue before your team wakes up"` | 展示在分诊窗口上方的主标题文案。 |
| `Subheadline` | `string` | `"Aurora-lit clarity for product engineering: classify, assign, and verify incoming reports in milliseconds."` | 主标题下方的补充说明文案。 |
| `Class` | `string?` | `null` | 合并到组件外壳的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `AuroraTriageItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 分诊行左侧以等宽字体显示的工单编号（如 `"ARC-841"`）。 |
| `Title` | `string` | `—` | 工单摘要标题文本。 |
| `Team` | `string` | `—` | 负责处理该工单的团队名称，渲染为描边 `Badge`。 |
| `Priority` | `string` | `—` | 优先级标签（`"Urgent"`、`"High"`、`"Medium"` 或 `"Low"`），映射至对应语义色徽标。 |
| `Routed` | `bool` | `false` | 工单是否已分派至目标团队（控制按钮显示 `"Routed ✓"` 或 `"Route"`）。 |

## 相关组件

- [首屏区块（Hero section）](/arc/hero-section)：支持在实时仪表盘、工作流路由与编辑排版三种阶段间切换的 SaaS 首屏。
- [首屏注册（Hero signup）](/arc/hero-signup)：带点阵背景、邮箱候补名单校验与头像社会证明的居中首屏。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Heroes/AuroraHero.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
