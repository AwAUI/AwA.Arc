---
title: "营收地球"
summary: "实时全球支付地图：点阵正射地球上从各个城市飞向总部的大圆支付弧线，下方配有可回放或拖动的 24 小时时间轴，旁边同步显示营收、大区预测与热门城市。"
---

<Demo name="Revenue globe" />

## 何时使用

`RevenueGlobe` 将全天 24 小时的全球支付流呈现为一颗基于 Natural Earth 1:110m 斐波那契陆地点阵的正射三维地球。四层挑高的大圆支付弧线从来源城市飞向总部（默认 `Denver`），并伴随起点发射环与总部到达波纹；右侧面板实时统计当前累计营收、订单数、客单价、各大区（`Americas`、`EMEA`、`APAC`）预测完成度以及前六大热门城市。用户可以拖拽旋转地球并享受释放惯性，点击城市或大区触发大圆球面飞行聚焦，以 `1500×` 倍速回放 24 小时 UTC 流水，或通过 `AddPayment` 实时注入新订单。

- **全球营收总览**：一屏解答“各大区是否达到今日预测目标？”以及“哪些城市贡献了今天的核心交易量？”。
- **发布日与运维大屏展示**：开启 `AutoDrift = true` 或 `AutoPlay = true`，让地球围绕总部轻柔往返偏航 `±43°`，弧线持续飞跃落地。
- **接入实时订单推送**：在宿主收到支付回调时调用 `AddPayment(cityName, amount)`，无需重建 DOM 即可发射新弧线并累加今日总额。
- **时段回溯与复盘**：点击时间轴刻度（`00:00`–`24:00` UTC）或调用 `SetHour(hour)`，随时查看全天任意整点时刻的大区累计数据。

## 何时不用

- **精确到小时或 SKU 的多列财务核对**：地球侧重呈现地理动向；需要精确数值对比或排序请使用 [Data grid](/arc/data-grid) 或 [Line chart](/arc/line-chart)。
- **跨周或跨月长期趋势**：时间轴固定覆盖 24 小时 UTC 周期；展示一周 7×24 节奏请使用 [Activity terrain](/arc/activity-terrain)，展示周期 KPI 请使用 [Metric card](/arc/metric-card)。
- **成百上千个零散小城镇**：地球最适合数十个核心城市节点；节点过多时建议先按城市群归并后再传入 `Cities`。

## 用法

安装 `AwAUI.Arc.Blocks.Analytics`，并在应用启动时注册 Arc 主题令牌与分析区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<RevenueGlobe Title="Live revenue"
              Subtitle="Global payment arcs settling into Denver HQ across 24 UTC hours."
              HeadquartersName="Denver"
              HeadquartersLat="39.74"
              HeadquartersLon="-104.99"
              CurrencySymbol="$"
              AutoDrift="true" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var globe = new RevenueGlobe
{
    Title = "European order stream",
    Subtitle = "Global payment arcs settling into Dublin HQ across 24 UTC hours.",
    HeadquartersName = "Dublin",
    HeadquartersLat = 53.35,
    HeadquartersLon = -6.26,
    CurrencySymbol = "€",
    AutoPlay = true,
    InitialHour = 6.0,
    OnReady = g => g.AddPayment("Tokyo", 640),
};
```

### 示例

#### 播放与全天回放

开启 `AutoPlay="true"` 并指定较早的 `InitialHour`，即可以 `1500×` 倍速播放 24 小时 UTC 支付流，持续生成飞行弧线、到达光环并实时推高大区预测条。

<Demo name="Playback & replay" />

#### 选中与大区聚焦

设置 `InitialSelectedRegion="EMEA"`（或点击大区卡片/城市行），镜头沿大圆航线飞向该区域加权中心，暗化其他区域并为前三名城市点亮光环标签。

<Demo name="Selection & region focus" />

#### 实时订单注入

通过 `OnReady` 获取实例并调用 `AddPayment(city, amount)`，即可模拟实时订单流，向总部发射发光支付弧线并刷新今日汇总。

<Demo name="Live feed" />

#### 减弱动效

设置 `MotionLevel="ArcMotionLevel.Reduced"` 后，环境漂移、回放按钮与飞行弧头均会停用或隐藏，改为呈现沉稳的静态完整弧线，同时保留大区筛选与时间刻度跳转功能。

<Demo name="Reduced motion" />

#### 窄容器适配

开启 `CompactLayout="true"` 会将地球舞台高度调整为 `300px`，并将 `264px` 宽的统计面板堆叠到地球与时间轴下方。

<Demo name="Narrow container" />

### 结构与状态

1. **头部标题区**：在顶部呈现 `Title` 与 `Subtitle`。
2. **地球舞台（`DrawingSurface`）**：绘制基于斐波那契采样点的正射地球、按日交易量缩放的城市标记、总部信标、四层挑高大圆弧线、城市悬停提示卡以及起点/落点光环。
3. **24 小时 UTC 时间轴**：包含 `▶ Replay` / `⏸ Pause` 按钮（仅在完整动效 `ArcMotionLevel.Full` 下提供）、带状态圆点的 `HH:mm UTC` 实时时钟、`00:00` 至 `24:00` 快捷刻度按钮以及通过细粒度 `BindStyle` 刷新的进度条（回放时零树重建）。
4. **统计与明细面板**：展示当前范围总营收（`Today's revenue` 或 `{Region} revenue`）、订单数与平均客单价、可点击过滤的大区预测卡（`Americas`、`EMEA`、`APAC`）以及前 6 大热门城市列表（悬停城市行会联动高亮地球上的城市光环）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`

