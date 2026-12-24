---
title: "分段比例条"
summary: "44 px 高的单行比例分段条，支持 OKLab 柔和着色、3 px 实心端帽、悬停阻尼加宽、外置 S 型引导标签轨道与滚动读数。"
---

<Demo name="Traffic by source" />

## 何时使用

`SplitBar` 在一条 44 px 高的横向轨道内展示总量如何按比例拆分为 2 至 8 个组成部分。指针悬停或键盘定位到任意分段时，该分段会触发阻尼谐波加宽动画（至少增宽 `+4.5%` 或加宽至足以显示内部名称），相邻分段按比例让出空间并柔和淡化，右上角滚动里程表同步给出精确数值与占比。

- **流量或注册渠道归因**：在一个紧凑卡片中对比自然搜索、直接访问、付费搜索、社交、推荐与其他来源占比，并随 `7d` / `30d` / `90d` 切换平滑重排。
- **存储容量与资源配额**：将 `Total` 设为大于各分段之和，使未用空间保持为空心留白轨道并赋予 `RemainderLabel`（如 `"Free space"`），同时可将 `ShowsPercent` 设为 `false` 直接以 `GB` 等原始数值显示图例。
- **长尾状态码或极小份额展示**：过窄而无法内嵌文字的分段（如 `404`、`429`、`502`）会自动滑入轨道下方防碰撞标签通道，并通过三次贝塞尔 S 型引导线精准连回对应细条。
- **交互式构成筛选**：点击图例条目可隐藏或恢复分段并实时重算比例，试图隐藏最后一个可见分段时触发轻量拒绝晃动提示。

## 何时不用

- **跨多个分类精确比较绝对数值大小**：超过约 8 个分类或需要比较柱长时，请使用[柱状图](/arc/bar-chart)。
- **在圆环中央突出展示总计数字**：请使用[环形图](/arc/donut-chart)。
- **按百格单元直观数出占比**：请使用[华夫饼图](/arc/waffle-chart)。
- **展示构成比例随多个时间点的演变**：请使用[河流图](/arc/streamgraph)。
- **单个任务的完成进度展示**：请使用[进度条](/arc/progress)。

## 用法

安装 `AwAUI.Arc.Pro`，并在应用启动时注册一次主题令牌与 Pro 控件：

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Pro

<SplitBar Title="Traffic by source"
          Description="Sessions on northwind.shop"
          Unit="sessions"
          Segments="@_segments"
          HighlightedIndex="@_highlighted.Value"
          OnHighlightedIndexChanged="@(idx => _highlighted.Value = idx)" />

