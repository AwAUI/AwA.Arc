---
title: "全球办公室地图"
summary: "带实时日光带阴影、脉冲选点光环、城市连接弧线、当地时间换算及详情卡片的全球办公室点阵世界地图。"
---

<Demo name="Offices map" />

## 何时使用

`OfficesMap` 在保留绘制画布（`DrawingSurface`）上呈现点阵世界地图与实时 UTC 日光带，并用二次贝塞尔弧线连接总部与全球分支节点。组件同时支持顶部城市胶囊切换与画布内坐标直接点击命中检测，配合展示地址、团队职能、当地 `HH:mm` 实时时钟、昼夜状态徽章与人数规模的详情卡片；切换选点时会在画布上播放 60 Hz 脉冲光环，且无节点重建与空闲计时器开销。

- **关于我们与招聘主页**：直观展现跨时区分布的工程、设计与运营中心。
- **跨时区“日不落”支持说明**：通过 `"Daylight"`（当地时间 `07:00–19:00`）与 `"Night"` 徽章标明当前处于白昼工作时段的工作室。
- **交互式全球分布展板**：既支持点击画布上的城市坐标点，也可通过顶部胶囊快速切换城市详情。

## 何时不用

- **只有一个办公地址且核心需求是提交联系表单**：请使用 [Contact section](/arc/contact-section)。
- **需要可缩放地图瓦片或行政区划统计填色图**：请使用 [Geo map](/arc/geo-map) 或 [Choropleth explorer](/arc/choropleth-explorer)。
- **需要重点介绍团队成员个人履历而非办公地点**：请使用 [Team showcase](/arc/team-showcase)。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册 Arc 主题令牌与营销区块样式：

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

<OfficesMap MotionLevel="ArcMotionLevel.Full" Class="max-w-5xl" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;
using AwA.Arc.Motion;

var map = new OfficesMap
{
    MotionLevel = ArcMotionLevel.Full,
    Offices =
    [
        new("sf", "San Francisco", "United States", "548 Market St, Suite 41200", "Product & HQ", 64, -7, 0.16f, 0.42f),
        new("ldn", "London", "United Kingdom", "14 Finsbury Square, EC2A", "EMEA Engineering", 42, 1, 0.49f, 0.31f),
        new("tyo", "Tokyo", "Japan", "Shibuya Scramble Square 24F", "Motion & Runtime", 31, 9, 0.85f, 0.41f),
    ],
    OnReady = m => m.SelectOffice("ldn"),
};
```

### 结构与画布交互

1. **顶部标题栏**：展示地球图标、`"Global offices"` 标题、副标题以及描边计数徽章（`"{count} hubs"`）。
2. **城市切换胶囊栏**：为每个 `OfficePin` 生成一个带定位图标、城市名及 `DateTime.UtcNow.AddHours(office.UtcOffsetHours)` 换算后的 `HH:mm` 当地时间的胶囊按钮。
3. **保留画布地图（`640 × 260` `DrawingSurface`）**：
   - 在 `42 × 18` 陆地点阵掩码（`IsLandMask`）上叠加基于当前 UTC 时间的半透明 `--arc-accent` 日光区域带。
   - 从总部（`Offices[0]`）向其余城市绘制二次贝塞尔连接弧线，并高亮与 `ActiveOfficeId` 相连的弧线。
   - 在 `22 px` 半径内执行指针坐标命中检测（`HitTestPin`），悬停显示光晕（`OnMapPointerMove`）、指针移出画布时清除光晕（`OnMapPointerLeave`）、点击切换选中（`OnMapPointerDown`），仅通过 `InvalidatePaint()` 局部重绘。
4. **底部城市详情卡片**：展示 `{City}, {Country}`、`"Daylight"`（`7 <= Hour < 19`）或 `"Night"` 状态徽章、`Address`、`TeamFocus`、等宽数字 `Local time` 以及团队人数 `Headcount`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## 动效

- 在 `ArcMotionLevel.Full` 下切换选中的城市会通过 `Root.Clock.Schedule` 触发一次时长 `0.55 s` 的三次缓出同心脉冲光环，动画结束后立即释放调度器，静止时不保留任何空闲计时器。
- `MotionLevel` 属性可覆盖全局 `ArcThemeManager.MotionLevel`：在 **Reduced** 或 **Off** 模式下，选中城市时直接切换高亮圆点而不启动脉冲动画循环。

## 无障碍与键盘

- **全键盘可达的城市选择器**：地图画布上方为每个办公室提供独立的 `PillButton`（包含城市名称与当地 `HH:mm` 时间），与画布点击选点保持完全一致的功能对等。
- **礼貌实时播报**：无论通过胶囊按钮、画布信标还是调用 `SelectOffice(id)` 切换城市，都会更新 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`），播报 `"Selected {city} studio."`。
- **键盘导航**：使用 `Tab` / `Shift+Tab` 在城市切换胶囊间移动焦点，按 `Enter` 或 `Space` 选中目标城市并更新地图高亮与详情卡。

