---
title: "首屏区块"
summary: "位于动态 GradientMesh 网格渐变之上的 SaaS 首屏区块，内置实时仪表盘、工作流路由图与编辑风渐变三种舞台切换。"
---

<Demo name="Hero section" />

## 何时使用

首屏位于落地页第一屏，在极短时间内传达产品定位并呈现真实产品形态。`HeroSection` 将可定制的 `Headline` 和 `Subheadline` 置于动态 `GradientMesh` 背景之上，并在顶栏内置三种 `HeroSectionVariant` 舞台切换——`LiveDashboard`、`WorkflowRouter` 与 `EditorialMesh`，让访客无需跳转即可直观浏览产品亮点。

- **以界面和数据指标为核心卖点的平台产品**：`HeroSectionVariant.LiveDashboard` 展示活跃会话、转化率与 p95 延迟三个 KPI 磁贴及实时吞吐量 `Sparkline` 迷你折线图。
- **自动化或事件编排工具**：`HeroSectionVariant.WorkflowRouter` 渲染 4 步 `"Event Router Pipeline · order.paid"` 流程图（`Webhook Ingest`、`Schema Validate`、`Enrich Customer`、`Route & Notify`），点击节点或按下 `"Step event"` 即可推进 `Done` / `Active` / `Queued` 状态。
- **版本发布或编辑风品牌页面**：`HeroSectionVariant.EditorialMesh` 将刊期声明（`"EDITION 04 · 2026"`）与核心能力指标（`145+` 区块、`38 ms` NativeAOT 启动）并排呈现。

## 何时不用

- **带自动分诊工单队列的极光首屏**：请使用 [极光首屏（Aurora hero）](/arc/hero-aurora)，它提供 `"Aurora motion"` 开关和可逐行分派的磨砂玻璃工单窗口。
- **专注收集候补名单邮箱的首屏**：请使用 [首屏注册（Hero signup）](/arc/hero-signup)，内置邮箱校验、原地确认提示和头像证明行。
- **落地页底部的转化收尾**：请使用 [行动号召区块（CTA section）](/arc/cta-section)；首屏用于开篇，CTA 用于收尾。
- **应用工作区内部的页面标题栏**：请使用 [页头（Page header）](/arc/page-header)。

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

<HeroSection Headline="The interface engine for ambitious software"
             Subheadline="Compose desktop-grade dashboards, automated workflows, and editorial launches from one shared C# token system." />
```

### 命令式 C# 用法

```csharp
var hero = new HeroSection
{
    Headline = "Ship native-speed interfaces from one C# codebase",
    Subheadline = "Compose dashboards, event pipelines, and editorial launches with shared OKLCH design tokens.",
    Class = "rounded-surface overflow-hidden",
};
```

## 结构与状态

### 结构组成

1. **顶部切换栏（`BlockParts.HeaderBar`）**：展示 `"Hero section"` 标题与胶囊切换按钮（`"Live Dashboard"`、`"Workflow Router"`、`"Editorial Mesh"`），实时切换 `HeroSectionVariant`。
2. **网格渐变背景（`ArcGradientMesh`）**：基于 `#111827` 底色及蓝、玫红、琥珀色节点绘制动画 `GradientMeshMode.Background`（`Grain = 0.06`、`opacity-25`）。
3. **主文案与行动按钮**：渲染带状态圆点的 `"AwA.Arc Platform"` 徽标、`Headline`、`Subheadline`，以及 `"Get started free"` 和 `"Read documentation"` 按钮。
4. **玻璃质感展示舞台（`arc-mkt-glass`）**：
   - `LiveDashboard`：3 个 KPI 指标卡与带面积填充的 `Sparkline` 实时吞吐量折线图。
   - `WorkflowRouter`：`"Event Router Pipeline · order.paid"` 管道，含 `"Step event"` 按钮和 4 张可点击步骤卡片（`01`–`04`），随进度切换 `Done`、`Active` 和 `Queued` 徽标。
   - `EditorialMesh`：展示编辑版大标题及组件数量与启动耗时磁贴。

### 组合与外壳属性

`HeroSection` 支持 AwAUI 通用钩子：`Class` 将额外工具类合并至 `BlockParts.Shell`（`arc-block-hero-section`），`Rest` 透传未匹配属性。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **背景网格漂移**：`ArcGradientMesh` 默认以 `IsAnimated = true` 持续缓慢流动，为前景玻璃舞台提供柔和光感。
- **舞台状态切换**：在 `Live Dashboard`、`Workflow Router` 与 `Editorial Mesh` 之间切换或步进工作流节点时，边框色、背景色与状态徽标会即时平滑响应。

## 无障碍与键盘

- **按钮与状态语义**：顶部切换胶囊、行动按钮和 `"Step event"` 均使用标准 `Button` / `BlockParts.PillButton`；工作流节点卡片通过明确文本徽标（`Active`、`Done`、`Queued`）传达状态，不单独依赖颜色区分。
- **深浅色对比度**：磨砂玻璃面板内文本采用 OKLCH `--arc-foreground` 与 `--arc-secondary` 令牌，在浅色与深色外观下均保持高可读性。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在顶栏舞台切换按钮、首屏主次行动按钮以及 `WorkflowRouter` 模式下的 `"Step event"` 按钮之间移动焦点。 |
| `Enter` / `Space` | 切换展示舞台、触发行动按钮或步进当前工作流节点。 |

## API 参考

`HeroSection` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Headline` | `string` | `"The interface engine for ambitious software"` | 展示在交互舞台上方的主标题文案。 |
| `Subheadline` | `string` | `"Compose desktop-grade dashboards, automated workflows, and editorial launches from one shared C# token system."` | 主标题下方的补充说明文案。 |
| `Class` | `string?` | `null` | 合并到组件外壳的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `HeroSectionVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `LiveDashboard` | `0` | 展示 3 个 KPI 指标卡与实时吞吐量 `Sparkline` 的玻璃舞台。 |
| `WorkflowRouter` | `1` | 可点击步进的 4 节点 `"Event Router Pipeline · order.paid"` 流程图。 |
| `EditorialMesh` | `2` | 搭配组件数量与 NativeAOT 启动性能磁贴的编辑风声明舞台。 |

## 相关组件

- [极光首屏（Aurora hero）](/arc/hero-aurora)：带动态极光背景与可交互分诊工单窗口的全幅首屏。
- [首屏注册（Hero signup）](/arc/hero-signup)：带点阵背景、邮箱候补名单校验与头像社会证明的居中首屏。
- [行动号召区块（CTA section）](/arc/cta-section)：用于页面收尾的居中、分栏或可关闭横幅行动号召。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Heroes/HeroSection.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
