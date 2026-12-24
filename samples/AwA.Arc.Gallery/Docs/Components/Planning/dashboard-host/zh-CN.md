---
title: "仪表盘宿主"
summary: "支持拖拽调尺寸的响应式仪表盘容器，内置全局筛选总线、单组件刷新与过期指示、独立错误边界隔离以及 AOT 安全的 JSON 布局持久化。"
---

<Demo name="Filter-linked dashboard canvas" />

## 何时使用

`DashboardHost` 在多列响应式网格画布中承载任意自定义业务组件：用户可拖拽标题栏移动卡片、拉动右下角手柄调整跨度、通过共享筛选总线联动所有卡片状态，并将布局导出为 AOT 安全的 JSON 快照。每个组件都运行在独立的渲染与异步刷新错误边界内，并自带数据过期（Stale）检测与重试按钮，确保单个数据源异常不会拖垮整个工作台。

- **经营分析与运营驾驶舱**：将顶部的区域、时间范围或租户选择器接入 `DashboardFilterBus`，让营收卡片、SLA 指标与告警流同步重算。
- **实时遥测与监控大屏**：为不同卡片分别配置 `RefreshInterval` 轮询周期与 `StaleAfter` 过期阈值，接口延迟时自动在标题栏显示 `"Stale"` 警示徽章而不阻塞其余卡片。
- **用户可定制的分析工作区**：允许分析师拖拽、缩放或关闭卡片，并通过 `SerializeLayoutJson()` 与 `ApplyLayoutJson()` 跨会话保存和恢复 `DashboardLayoutSnapshot`。
- **只读大屏或嵌入式报表**：设置 `ReadOnly = true` 锁定卡片位置并隐藏关闭/缩放手柄，同时保留卡片内部的交互与手动刷新能力。

## 何时不用

- **固定排版的标准指标总览**：不需要用户拖拽重排或序列化保存布局时，请使用[指标仪表盘](/arc/metrics-dashboard)。
- **IDE 分栏或边缘停靠面板**：需要通过分割线共享边框尺寸而非网格坐标排布时，请使用[停靠布局](/arc/dock-layout)或[可调整大小面板](/arc/resizable-panels)。
- **面向明细数据的多维交叉透视**：需要行/列/值字段区配置、小计总计与下钻明细时，请使用[透视表](/arc/pivot-grid)。

## 用法

安装 `AwAUI.Arc.Planning`，并在应用启动时注册一次 Arc 主题令牌与规划套件样式：

```bash
dotnet add package AwAUI.Arc.Planning
```

```csharp
ArcTheme.Register();
AwA.Arc.Planning.ArcPlanningControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Planning

<div class="flex flex-col gap-3">
    <div class="flex items-center gap-2">
        <Button Size="ControlSize.Small"
                Variant="ButtonVariant.Secondary"
                OnClick="@(_ => _filterBus.Set("region", "Global"))">
            Global
        </Button>
        <Button Size="ControlSize.Small"
                Variant="ButtonVariant.Secondary"
                OnClick="@(_ => _filterBus.Set("region", "APAC"))">
            APAC
        </Button>
    </div>

    <DashboardHost Widgets="@_widgets"
                   FilterBus="@_filterBus"
                   Columns="12"
                   RowHeight="96"
                   Gap="12"
                   OnLayoutChange="@HandleLayoutChange" />
</div>

@code {
    readonly DashboardFilterBus _filterBus = new();
    readonly DashboardWidget[] _widgets =
    [
        new("rev", "季度营收",
            ctx => new Text($"区域: {ctx.GetFilter<string>("region") ?? "Global"} — $1.42M"),
            Col: 0, Row: 0, ColSpan: 6, RowSpan: 2, StaleAfter: TimeSpan.FromMinutes(5)),
        new("sla", "SLA 达标率",
            ctx => new Text($"99.94% ({ctx.GetFilter<string>("region") ?? "Global"})"),
            Col: 6, Row: 0, ColSpan: 6, RowSpan: 2),
    ];

    void HandleLayoutChange(DashboardLayoutSnapshot snapshot)
    {
        var json = DashboardLayoutSerializer.Serialize(snapshot);
        // 将 json 持久化到用户配置
    }
}
```

### C# 代码用法

