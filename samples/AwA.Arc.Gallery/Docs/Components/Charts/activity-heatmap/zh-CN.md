---
title: "活动热力图"
summary: "GitHub 风格的 7 行日历贡献矩阵，支持 5 级强度色阶、图例筛选与日期选择。"
---

<Demo name="Contributions" />

## 何时使用

`ActivityHeatmap` 以每天一个方块、每周一列的形式展示活动计数在日历周期内的分布。它重点回答节奏与连续性问题：团队是否每周都在持续交付、低谷期持续了多久，以及一周中哪几天最为繁忙。

- **开发者控制台中的部署与发布频率**：平台团队按天查看最近一个季度或一整年的生产环境部署。连续记录与空档期是关注核心，零部署的日子以浅底色清晰呈现，而不会误读为数据缺失。
- **SaaS 管理后台中的参与度趋势**：展示工作区每日的活跃用户数或完成引导的步骤数，配合 `Actions` 放入年份切换按钮，方便对比不同周期的增长节奏。
- **个人资料页中的运动、学习或阅读打卡**：每天对应一个小方块，连续打卡记录一目了然；底部的 5 级图例无需额外图表即可解释强弱分级。
- **运维工具中的工单或告警量监控**：按天统计一个季度的新增工单数，繁忙周一眼可辨，点击某一天即可通过 `OnDateSelected` 联动查看当天工单明细。
- **合规与审计工具中的操作记录**：按天展示登录或审批次数，审计人员可选中特定日期、在滑动提示气泡中读取数值并下钻查看详情。

## 何时不用

- **精确比较不同天或不同周期的数值**：请使用[柱状图](/arc/bar-chart)，同一基线上的柱长更适合精确对比数量。
- **由用户挑选或输入日期**：若场景是选择预订日、截止日或时间范围，请使用[日历](/arc/calendar)或[日期选择器](/arc/date-picker)。
- **展示连续数值随时间的走势**：需要精确曲线形态或多系列对比时请使用[折线图](/arc/line-chart)；长历史需要缩放浏览时请使用[刷选图表](/arc/brush-chart)。
- **紧邻单个 KPI 数字的紧凑趋势**：在指标卡片或表格单元格中嵌入[迷你趋势图](/arc/sparkline)更轻量。
- **任意 X×Y 二维分类矩阵**：若行列是服务名、地区或队列而非日历星期与周次，请使用[二维热力图](/arc/heatmap)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次主题令牌与图表控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcChartsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<ActivityHeatmap Label="2025 年贡献记录"
                 Period="2025"
                 FirstDayOfWeek="DayOfWeek.Sunday"
                 Days="@_days"
                 SelectedDate="@_selectedDate.Value"
                 OnDateSelected="@HandleSelected">
    <Actions>
        <div class="flex items-center gap-1">
            <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="@(_ => LoadYear(2024))">2024</Button>
            <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="@(_ => LoadYear(2025))">2025</Button>
        </div>
    </Actions>
</ActivityHeatmap>

