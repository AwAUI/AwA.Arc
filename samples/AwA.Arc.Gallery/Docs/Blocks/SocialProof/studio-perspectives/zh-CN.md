---
title: "客户评价舞台"
summary: "一次聚焦展示一条大号客户证言、星级评分、发言人头像与所在公司的评价轮播舞台，配备每 5 秒自动切换、暂停开关、前后翻页箭头与可点击进度指示条。"
---

<Demo name="Studio perspectives" />

## 何时使用

`StudioPerspectives` 是一个专注于视觉冲击力的编辑风评价舞台：每次仅以大号字号呈现一条核心客户引言，搭配只读 `Rating` 星级评分、发言人 `Avatar` 头像、姓名、职位及公司署名。顶部工具栏提供 `Pause` / `Play` 自动轮播开关（激活时每 5 秒切换一条）与上一条/下一条翻页按钮，底部的可点击进度条指示器支持直接跳转至任意评价并触发礼貌式屏幕阅读器播报。

- **营销落地页社会证明**：在产品特性介绍与定价方案之间突出展示有分量的客户评价。
- **企业级案例页**：结合星级与高管署名轮流展示客户反馈，避免多卡片墙带来的视觉分散。
- **版本发布与活动页**：集中展示早期采用者与设计合作伙伴的真实评价。

## 何时不用

- **需要同屏浏览大量短评的评价墙**：请使用基于 [Card](/arc/card) 构建的多列卡片网格。
- **以品牌标志为入口的案例展示**：请使用 [Logo field](/arc/logo-field)。
- **展示自己团队成员的简介**：请使用 [Team showcase](/arc/team-showcase)。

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

<StudioPerspectives />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var perspectives = new StudioPerspectives
{
    Quotes =
    [
        new(
            Quote: "Standardizing our multi-platform studio on AwA.Arc cut cold startup time and kept dark mode effortless.",
            Author: "Amara Lindqvist",
            Role: "Creative Director",
            Company: "Fieldnote Studio",
            RatingStars: 5),
        new(
            Quote: "Every interactive block shipped with keyboard navigation and semantic tokens ready for production.",
            Author: "Diego Ferraz",
            Role: "Lead Engineer",
            Company: "Harbor and Pine",
            RatingStars: 5),
    ],
};
```

### 结构与状态

1. **顶部标题栏**：通过 `BlockParts.HeaderBar` 显示 `ArcIcons.Quote` 图标、`"Studio perspectives"` 与副标题 `"Voices from teams shipping with AwA.Arc"`，右侧提供 `Pause` / `Play` 按钮及上一条（`ArcIcons.ChevronLeft`）、下一条（`ArcIcons.ChevronRight`）控制按钮。
2. **舞台顶部元信息**：左侧为大号淡强调色引号图标（`ArcIcons.Quote`），右侧为显示 `RatingStars` 的只读 `Rating`（`ControlSize.Small`）。
3. **引言正文区**：以大号半粗体排版（`text-xl sm:text-2xl`）展示当前 `Quote` 文本。
4. **署名与指示器页脚**：左侧展示发言人 `Avatar`（`ControlSize.Medium`）、粗体 `Author` 姓名和 `"{Role} · {Company}"`；右侧排列可点击的进度胶囊按钮（激活项呈 `w-10 bg-accent`，其余呈 `w-5 bg-border-strong`）。
5. **无障碍播报器**：内置 `BlockAnnouncer`，在用户手动切换评价时播报 `"Showing testimonial X of Y"` 或 `"Testimonial X of Y"`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## 动效

- **5 秒自动轮播计时器**：当 `Play` 处于激活状态（`_autoPlay = true`）时，通过 `Root.Clock.Schedule` 每 5 秒切换下一条评价，并在组件卸载时自动清理定时器（`StopTimer`）。
- **指示条宽度过渡**：当前进度条胶囊通过 `transition-all` 在 `w-5` 与 `w-10` 之间平滑伸缩。
- 可随时点击顶部 `Pause` 按钮暂停自动切换，交互按钮遵循 `ArcThemeManager.MotionLevel`（**Full**、**Reduced** 或 **Off**）。

## 无障碍与键盘

- **指示器语义标签**：每个进度胶囊按钮均设置 `type="button"` 与 `aria-label="Testimonial N"`，方便读屏器识别评价序号。
- **礼貌式实时播报**：点击进度胶囊或上一条/下一条按钮会更新 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）；自动计时切换不会触发播报，避免打断用户阅读。
- **键盘访问**：通过 `Tab` 可依次聚焦 `Pause` / `Play`、上一条、下一条及各个进度胶囊按钮，按 `Enter` 或 `Space` 激活对应操作。

## 响应式

- 引言字号在小屏为 `text-xl`，在 `sm` 及更宽屏幕下放大至 `text-2xl`，舞台内边距从 `p-6` 适配为 `sm:p-8`。
- 底部发言人署名区域与进度胶囊组在窄宽度下支持自动换行（`flex-wrap`）。

## API 参考

`StudioPerspectives` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Quotes` | `IReadOnlyList<StudioTestimonial>?` | `null` | 在舞台上轮播的客户证言集合；为空或 `null` 时使用内置 3 条示例证言。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `StudioTestimonial`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Quote` | `string` | `—` | 在舞台中央大号展示的客户证言正文。 |
| `Author` | `string` | `—` | 发言人姓名（同时用于生成 `Avatar` 首字母头像）。 |
| `Role` | `string` | `—` | 与 `Company` 一同显示在姓名下方的职位头衔。 |
| `Company` | `string` | `—` | 发言人所在组织名称，格式化为 `"{Role} · {Company}"`。 |
| `RatingStars` | `int` | `5` | 传给只读 `Rating` 组件的星级评分（`1`–`5`）。 |

## 相关组件

- [Logo marquee](/arc/logo-marquee)：带暂停与速度控制的水平连续滚动客户标志带。
- [Logo field](/arc/logo-field)：可点击展开案例卡片的客户标志墙。
- [Stats band](/arc/stats-band)：搭配 `AnimatedCounter` 与 `Sparkline` 趋势线的核心指标展示带。
- [Team showcase](/arc/team-showcase)：用于展示内部团队成员的目录网格。
- [Carousel](/arc/carousel)：用于任意图文内容的通用轮播组件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/SocialProof/StudioPerspectives.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