```csharp
using AwA.Arc.Planning;
using AwAUI.UI;

var bus = new DashboardFilterBus();
var host = new DashboardHost
{
    Widgets =
    [
        new DashboardWidget(
            Id: "throughput",
            Title: "API 吞吐量",
            Render: ctx => new Text($"环境: {ctx.GetFilter<string>("env") ?? "prod"} · 已刷新 {ctx.RefreshCount} 次"),
            Col: 0,
            Row: 0,
            ColSpan: 6,
            RowSpan: 2,
            MinColSpan: 3,
            MinRowSpan: 1,
            RefreshInterval: TimeSpan.FromSeconds(30),
            StaleAfter: TimeSpan.FromMinutes(2),
            RefreshAsync: async (ctx, ct) => await ReloadMetricsAsync(ctx.GetFilter<string>("env"), ct),
            Closable: true),
    ],
    FilterBus = bus,
    Columns = 12,
    RowHeight = 96.0,
    Gap = 12.0,
    OnWidgetError = err => Console.WriteLine($"组件 {err.WidgetId} 在 {err.Phase} 阶段失败: {err.Exception.Message}"),
};
```

## 结构与状态

`DashboardHost` 在 `arc-dashboard-host` 区域内为每个可见的 `DashboardWidget` 分配百分比宽度与像素高度定位框：

1. **组件卡片框架（`[data-slot="arc-dashboard-widget"]`）**：包含标题栏、按需显示的 `"Stale"` 警告徽章（`[data-slot="arc-dashboard-stale-badge"]`）、手动刷新按钮（`[data-slot="arc-dashboard-widget-refresh"]`）、可选关闭按钮（`Closable && !ReadOnly`）、可滚动内容区以及右下角缩放手柄（`Resizable && !ReadOnly`）。
2. **全局筛选总线（`DashboardFilterBus`）**：维护强类型键值筛选状态（`Set`、`Get<T>`、`Remove`、`Clear`）。任意筛选值变化时触发 `OnGlobalFilterChange`，并自动使用最新 `DashboardWidgetContext.GlobalFilters` 刷新所有卡片。
3. **独立错误边界（`[data-slot="arc-dashboard-widget-error"]`）**：组件在 `Render` 渲染或 `RefreshAsync` 异步刷新期间抛出的异常会被逐卡隔离捕获，通过 `OnWidgetError` 上报失败阶段（`"render"` 或 `"refresh"`），并在原位置渲染带有 **Retry** 重试按钮（`[data-slot="arc-dashboard-widget-retry"]`）的 `role="alert"` 提示卡。
4. **碰撞避让与布局持久化**：拖拽、缩放或调用 `MoveWidget` / `ResizeWidget` 时会自动将重叠的其余卡片向下推开（`ResolveCollisions`），并通过 `OnLayoutChange` 输出最新的 `DashboardLayoutSnapshot`。

### 交互状态

