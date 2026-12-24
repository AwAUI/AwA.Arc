---
title: "客户标志墙"
summary: "带有品牌色点的客户标志网格：点击任意客户名称即可高亮选中，并在下方原地展开其量化成果指标与证言案例卡片。"
---

<Demo name="Logo field" />

## 何时使用

`LogoField` 将静态的客户标志墙升级为可交互的社会证明区块。网格中的每个客户卡片均包含品牌色点、等距大写字标与所属行业标签；点击任意品牌即可切换选中高亮状态，并实时刷新下方案例卡片中的客户引语、发言人署名、行业 `Badge` 与核心量化成果（`MetricLift`）。

- **客户案例页与产品落地页**：在同一区块中把品牌认知度、量化业务成效与简短证言结合展示。
- **可原地探索的社会证明区**：让访客无需跳转新页面即可按云基础设施、开发工具、金融科技或 AI 等行业查看真实成效。
- **版本发布亮点证明**：用具体的提升数据（如 `-62% build time`、`+34% activation`）替代单纯的标志罗列。

## 何时不用

- **只需单行平滑滚动的标志条且无需案例卡片**：请使用 [Logo marquee](/arc/logo-marquee)。
- **全宽轮播的长段客户评价与星级评分**：请使用 [Studio perspectives](/arc/studio-perspectives)。
- **不带品牌标识的独立核心数据指标**：请使用 [Stats band](/arc/stats-band) 展示 `AnimatedCounter` 与 `Sparkline` 趋势图。
- **未获得展示授权的品牌名称**：内置的 6 家示例公司（`KESTREL`、`NORTHWIND`、`SOLSTICE`、`VERIDIAN`、`HALCYON`、`MERIDIAN`）均为演示数据，上线前请替换为已获授权的 `Customers` 列表。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册 Arc 主题令牌与营销区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<LogoField Heading="Trusted by product-obsessed teams"
           Subheading="Select any customer wordmark to read their verified impact metrics." />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var logoWall = new LogoField
{
    Heading = "Customer impact stories",
    Subheading = "Choose a team to inspect their measured deployment gains.",
    Customers =
    [
        new(
            Id: "veloce",
            Brand: "VELOCE",
            Industry: "Developer Platform",
            MetricLift: "3.4× faster releases",
            Quote: "Standardizing on Arc design tokens eliminated weekly visual regressions across our desktop suite.",
            Author: "Maya Lindholm, VP of Engineering",
            AccentHex: "#3B82F6"),
        new(
            Id: "harbor",
            Brand: "HARBOR",
            Industry: "Logistics",
            MetricLift: "-48% onboarding time",
            Quote: "Composable app blocks let our small frontend team ship enterprise settings in days.",
            Author: "Kenji Sato, Head of Product",
            AccentHex: "#10B981"),
    ],
};
```

### 结构与状态

1. **顶部标题栏**：通过 `BlockParts.HeaderBar` 搭配 `ArcIcons.Trophy` 图标展示 `Heading` 与 `Subheading`。
2. **品牌网格（`grid-cols-2 sm:grid-cols-3`）**：为每个 `CustomerLogoStory` 渲染一个可点击的 `<button type="button">` 磁贴，内含 `AccentHex` 圆形色点、大写字标与行业说明。
   - **默认态**：`border-border bg-surface-raised hover:border-border-strong`。
   - **选中态**：匹配 `_selectedId` 时切换为 `border-accent bg-accent-subtle/25 shadow-resting` 高亮样式。
3. **案例详情卡片**：位于网格下方（`border-accent/40 bg-surface-raised`），左侧展示选中品牌色点、名称、轮廓风格 `Industry` 徽章、带引号的 `Quote` 与 `— Author`，右侧 `"Measured impact"` 卡片以 `tabular-nums` 突出显示 `MetricLift`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## 动效

- 品牌卡片采用 `.arc-mkt-card` 边框悬停过渡，选中卡片与底部案例卡带有柔和阴影反馈。
- 过渡行为遵循全局 `ArcThemeManager.MotionLevel`（**Full**、**Reduced** 或 **Off**）。

## 无障碍与键盘

- 每个品牌磁贴均为原生 `<button type="button">`，设置 `aria-pressed="true" | "false"` 与 `focus-visible:ring-2` 焦点环，键盘用户可通过 `Tab` / `Shift+Tab` 移动焦点并用 `Enter` 或 `Space` 切换选中品牌。
- 选中状态除了边框与浅底色强调外，案例卡片还会完整呈现 `Brand`、`Industry`、`Quote`、`Author` 与 `MetricLift` 文本信息，不依赖单一色彩区分。
- 所有表面与文本色彩均采用 OKLCH 语义令牌，在浅色与深色模式下保持高对比度。
- 如需将该区块纳入页面语义区域，可通过 `Rest` 传入 `aria-label` 或 `aria-labelledby`。

## 响应式

- 品牌网格在窄视口下显示为 2 列（`grid-cols-2`），在 `sm` 及更宽屏幕上扩展为 3 列（`sm:grid-cols-3`）。
- 底部案例卡片在移动端自动垂直堆叠（`flex-col`），在宽屏下转为左右横排（`sm:flex-row sm:items-center`），将 `"Measured impact"` 指标盒停靠在右侧。

## API 参考

`LogoField` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Trusted by product-obsessed teams"` | 显示在区块顶部标题栏的主标题。 |
| `Subheading` | `string` | `"Select any customer wordmark to read their verified impact metrics."` | 显示在主标题下方的副标题说明。 |
| `Customers` | `IReadOnlyList<CustomerLogoStory>?` | `null` | 自定义客户案例集合；为空或 `null` 时回退到内置 6 家示例品牌。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `CustomerLogoStory`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于追踪当前选中品牌与案例卡片的唯一标识符。 |
| `Brand` | `string` | `—` | 显示在网格磁贴与案例卡片头部的大写品牌字标。 |
| `Industry` | `string` | `—` | 显示在字标下方与案例徽章中的所属行业名称。 |
| `MetricLift` | `string` | `—` | 显示在 `"Measured impact"` 面板中的核心量化成果文案。 |
| `Quote` | `string` | `—` | 展示在案例卡片中的客户证言正文。 |
| `Author` | `string` | `—` | 引语下方的发言人署名与职位。 |
| `AccentHex` | `string` | `—` | 应用于品牌指示圆点的 CSS 十六进制颜色值。 |

## 相关组件

- [Logo marquee](/arc/logo-marquee)：带暂停与速度调节的水平连续滚动客户标志条。
- [Studio perspectives](/arc/studio-perspectives)：带星级评分与自动轮播控制的大号客户评价舞台。
- [Stats band](/arc/stats-band)：搭配 `AnimatedCounter` 与 `Sparkline` 趋势线的核心指标展示带。
- [Team showcase](/arc/team-showcase)：用于展示内部团队成员而非外部客户标志的网格区块。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/SocialProof/LogoField.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