@code {
    readonly State<DateOnly?> _selectedDate = new(null);
    IReadOnlyList<ActivityDay> _days = ActivityHeatmapDemo.Days2025;

    void HandleSelected(ActivityHeatmapSelection e)
    {
        _selectedDate.Value = e.Date;
    }
}
```

### C# 代码用法

```csharp
var heatmap = new ActivityHeatmap
{
    Label = "生产环境部署",
    Period = "the last six months",
    UnitOne = "deploy",
    UnitOther = "deploys",
    FirstDayOfWeek = DayOfWeek.Monday,
    Thresholds = [2, 5, 10],
    Days = deploys,
    OnDateSelected = sel => Console.WriteLine($"{sel.Date:yyyy-MM-dd}: {sel.Count} (level {sel.Level})"),
};
```

## 示例

### 自定义单位与固定阈值

通过 `UnitOne` 和 `UnitOther` 配置单复数单位文案，将 `FirstDayOfWeek` 设为 `DayOfWeek.Monday` 以匹配工作日/训练周历，并传入显式 `Thresholds`，确保跨数据集或跨年份对比时同一颜色始终代表相同业务量级。

<Demo name="Custom unit & fixed thresholds" />

### 自定义色板与部署节奏

覆盖 `AccentColor` 或传入 5 色 `Palette`（支持亮色与暗色模式下的 OKLab 校准），再配合 `FormatTooltip` 自定义提示文案。

<Demo name="Custom palettes & deployment cadence" />

## 结构与状态

`ActivityHeatmap` 通过 AwAUI 的保留式绘图表面 `DrawingSurface`（`PaintSurface`）自绘整个日历矩阵，主题令牌、DPI 或数据变化时自动重绘，动画帧期间零 DOM 重建：

1. **摘要行**：带滚动动画的总计数值、单位名词（总数为 1 时取 `UnitOne`，否则取 `UnitOther`）以及可选的 `"in {Period}"` 周期后缀（`Period` 为空时不显示 `"in"`）。
2. **操作区**（`Actions`）：摘要行右侧对齐的可选控件插槽（如年份切换或导出按钮）；空间不足时自动换行到摘要下方。
3. **星期列**（`ShowWeekdays`、`WeekdayColumn`）：左侧固定 30 px 宽的本地化星期缩写列（如 Mon/Wed/Fri），当网格横向滚动时保持固定不动。
4. **月份标题**（`ShowMonths`）：按 `Culture` 格式化的无碰撞月份缩写标签；当首月与下月相距不足 3 周时自动隐藏首月标签以防重叠。
5. **日期网格**：7 个星期行 × N 个周列（间距 `CellGap` 默认 3 px，响应式方格尺寸在 `CellMin` 9 px 与 `CellMax` 15 px 之间自动计算）。区间内缺失日期计为 0，重复日期自动累加，负值截断为 0。
6. **提示气泡**（`ShowTooltip`）：全网格共用一个反色弹簧滑移气泡，显示日期与格式化后的计数（或 `FormatTooltip` 自定义标题）。
7. **图例**（`ShowLegend`）：显示高亮或固定等级的天数说明，以及“较少”、5 个可交互色块（等级 0–4）和“较多”。悬停或聚焦色块可预览该等级并淡化其余日期；点击或按 `Enter`/`Space` 可固定或取消筛选。

### 阈值与强度色阶

`Thresholds` 定义分隔等级 1–3 的三个上限值：计数 ≤ 0 为等级 0，不超过 `Thresholds[0]` 为等级 1，不超过 `Thresholds[1]` 为等级 2，不超过 `Thresholds[2]` 为等级 3，更高则为等级 4。未设置 `Thresholds` 时，`ActivityHeatmapModel` 按最忙日计数的四分位自动计算上限（`max(1, ceil(0.25 * max))`、`max(2, ceil(0.50 * max))`、`max(3, ceil(0.75 * max))`）。比较不同年份或不同团队时建议固定 `Thresholds`。

未设置 `Palette` 时，等级 0 将 `Foreground` 以 6.5% 混入 `Surface`，等级 1–3 在 OKLab 色彩空间中将 `AccentColor`（或主题强调色）分别以 26%、50%、76% 混入底色，等级 4 使用完整 `AccentColor`。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **首次进入**：日期方块在首次挂载时执行一次对角波浪渐现动画（总时长受上限控制）。
- **范围或年份切换**：方块按列错开以对角扫过方式重新着色，月份标题平滑对齐，总计数字平稳滚动到新值。
- **提示气泡与选中环**：提示气泡沿 `ArcMotionPresets.Snappy` 弹簧在格子间滑移并由 `ArcMotionPresets.Morph` 调整宽度；1.5 px 的选中外环平滑滑动到 `SelectedDate`。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放完整波浪、扫色与弹簧动画；**Reduced** 退化为 160 ms 短淡入淡出且无位移；**Off** 立即跳转。所有计时统一由 `UIClock` 驱动。

## 无障碍与键盘

- 日历网格具备 `role="grid"`、`aria-label`（取自 `Label`、`Title` 或 `Summary`）与 `aria-description`（摘要文本）；图例色块在固定筛选时暴露 `aria-pressed`。
- **网格焦点停靠点**：键盘进入时默认聚焦最新一天，并播报该日的计数、星期与完整日期。
- **图例焦点停靠点**：支持键盘浏览、预览或固定 5 个等级，图例文字会读出该等级的天数，确保强弱分级不依赖颜色单独传递。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在日历网格（默认定位到最新一天）与 5 级图例色块之间切换焦点。 |
| `ArrowUp` / `ArrowDown` | 在网格中向前或向后移动一天。 |
| `ArrowLeft` / `ArrowRight` | 在网格中向前或向后移动一周；在图例上切换 0–4 级色块并实时预览。 |
| `Home` / `End` | 在网格中跳至首日或末日；在图例上跳至第 0 级或第 4 级色块。 |
| `Enter` / `Space` | 在网格上选中当前聚焦日期并触发 `OnDateSelected`；在图例上固定或取消固定当前等级筛选。 |
| `Escape` | 在网格上隐藏当前提示气泡；在图例上清除悬停/聚焦预览（保留已固定的筛选）。 |

## 响应式与性能说明

- **响应式尺寸**：未显式指定 `CellSize` 时，方格边长按 `clamp(CellMin, (width - WeekdayColumn - 53 * CellGap) / 53, CellMax)`（默认 9 px 至 15 px）自动计算。窄屏触及 `CellMin` 后，网格从最新一周起支持横向滚动，同时左侧星期列保持固定。
- **紧凑图例**：容器宽度 `<= 440 px` 时，图例说明自动收束为天数统计，避免窄屏换行挤压。
- **渲染性能**：全年约 370 个日期方块在单个保留式 `DrawingSurface` 中一次绘制完成，通过坐标算术完成命中测试，零额外子元素开销。

## API 参考

`ActivityHeatmap` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | 可选强调色覆盖，用于生成 5 级 OKLab 强度色阶（默认取主题强调色）。 |
| `CellGap` | `float` | `3` | 相邻日期方块之间的间距（逻辑像素，默认 3）。 |
| `CellMax` | `double` | `15` | 响应式方块的最大边长（默认 15）。 |
| `CellMin` | `double` | `9` | 触发横向滚动前的最小方块边长（默认 9）。 |
| `CellSize` | `float` | `12.66` | 可选显式方块边长（逻辑像素）。未设置时在 `CellMin` 与 `CellMax` 之间自适应计算。 |
| `Culture` | `CultureInfo?` | `en-US` | 用于月份/星期缩写、千分位数字和提示日期的区域性格式。 |
| `Description` | `string?` | `null` | 显示在 `Title` 下方的可选副标题。 |
| `FirstDayOfWeek` | `DayOfWeek` | `Monday` | 每周第一行对应的星期（GitHub 风格贡献图可设为 `Sunday`）。 |
| `Label` | `string?` | `null` | 日历网格的无障碍名称（如 `"Contributions in 2025"`），未设置时回退到 `Title` 或 `Summary`。 |
| `Period` | `string?` | `null` | 拼接在摘要末尾的周期描述（如 `"1,284 contributions in {Period}"`）；为空时省略 `"in"`。 |
| `SelectedDate` | `DateOnly?` | `null` | 受控选中日期；1.5 px 选中环平滑滑移至该日，且不触发 `OnDateSelected`。 |
| `ShowCard` | `bool` | `false` | 即使 `Title` 和 `Description` 为空，也强制外层包裹 Arc 表面卡片。 |
| `ShowHeader` | `bool` | `true` | 是否显示网格上方的摘要/标题栏。 |
| `ShowLegend` | `bool` | `true` | 是否显示可悬停预览与点击筛选的 5 级强度图例。 |
| `ShowMonths` | `bool` | `true` | 是否显示网格上方无碰撞的月份缩写标签。 |
| `ShowTooltip` | `bool` | `true` | 是否显示反色弹簧滑移的悬停/聚焦提示气泡。 |
| `ShowWeekdays` | `bool` | `true` | 是否显示左侧固定的星期缩写列。 |
| `Title` | `string?` | `null` | 可选卡片标题；设置后会自动以卡片容器包裹热力图。 |
| `UnitOne` | `string` | `"contribution"` | 计数为 1 时的单数单位名词。 |
| `UnitOther` | `string` | `"contributions"` | 计数不为 1 时的复数单位名词。 |
| `WeekdayColumn` | `double` | `30` | 左侧固定星期列宽度（逻辑像素）。 |
| `Days` | `IReadOnlyList<ActivityDay>` | `[]` | 按 7 行 × N 周列绘制的日期数据。区间内缺失日期计为 0，重复日期自动累加。 |
| `Palette` | `IReadOnlyList<Color>?` | `null` | 可选自定义 5 色色板（等级 0..4，长度 >= 5 时优先于 `AccentColor`）。 |
| `Thresholds` | `IReadOnlyList<double>?` | `Auto (quarters)` | 分隔等级 1–3 的三个上限值；超过第三个上限为等级 4。默认取最忙日的 25%/50%/75%。 |
| `Actions` | `Node?` | `null` | 放置在摘要右侧的可选操作区（如年份切换按钮）。 |
| `FormatTooltip` | `Func<DateOnly, double, string>?` | `null` | 可选自定义提示标题格式化委托，接收 `(date, count)`。 |
| `OnDateSelected` | `Action<ActivityHeatmapSelection>?` | `null` | 用户通过点击、`Enter` 或 `Space` 选中某天时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `CurrentSelectedDate` | `DateOnly?` | `—` | 只读属性，返回当前解析后的选中日期。 |
| `EffectiveThresholds` | `IReadOnlyList<double>` | `—` | 只读属性，返回当前生效的三级阈值数组。 |
| `HighlightedLevel` | `int?` | `—` | 只读属性，返回当前悬停或固定高亮的图例等级（0..4 或 null）。 |
| `LegendDescription` | `string` | `—` | 只读属性，描述当前高亮等级天数与区间范围的图例说明文本。 |
| `Model` | `ActivityHeatmapModel` | `—` | 只读属性，返回已构建的日历网格数据模型。 |
| `PinnedLevel` | `int?` | `—` | 只读属性，返回当前固定的图例筛选等级（0..4 或 null）。 |
| `Reading` | `string?` | `—` | 只读属性，返回当前悬停或聚焦日期的无障碍朗读文本。 |
| `Summary` | `string` | `—` | 只读属性，返回包含总数、单位与周期的完整摘要文本。 |
| `Total` | `double` | `—` | 只读属性，返回日历范围内所有非负计数的总和。 |

## 配套类型

### `ActivityDay`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Date` | `DateOnly` | `—` | 观测值对应的日历日期。 |
| `Count` | `double` | `—` | 该日期的非负活动计数（重复日期累加，负值截断为 0）。 |