@code {
    readonly SplitBarSegment[] _segments =
    [
        new("organic", "Organic search", 41600),
        new("direct", "Direct", 24800),
        new("paid", "Paid search", 19100),
        new("social", "Social", 9900),
        new("referral", "Referral", 3100),
        new("other", "Other", 1500),
    ];
    readonly State<int> _highlighted = new(-1);
}
```

### C# 代码用法

```csharp
var splitBar = new SplitBar
{
    Title = "Cluster NVMe storage",
    Description = "512 GB provisioned volume",
    Total = 512,
    RemainderLabel = "Free space",
    ValueSuffix = " GB",
    ValueDecimals = 1,
    ShowsPercent = false,
    Segments =
    [
        new("db", "Database", 218.4),
        new("logs", "WAL & Logs", 86.2),
        new("snapshots", "Snapshots", 64.0),
        new("cache", "Index cache", 28.5),
    ],
};
```

## 示例

### 容量配额与剩余空间

将 `Total` 设为大于可见各段总和，轨道右侧留空作为空心剩余配额条目（`RemainderLabel`），并将 `ShowsPercent` 设为 `false` 在图例中切换显示带前后缀的格式化数值。

<Demo name="Capacity quota & remainder" />

### 外置标签通道与 S 型引导线

宽度不足以容纳内部文字的细小分段会自动滑入下方的防碰撞标签通道，并通过三次贝塞尔 S 型引导线连接；悬停任意细条即可将其刚好加宽至清晰显示内部标签。

<Demo name="Outside label lane & S-curve leaders" />

## 结构与状态

`SplitBar` 在保留式 `DrawingSurface` 画布上绘制比例轨道、外置标签通道与滚动数字读数，动画期间零 DOM 重建：

1. **标题与滚动读数区**（`Title`、`Description`、`ShowReadout`、`TotalLabel`）：左侧展示标题与副标题，右侧显示三行带模糊交叉淡入的里程表读数（静止时显示 `TotalLabel` 与总计，高亮时切换为对应分段的色块、名称、占比与数值）。
2. **比例分段轨道**（`Segments`、`Total`）：44 px 高轨道，带 2 px 内间隙、圆角外端头、静止 42% / 高亮 62% 透明度的 OKLab 填充以及 3 px 实心尾端帽；前四段自动分配 `Series1–4` 色板，第五、六段使用中性色。
3. **段内标签与外置 S 型标签通道**：空间充裕时在段内显示 `"Name · Share"` 或 `"Share"`；较窄细条自动落入轨道下方三轮防碰撞通道，由三次贝塞尔 S 型引导线回连。
4. **交互式图例**（`ShowLegend`、`ShowsPercent`、`RemainderLabel`）：支持点击隐藏/恢复分段（`IsHidden = true` 时图例显示空心色块、删除线名称与 `"Off"` 状态）；拒绝隐藏最后一项时触发轻晃提示。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **比例重排与显隐切换**：通过稳定的 `SplitBarSegment.Id` 匹配分段，数值变更或开关切换时每条边界沿约 0.4 秒无过冲弹簧平滑移动，且被打断时无缝衔接当前速度。
- **阻尼悬停加宽**：高亮某一分段时沿平滑弹簧增宽（至少 `+4.5%` 或适应标签宽度），其余分段按比例让位并在 0.2 秒内淡化至半透明。
- **标签通道与读数**：外置通道标签随空间变化平滑滑移，数字随增减方向滚动；拒绝关闭最后一个可见分段时图例项轻晃提示。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放弹簧重排、悬停加宽与数字滚动；**Reduced** 与 **Off** 立即落位最终边界、标签与数字且不触发晃动。所有计时由 `UIClock` 驱动。

## 无障碍与键盘

- 根节点与轨道均暴露 `role="group"`，轨道的 `aria-label`（`TrackAccessibleName`）完整列出所有可见分段占比与已隐藏分段。
- 图例开关按钮暴露 `aria-pressed` 与状态标签，变更时通过 `aria-live="polite"` 礼貌播报；内部滚动数字装饰画布与剩余配额条目标记 `aria-hidden="true"`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在比例轨道与每个可切换图例按钮之间移动焦点。 |
| `ArrowRight` / `ArrowDown` | 在轨道上：高亮并加宽下一个可见分段（到达末尾时回绕）。 |
| `ArrowLeft` / `ArrowUp` | 在轨道上：高亮并加宽上一个可见分段。 |
| `Home` / `End` | 在轨道上：高亮第一个或最后一个可见分段。 |
| `Enter` / `Space` | 在轨道上：触发 `OnSegmentInvoked`，若未将 `Handled` 设为 `true` 则关闭该分段。在图例上：切换该分段的显示或隐藏。 |
| `Escape` | 清除当前高亮分段。 |

## 响应式与性能说明

- **响应式**：保持 `Width = 0` 即可自适应容器宽度；段内与外置通道标签的适配阈值随宽度变化自动重算，窄屏下自动将更多细小标签迁移至下方通道，标题读数与图例同步换行。
- **性能**：轨道分段布局、三轮防碰撞外置通道解算与滚动数字字形均直接在保留式 `DrawingSurface` 上绘制，悬停与动画帧期间零 DOM 重建（`BuildCount` 恒定不变）。

## API 参考

`SplitBar` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Description` | `string?` | `null` | 显示在 `Title` 下方的副标题文本；为 null 时省略。 |
| `Frameless` | `bool` | `false` | 为 true 时省略外层默认卡片边框、背景与内边距，便于无缝嵌入。 |
| `HighlightedIndex` | `int?` | `null` | 可选受控的当前高亮分段索引（`-1` 表示无高亮）。 |
| `RemainderLabel` | `string?` | `"Remaining"` | 当 `Total` 大于可见分段之和时，图例中空心剩余项的名称（设为 null 可省略）。 |
| `ShowLegend` | `bool` | `true` | 是否在条形下方显示可交互切换图例。 |
| `ShowReadout` | `bool` | `true` | 是否在标题旁显示滚动里程表读数。 |
| `ShowsPercent` | `bool` | `true` | 图例中是否显示百分比份额；设为 `false` 则改为显示格式化数值。 |
| `Title` | `string?` | `null` | 显示在条形上方的主标题（同时用作无障碍名称）；为 null 时省略。 |
| `Total` | `double` | `NaN` | 可选固定总容量；大于可见分段之和时在轨道右侧保留空心余量。 |
| `TotalLabel` | `string` | `"Total"` | 未高亮任何分段时读数区显示的汇总标签。 |
| `Unit` | `string?` | `null` | 附加在读数与屏幕阅读器播报数值后的单位名词。 |
| `ValueDecimals` | `int` | `0` | 格式化数值的小数位数（`0..6`）；百分比固定保留 1 位小数。 |
| `ValuePrefix` | `string?` | `null` | 每个格式化数值前的可选前缀（如 `"$"`）。 |
| `ValueSuffix` | `string?` | `null` | 每个格式化数值后的可选后缀（如 `" GB"`）。 |
| `Width` | `float` | `0` | 可选固定轨道宽度（逻辑像素）；`0` 表示自适应容器宽度。 |
| `Segments` | `IReadOnlyList<SplitBarSegment>` | `[]` | 按稳定 `Id` 匹配的比例分段列表，支持更新时平滑弹簧重排。 |
| `FormatValueFunc` | `Func<double, string>?` | `null` | 自定义数值格式化委托，覆盖内置前缀/小数位/后缀格式。 |
| `OnHiddenChanged` | `Action<SplitBarSegment, bool>?` | `null` | 某分段被隐藏或恢复显示时触发。 |
| `OnHighlightedIndexChanged` | `Action<int>?` | `null` | 高亮分段索引改变时触发（清除时传入 `-1`）。 |
| `OnSegmentClick` | `Action<SplitBarSegment>?` | `null` | 点击轨道分段或图例条目时触发。 |
| `OnSegmentInvoked` | `Action<SplitBarSegmentInvokeEventArgs>?` | `null` | 点击轨道或按 `Enter`/`Space` 时触发；将 `Handled` 设为 `true` 可阻止默认键盘隐藏切换。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `ActiveSlotCount` | `int` | `—` | 只读属性，返回当前布局中活跃（非退场）分段槽位数量。 |
| `BuildCount` | `int` | `—` | 诊断计数，记录 `Build()` 执行次数（悬停与动画期间保持不变）。 |
| `CurrentHighlightedIndex` | `int` | `—` | 只读属性，返回当前实际高亮分段索引（无高亮为 `-1`）。 |
| `CurrentShares` | `IReadOnlyList<double>` | `—` | 只读属性，返回当前画布上正在动画绘制的各段占比（`0..1`）。 |
| `IsAnimating` | `bool` | `—` | 只读属性，指示边界、加宽、标签通道或读数弹簧是否仍在运动。 |
| `LaneHeight` | `double` | `—` | 只读属性，返回外置标签通道当前解析出的垂直高度（逻辑像素）。 |
| `LastAnnouncement` | `string?` | `—` | 只读属性，返回最近一次生成的无障碍实时播报文本。 |
| `PaintCount` | `int` | `—` | 诊断计数，记录轨道 `DrawingSurface` 重绘次数。 |
| `ReadoutLine` | `int` | `—` | 只读属性，返回滚动读数当前展示的行状态索引。 |
| `ReadoutText` | `string` | `—` | 只读属性，返回滚动读数当前显示的格式化文本。 |
| `RemainderShare` | `double` | `—` | 只读属性，返回设置 `Total` 时空心剩余部分占据的比例（`0..1`）。 |
| `Shares` | `IReadOnlyList<double>` | `—` | 只读属性，返回根据可见分段计算出的目标占比数组（`0..1`）。 |
| `TrackAccessibleName` | `string` | `—` | 只读属性，返回描述条形及各分段占比的完整 ARIA 名称。 |
| `VisibleSum` | `double` | `—` | 只读属性，返回当前所有可见分段（`!IsHidden`）的数值总和。 |