## 动效

- **空闲漂移与 24 小时回放**：启用 `AutoDrift = true` 时，地球以 `4°/s` 在总部两侧 `±43°` 范围内往返漂移并持续发射环境弧线；启用 `AutoPlay = true` 或调用 `TogglePlayback()` 时，UTC 时钟以 `1500×` 倍速回放全天（约 57.6 秒完成 24 小时）。
- **拖拽惯性与俯仰橡皮筋**：拖拽旋转在松手后保留 `×0.987` 逐帧惯性滑行；垂直俯仰在 `±65°` 内具备橡皮筋阻尼，并平滑回正至 `22°` 默认倾角。
- **大圆飞行与弧线脉冲**：选中城市或大区时执行球面线性插值（Slerp）大圆飞行；弧线发射时在来源城市展开脉冲环，触达总部时触发落点波纹。
- **减弱与关闭模式**：遵循 `MotionLevel` 与 `ArcThemeManager.MotionLevel`。在 **Reduced** 或 **Off** 模式下停止漂移、自动回放与弧头动画，仅展示静态完整弧线并即时完成视角切换。

## 无障碍与键盘

- `DrawingSurface` 舞台支持键盘聚焦（`tabindex="0"`），每个大区预测卡、热门城市行、`"All regions"` 清除按钮、`▶ Replay` / `⏸ Pause` 按钮及时间轴刻度按钮均为标准 `<button type="button">`。
- 城市选中、大区筛选、播放切换与时间点跳转都会通过内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）播报清晰的状态文本。
- 侧栏热门城市行悬停联动地球标记，同时以数字文本明确给出当日金额、预测百分比、订单总数与客单价，不依赖单一颜色传达信息。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 对地球施加水平方向旋转冲量，使其向东或向西滑行转动。 |
| `ArrowUp` / `ArrowDown` | 对地球施加垂直俯仰冲量，松开后自动弹回默认倾角。 |
| `Space` | 切换 24 小时 UTC 支付流的回放与暂停（`TogglePlayback`）。 |
| `Escape` | 清除当前选中的城市，或将激活的大区筛选重置为 `"All"`。 |
| `Tab` / `Enter` | 在时间轴按钮、大区卡片与热门城市行间移动焦点并确认激活。 |

## API 参考