### `ActivityHeatmapModel`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Start` | `DateOnly` | `—` | 归一化日历范围的起始日期。 |
| `Length` | `int` | `—` | 从 `Start` 到最晚日期的总日历天数。 |
| `Lead` | `int` | `—` | 首周列中位于 `Start` 之前的空白星期行数。 |
| `Weeks` | `int` | `—` | 日历网格包含的总周列数。 |
| `Total` | `double` | `—` | 范围内所有非负日计数的总和。 |
| `Counts` | `double[]` | `—` | 按日索引的密集计数数组（从 `Start` 起算）。 |
| `Levels` | `int[]` | `—` | 按日索引的密集强度等级数组（`0..4`）。 |
| `Thresholds` | `double[]` | `—` | 分隔等级 1..3 的三个上限阈值；超过第三个上限为等级 4。 |
| `Months` | `IReadOnlyList<ValueTuple<int, int, string>>` | `—` | 经过防重叠过滤的月份标题元组 `(MonthIndex, Column, Label)`。 |
| `PerLevel` | `int[]` | `—` | 长度为 5 的数组，统计各强度等级（`0..4`）包含的天数。 |

### `ActivityHeatmapSelection`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Date` | `DateOnly` | `—` | 用户选中的日历日期。 |
| `Count` | `double` | `—` | 选中日期上的聚合计数。 |
| `Level` | `int` | `—` | 选中日期对应的强度等级（`0..4`）。 |

## 相关组件

- [二维热力图](/arc/heatmap)：通用二维分类矩阵热力图，支持顺序、发散与主题调色板色阶。
- [柱状图](/arc/bar-chart)：在共享基线上精确比较离散的日、周或分类数值。
- [折线图](/arc/line-chart)：适合展示多系列连续指标随时间的变化趋势。
- [迷你趋势图](/arc/sparkline)：嵌在数字旁的紧凑矢量折线与浅色填充面积。
- [日历](/arc/calendar)：用于表单日期选择交互，而非历史活动热力回顾。

## 源码

- `src/AwA.Arc.Charts/Charts/ActivityHeatmap.cs`
- NuGet 包：`AwAUI.Arc`