## 配套类型

### `SplitBarSegment`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 在数据更新时保持分段边界身份的稳定标识。 |
| `Label` | `string` | `—` | 显示在轨道内、外置标签通道与图例中的分段名称。 |
| `Value` | `double` | `—` | 决定该分段比例的非负数值。 |
| `Color` | `Color?` | `—` | 可选显式分段颜色，覆盖默认 `Series1–4` / 中性色板。 |
| `IsHidden` | `bool` | `—` | 为 `true` 时初始处于关闭状态（不占用轨道宽度，图例显示 `"Off"`）。 |

### `SplitBarSegmentInvokeEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Segment` | `SplitBarSegment` | `—` | 被点击或通过 `Enter`/`Space` 选中的分段。 |
| `Index` | `int` | `—` | 该分段在非退场分段列表中的从零索引。 |
| `Share` | `double` | `—` | 该分段占整条轨道的基础比例（`0..1`）。 |
| `Handled` | `bool` | `—` | 设为 `true` 可阻止在轨道上按 `Enter`/`Space` 时自动关闭该分段。 |

## 相关组件

- [环形图](/arc/donut-chart)：带中心指标读数的分段圆环图。
- [华夫饼图](/arc/waffle-chart)：以 100 格计数直观呈现比例构成。
- [柱状图](/arc/bar-chart)：在同一基线上比较离散分类的绝对数值。
- [进度条](/arc/progress)：用于展示单一任务的完成进度。

## 源码

- `src/AwA.Arc.Pro/Charts/SplitBar.cs`
- NuGet 包：`AwAUI.Arc.Pro`