- **数据过期（Stale）**：配置了 `StaleAfter` 且尚未刷新或 `Now() - LastRefreshedAt >= StaleAfter` 时，`IsWidgetStale` 返回 `true` 并在标题栏显示警告 `Badge`。
- **刷新中（Refreshing）**：执行 `RefreshWidgetAsync` 期间禁用当前卡片的刷新按钮，并在完成后递增 `RefreshCount` 与 `AttemptNumber`。
- **只读（ReadOnly）**：禁用指针拖拽、`Alt+方向键`移动、缩放手柄与关闭按钮，同时保留刷新按钮及卡片内部控件的正常交互。
- **隐藏（Hidden）**：通过 `SetWidgetHidden` 或关闭按钮隐藏的卡片不再渲染到画布上，但其布局坐标仍保留在快照中。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`DashboardHost` 与 `AwAUI.Arc.Planning` 引用的语义令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-danger`、`--arc-danger-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`、`--arc-surface-raised`、`--arc-warning`

## 动效

- 卡片框架通过 `arc-planning.css` 中的 `.arc-plan-widget` 在 `140ms var(--ease-arc-standard)` 内平滑过渡 `box-shadow` 与 `border-color`。
- 遵循 `ArcThemeManager.MotionLevel`：当设置为 **Reduced** 或 **Off**（`[data-arc-motion=reduced]` / `[data-arc-motion=off]`）时，`.arc-plan-widget` 的过渡动画会被完全关闭，位置与层级变化立即生效。

## 无障碍与键盘

- **语义角色**：外层画布容器暴露 `role="region"` 与 `aria-label`（取自 `AriaLabel`，默认 `"Dashboard"`）；每张卡片带有 `role="article"`、`aria-label="{widget.Title}"` 与 `TabIndex="0"`；异常降级卡片暴露 `role="alert"`。
- **实时播报**：移动卡片位置时，内部 `role="status"` 礼貌实时区（`[data-slot="arc-planning-announcer"]`）会播报更新后的列与行坐标。
- **操作标签**：刷新（`"Refresh {Title}"`）、关闭（`"Close {Title}"`）与缩放手柄（`"Resize {Title}"`）均附带完整的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在各组件卡片框架以及标题栏刷新、关闭或错误边界 **Retry** 按钮间移动焦点。 |
| `Alt+ArrowLeft` / `Alt+ArrowRight` | 将当前聚焦的卡片向左或向右移动一列（受 `Columns` 边界限制，`ReadOnly` 下禁用）。 |
| `Alt+ArrowUp` / `Alt+ArrowDown` | 将当前聚焦的卡片向上或向下移动一行（`ReadOnly` 下禁用）。 |
| `Enter` / `Space` | 激活当前聚焦的刷新、关闭或 **Retry** 按钮。 |

## 响应式与性能说明

- **响应式**：卡片水平位置与宽度基于 `Columns`（默认 `12`）与 `Gap` 以百分比 `calc()` 计算，容器高度随可见卡片的最大 `Row + RowSpan`、`RowHeight` 与 `Gap` 自动伸展。
- **性能**：`RefreshInterval` 轮询定时器（最小 `250ms`）按卡片独立调度与销毁，互不阻塞；`DashboardLayoutSerializer` 基于 `PlanningJsonContext` 源生成实现零反射 NativeAOT JSON 序列化。

## API 参考

`DashboardHost` 的公开属性、只读状态与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Widgets` | `IReadOnlyList<DashboardWidget>?` | `null` | 托管在仪表盘网格上的组件描述符集合。 |
| `FilterBus` | `DashboardFilterBus?` | `内部实例` | 跨组件共享筛选总线；为 `null` 时自动使用组件内部实例。 |
| `Columns` | `int` | `12` | 响应式网格总列数（`>= 1`）。 |
| `RowHeight` | `double` | `96` | 单行网格高度（像素，最小限制为 `40`）。 |
| `Gap` | `double` | `12` | 相邻卡片单元格之间的间距（像素）。 |
| `ReadOnly` | `bool` | `false` | 锁定卡片位置、跨度及关闭操作，同时保持刷新与内部交互可用。 |
| `Clock` | `Func<DateTimeOffset>?` | `null` | 用于评估 `StaleAfter` 阈值的时钟委托；默认使用 `DateTimeOffset.UtcNow`。 |
| `AriaLabel` | `string` | `"Dashboard"` | 暴露给辅助技术的根区域无障碍名称。 |
| `OnLayoutChange` | `Action<DashboardLayoutSnapshot>?` | `null` | 卡片移动、缩放或显隐状态变化后触发。 |
| `OnWidgetError` | `Action<DashboardWidgetErrorEvent>?` | `null` | 某卡片在 `"render"` 或 `"refresh"` 阶段抛出异常时触发。 |
| `OnWidgetRefresh` | `Action<string>?` | `null` | `RefreshWidgetAsync` 成功完成后触发，传入组件 ID。 |
| `OnGlobalFilterChange` | `Action<string?, object?>?` | `null` | `ActiveFilterBus` 中的筛选键发生更新、移除或清空（键为 `null`）时触发。 |
| `ActiveFilterBus` | `DashboardFilterBus` | `—` | 组件当前绑定的只读活跃筛选总线实例。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传到渲染的根元素。 |

## 配套类型

### `DashboardFilterBus` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Changed` | `event Action<string?, object?>?` | `—` | 任意筛选键新增、更新、移除或整体清空（键为 `null`）时触发。 |
| `Snapshot()` | `IReadOnlyDictionary<string, object?>` | `—` | 返回当前所有活跃筛选键值对的只读副本。 |
| `Get(string)` | `object?` | `—` | 读取指定 `key` 的无类型值，不存在时返回 `null`。 |
| `Get<T>(string, T?)` | `T?` | `default` | 若 `key` 存在且可转换为 `T` 则返回强类型值，否则返回 `fallback`。 |
| `Set(string, object?)` | `void` | `—` | 写入或更新 `key`，仅当值实际变化时通知订阅者。 |
| `Remove(string)` | `bool` | `—` | 移除 `key`；若存在则触发 `Changed(key, null)`。 |
| `Clear()` | `void` | `—` | 清空全部筛选条件并触发 `Changed(null, null)`。 |