`RevenueGlobe` 的公开属性与方法（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Live revenue"` | 显示在地球与明细面板上方的主标题。 |
| `Subtitle` | `string` | `"Global payment arcs settling into Denver HQ across 24 UTC hours."` | 显示在主标题下方的说明文本。 |
| `HeadquartersName` | `string` | `"Denver"` | 地球上总部目标标记旁显示的城市名称。 |
| `HeadquartersLat` | `double` | `39.74` | 所有支付弧线汇聚的总部纬度（`-90` 至 `90`）。 |
| `HeadquartersLon` | `double` | `-104.99` | 所有支付弧线汇聚的总部经度（`-180` 至 `180`）。 |
| `CurrencySymbol` | `string` | `"$"` | 格式化总营收、预测、客单价和城市金额时使用的货币前缀。 |
| `Cities` | `IReadOnlyList<RevenueCityFlow>` | `DefaultCities (41)` | 包含经纬度、所属大区（`Americas`、`EMEA`、`APAC`）与日交易额的城市数据集。 |
| `AutoDrift` | `bool` | `false` | 是否开启空闲 `±43°` 往返偏航漂移（`4°/s`）与环境支付弧线。 |
| `AutoPlay` | `bool` | `false` | 是否在挂载时自动开始 24 小时 UTC 时间轴回放。 |
| `CompactLayout` | `bool` | `false` | 开启紧凑模式：将地球高度缩为 `300px` 并垂直堆叠统计面板。 |
| `InitialSelectedCity` | `string?` | `null` | 可选的挂载时立即聚焦的城市名称。 |
| `InitialSelectedRegion` | `string?` | `null` | 可选的挂载时立即聚焦的大区（`"Americas"`、`"EMEA"`、`"APAC"`）。 |
| `InitialHour` | `double` | `14.5` | 挂载时用于计算累计营收的初始 UTC 小时（`0.0`–`24.0`）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 为当前组件实例覆盖全局 `ArcThemeManager.MotionLevel`。 |
| `OnReady` | `Action<RevenueGlobe>?` | `null` | 挂载就绪回调，便于宿主获取实例并调用 `AddPayment` 等方法。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `ActiveRegion` | `string` | `"All"` | 只读属性，返回当前大区筛选值（`"All"`、`"Americas"`、`"EMEA"` 或 `"APAC"`）。 |
| `ActiveCity` | `string?` | `null` | 只读属性，返回当前选中的城市名称，未选中时为 `null`。 |
| `ActiveHour` | `int` | `14` | 只读属性，返回当前时间轴向下取整的 UTC 小时（`0`–`24`）。 |
| `IsPlaying` | `bool` | `false` | 只读属性，指示当前是否正在进行 24 小时回放。 |

### 命令式方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| `SelectCity` | `void SelectCity(string? cityName)` | 选中（或再次调用取消选中）指定城市，沿大圆飞入并发射一次脉冲弧线。 |
| `SelectRegion` | `void SelectRegion(string region)` | 筛选 `"All"`、`"Americas"`、`"EMEA"` 或 `"APAC"`，并飞向其营收加权质心。 |
| `TogglePlayback` | `void TogglePlayback()` | 在 `ArcMotionLevel.Full` 下启动或暂停 24 小时 UTC 支付流回放。 |
| `SetHour` | `void SetHour(int hour)` | 暂停回放并将 UTC 时间轴直接跳转至 `hour`（`0`–`24`）。 |
| `AddPayment` | `void AddPayment(string cityName, double amount)` | 从 `cityName` 向总部发射一束实时支付弧线，并递增实时营收与订单计数。 |

## 配套类型

### `RevenueCityFlow`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `City` | `string` | `—` | 显示在地球节点、悬停提示与热门城市列表中的城市名称。 |
| `Region` | `string` | `—` | 所属大区标识（`"Americas"`、`"EMEA"` 或 `"APAC"`），用于过滤与预测汇总。 |
| `LatDeg` | `double` | `—` | 城市十进制度数纬度。 |
| `LonDeg` | `double` | `—` | 城市十进制度数经度。 |
| `DayUsd` | `double` | `—` | 该城市全天交易总额，随 UTC 时钟按比例折算当前累计值。 |
| `SharePct` | `double` | `—` | 该城市占全球日交易总额的百分比份额。 |

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整地球漂移、四层飞行支付弧线、到达光环、惯性旋转与球面飞行。 |
| `Reduced` | `1` | 减弱动效：停止漂移、自动回放与飞行弧头，改用静止完整弧线。 |
| `Off` | `2` | 关闭动效：所有地球旋转、选中与时间刻度切换立即完成。 |

## 相关组件

- [Activity terrain](/arc/activity-terrain)：一周 7×24 小时三维活动地形图与俯视热力图。
- [Customer galaxy](/arc/customer-galaxy)：按 MRR 缩放、按健康度着色的 2,400 客户星系浏览器。
- [Semantic zoom](/arc/semantic-zoom)：支持 1×–53× 连续缩放的组织架构地图与任务清单。
- [Layout morph](/arc/layout-morph)：同一组卡片在网格、瀑布流、列表、扇形堆叠、三维轮播与螺旋间切换。
- [Exploded view](/arc/exploded-view)：可逐层展开的三维屏幕结构展示区块。
- [Metric card](/arc/metric-card)：带环比徽章与趋势上下文的单指标卡片。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/RevenueGlobe.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
