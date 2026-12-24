---
title: "滚动标志带"
summary: "一行安静、无缝连续水平滚动的客户或合作伙伴字标条，内置暂停按钮、三档速度切换、悬停静止与边缘渐隐遮罩。"
---

<Demo name="Logo marquee" />

## 何时使用

`LogoMarquee` 以轻量水平跑马灯形式展示客户或生态合作伙伴名称，通过零组件重建的 `translate3d` 样式更新实现 60Hz+ 流畅循环滚动。区块内置 `Pause` / `Play` 开关、`Slow` / `Normal` / `Fast` 三档速度胶囊（`32`、`60`、`108 px/s`）、鼠标悬停自动暂停以及左右渐变淡出遮罩，避免边缘硬裁切。

- **落地页首屏信任背书**：在 Hero 区块下方安静陈列一排客户或集成商名称。
- **页脚或中段社会证明**：用轻量胶囊标签与微光图标传递品牌规模感，同时不占用过多纵向空间。
- **生态与合作伙伴展示**：呈现支持的运行时、云厂商或设计合作伙伴名单。

## 何时不用

- **点击标志需要展开案例与引用证言**：请使用 [Logo field](/arc/logo-field)。
- **需要附带简介与连接操作按钮的集成目录**：请使用 [Integrations](/arc/integrations)。
- **需要访客手动翻页浏览的卡片轮播**：请使用 [Carousel](/arc/carousel)。
- **未获授权展示的品牌名称**：内置的 8 个默认字标（`KESTREL`、`NORTHWIND`、`SOLSTICE`、`VERIDIAN`、`HALCYON`、`MERIDIAN`、`HYPERION`、`VANGUARD`）均为示例数据，上线前请替换为自己的 `Logos` 列表。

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

<LogoMarquee Eyebrow="Powering modern engineering teams worldwide" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var marquee = new LogoMarquee
{
    Eyebrow = "Adopted across cloud and desktop engineering teams",
    Logos = ["ACME CLOUD", "ORBITAL", "MERIDIAN", "STRATA", "FIELDNOTE", "HARBOR"],
};
```

### 结构与状态

1. **顶部标题栏**：左侧使用 `ArcIcons.Globe` 显示 `"Customer marquee"` 与 `Eyebrow`，右侧排列 `Pause` / `Play` 按钮及 `Slow`、`Normal`、`Fast` 速度选择胶囊。
2. **滚动视口**：在 `overflow-hidden` 容器内并排放置两组完全一致的轨道（`half-a` 与 `half-b`），并在左右两侧叠加 `w-10` 表面色渐变遮罩（`from-surface to-transparent`）。
3. **字标胶囊**：每个名称渲染为圆角胶囊（`rounded-pill border border-border-subtle bg-surface-raised px-4 py-2`），带有 `ArcIcons.Sparkles` 图标与大写追踪字标。
4. **悬停与暂停状态**：指针进入视口时设置 `_hovered = true` 原地冻结滚动便于阅读；点击 `Pause` 则直接停止帧调度器直至再次点击 `Play`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## 动效

- **无重建 60Hz `translate3d` 循环**：在 `ArcMotionLevel.Full` 下，通过 `Root.Clock.Schedule` 按真实帧时间差分别以 `32 px/s`（`Slow`）、`60 px/s`（`Normal`）或 `108 px/s`（`Fast`）推进 `_offsetPx`，按首组实测宽度取模无缝循环，并直接调用 `SetStyleOverride` 更新样式，期间零 `Build()` 重建。
- **悬停即停**：指针进入视口立即暂停位移，离开后从当前位置平滑继续，不会跳变。
- **减弱与关闭模式**：遵循 `ArcThemeManager.MotionLevel`。处于 **Reduced** 或 **Off** 模式时自动停止定时器，保持静态展示。

## 无障碍与键盘

- **对读屏器隐藏重复轨道**：用于无缝衔接的第二组镜像轨道（`half-b`）设置了 `aria-hidden="true"`，避免辅助技术重复朗读两遍品牌列表。
- **键盘可控按钮**：`Pause` / `Play` 以及 `Slow`、`Normal`、`Fast` 按钮均为标准可聚焦按钮，可通过 `Tab` 到达并用 `Enter` 或 `Space` 激活。
- 如将标志带用作独立区域地标，建议通过 `Rest` 补充描述性 `aria-label`。

## 响应式

- 窄容器下顶部标题栏中的播放与速度控件会自动换行（`flex-wrap`），避免挤压截断。
- 左右 `w-10` 渐变遮罩可在任意宽度下柔和过渡边缘胶囊，不会引起水平滚动条溢出。

## API 参考

`LogoMarquee` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Eyebrow` | `string` | `"Powering modern engineering teams worldwide"` | 显示在标题栏 `"Customer marquee"` 下方的引导说明文本。 |
| `Logos` | `IReadOnlyList<string>?` | `null` | 跑马灯轨道中展示的品牌字标字符串集合；为空或 `null` 时回退到 8 个内置示例品牌。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [Logo field](/arc/logo-field)：可点击品牌并原地展开案例详情卡片的客户标志网格。
- [Studio perspectives](/arc/studio-perspectives)：带星级评分与自动轮播控制的大号客户评价舞台。
- [Stats band](/arc/stats-band)：搭配 `AnimatedCounter` 与 `Sparkline` 趋势线的核心数据指标带。
- [Integrations](/arc/integrations)：附带功能说明与连接操作按钮的集成目录卡片。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/SocialProof/LogoMarquee.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