## API 参考

`OfficesMap` 的公开属性与方法（继承自 `AwAUI.UI.Component`）：

| 属性 / 方法 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Offices` | `IReadOnlyList<OfficePin>?` | `null` | 在地图上绘制的办公室坐标集合；为 `null` 或空时展示旧金山、纽约、伦敦、新加坡与东京五个默认枢纽。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的组件级动效强度覆盖（`Full`、`Reduced` 或 `Off`）；默认读取 `ArcThemeManager.Peek().MotionLevel`。 |
| `OnReady` | `Action<OfficesMap>?` | `null` | 组件挂载完成并就绪后触发一次，可用于调用 `SelectOffice` 等初始化操作。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `ActiveOfficeId` | `string` | `"sf"` | 只读属性，返回当前选中的 `OfficePin.Id`。 |
| `SelectOffice(string id)` | `void` | `—` | 按 `Id` 编程切换选中的办公室，更新 `BlockAnnouncer` 并在完整动效下触发脉冲光环。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 在地图画布上播放 60 Hz 0.55 秒选点脉冲光环，并启用完整控件过渡动效。 |
| `Reduced` | `1` | 关闭扩散脉冲光环计时器，选点高亮立即到位并保留轻量控件淡入淡出。 |
| `Off` | `2` | 禁用所有动画与过渡效果，所有选点变化立即完成。 |

### `OfficePin`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 唯一标识符，用于 `SelectOffice` 调用及 `ActiveOfficeId` 返回值。 |
| `City` | `string` | `—` | 显示在顶部切换胶囊和详情卡片标题中的城市名。 |
| `Country` | `string` | `—` | 详情卡片中紧随城市名显示的国家名称。 |
| `Address` | `string` | `—` | 选中办公室详情卡片中展示的具体街道地址。 |
| `TeamFocus` | `string` | `—` | 该工作室负责的核心团队与业务方向描述。 |
| `Headcount` | `int` | `—` | 详情卡片指标区显示的团队人数。 |
| `UtcOffsetHours` | `int` | `—` | 用于计算当地 `HH:mm` 时间及 `"Daylight"`（`07:00–19:00`）/ `"Night"` 状态的 UTC 整小时偏移量。 |
| `MapX` | `float` | `—` | 画布上的归一化水平坐标（`0.0` 为最左侧，`1.0` 为最右侧）。 |
| `MapY` | `float` | `—` | 画布上的归一化垂直坐标（`0.0` 为最顶部，`1.0` 为最底部）。 |

## 相关组件

- [Contact section](/arc/contact-section)：结合表单校验、支持渠道与工作室营业时间的联系区块。
- [Team showcase](/arc/team-showcase)：带部门筛选与可展开简介的团队成员展示墙。
- [Stats band](/arc/stats-band)：适合配合公司分布图展示核心规模数据的指标横幅。
- [Geo map](/arc/geo-map)：面向数据可视化的地理区域地图组件。
- [Changelog feed](/arc/changelog-feed)：按月分组、可搜索的产品更新日志。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/OfficesMap.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