### `DashboardWidget` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 组件唯一标识，用于布局位置、定时器及快照映射。 |
| `Title` | `string` | `—` | 显示在卡片标题栏及 `aria-label` 中的标题文本。 |
| `Render` | `Func<DashboardWidgetContext, Node>` | `—` | 根据当前 `DashboardWidgetContext` 构建卡片内容 `Node` 的委托。 |
| `Col` | `int` | `0` | 初始从零开始的列坐标。 |
| `Row` | `int` | `0` | 初始从零开始的行坐标。 |
| `ColSpan` | `int` | `4` | 初始占用的列跨度。 |
| `RowSpan` | `int` | `2` | 初始占用的行跨度。 |
| `MinColSpan` | `int` | `2` | 调整尺寸时允许的最小列跨度。 |
| `MinRowSpan` | `int` | `1` | 调整尺寸时允许的最小行跨度。 |
| `RefreshInterval` | `TimeSpan?` | `null` | 可选后台轮询间隔（`>= 250ms` 时启用定时器）。 |
| `StaleAfter` | `TimeSpan?` | `null` | 超出该时长未刷新时在标题栏展示 `"Stale"` 徽章。 |
| `RefreshAsync` | `Func<DashboardWidgetContext, CancellationToken, Task>?` | `null` | 轮询或手动点击刷新/重试时调用的异步数据加载委托。 |
| `Draggable` | `bool` | `true` | 非只读模式下允许拖拽标题栏移动卡片。 |
| `Resizable` | `bool` | `true` | 非只读模式下显示右下角缩放手柄。 |
| `Closable` | `bool` | `false` | 在标题栏显示关闭按钮，点击后将布局中的卡片标记为 `Hidden`。 |
| `Category` | `string?` | `null` | 业务侧可选提供的分类标签。 |

### `DashboardWidgetContext` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `WidgetId` | `string` | `—` | 当前正在渲染或刷新的组件 ID。 |
| `GlobalFilters` | `IReadOnlyDictionary<string, object?>` | `—` | 当前活跃 `DashboardFilterBus` 中所有筛选条件的快照。 |
| `LastRefreshedAt` | `DateTimeOffset?` | `—` | 最近一次成功刷新的时间戳；从未刷新时为 `null`。 |
| `IsStale` | `bool` | `—` | 当组件超过 `StaleAfter` 阈值时为 `true`。 |
| `RefreshCount` | `int` | `—` | 该组件累计成功完成的刷新次数。 |
| `AttemptNumber` | `int` | `—` | 累计发起的刷新/重试尝试次数（含失败尝试）。 |

### `DashboardWidgetErrorEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `WidgetId` | `string` | `—` | 发生错误的组件 ID。 |
| `Exception` | `Exception` | `—` | 捕获到的异常对象。 |
| `Phase` | `string` | `—` | 异常发生阶段（`"render"` 或 `"refresh"`）。 |

### `DashboardLayoutSnapshot` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Version` | `int` | `1` | 由 `DashboardLayoutSerializer` 写入的模式版本号（`CurrentVersion = 1`）。 |
| `Columns` | `int` | `—` | 导出快照时网格的列数配置。 |
| `Widgets` | `List<DashboardWidgetPlacementSnapshot>` | `—` | 按组件顺序排列的位置快照列表。 |

### `DashboardWidgetPlacementSnapshot` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 与 `DashboardWidget.Id` 对应的组件标识。 |
| `Col` | `int` | `—` | 从零开始的列索引。 |
| `Row` | `int` | `—` | 从零开始的行索引。 |
| `ColSpan` | `int` | `—` | 列跨度。 |
| `RowSpan` | `int` | `—` | 行跨度。 |
| `Hidden` | `bool` | `false` | 卡片是否在画布中处于隐藏状态。 |

## 相关组件

- [Metrics dashboard](/arc/metrics-dashboard)：面向固定排版概览页的预组合指标与图表区块。
- [Pivot grid](/arc/pivot-grid)：支持字段区配置、小计总计、Top N 筛选与数据下钻的多维透视表。
- [Gantt chart](/arc/gantt-chart)：支持多级 WBS 汇总、关键路径与工作日历的虚拟化甘特图。
- [Scheduler](/arc/scheduler)：支持六种日历视图、RRULE 重复规则与冲突检测的资源日程表。
- [Kanban view](/arc/kanban-view)：支持泳道、软/硬 WIP 限制与 AOT 快照的看板视图。

## 源码

- `src/AwA.Arc.Planning/Dashboard/DashboardHost.cs`
- `src/AwA.Arc.Planning/Dashboard/DashboardModels.cs`
- NuGet 包：`AwAUI.Arc.Planning`
