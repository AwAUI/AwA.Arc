---
title: "服务器机架"
summary: "以拉丝金属 1U 与 2U 设备呈现的交互式基础设施机架视图，活动指示灯随实时负载闪烁。点击或向下拖动任意设备，即可沿伸缩导轨滑出抽屉，在顶盖显示屏上查看实时 CPU、内存和网络迷你折线图。"
---

<Demo name="Rack B4 — Live Fleet" />

## 何时使用

`ServerRack` 用物理机架的形式呈现 1U/2U 服务器、24 口机柜交换机与 12 盘位存储柜，帮助运维人员按槽位与 U 高度一眼定位异常主机。每颗活动指示灯按实时负载以泊松分布闪烁，2U 服务器六边形网罩后的双风扇随负载旋转，故障主机以琥珀色脉动提示；点击或向下拖动任一面板，设备就会沿伸缩导轨滑出抽屉，在顶盖屏幕上展示 Catmull-Rom 实时 CPU、内存与网络折线图及原地重启开关。

- **基础设施与托管机房看板**：数据中心、边缘节点、家庭实验室或本地机柜等重视物理槽位拓扑的场景。
- **故障排查与演练视图**：像抽屉一样拉出主机查看实时遥测趋势，并就地执行电源重启流程。
- **裸金属与监控产品展示页**：需要真实硬件触感交互与零分配渲染的控制台或官网演示区。

## 何时不用

- **大规模主机集群**：管理几十或上百台主机时，请使用 [Data grid](/arc/data-grid) 或 [Table](/arc/table)；物理机架最适合展示 4 到 12 台设备。
- **单一指标卡片**：不需要物理机架布局时，请使用 [Metric card](/arc/metric-card) 或 [Sparkline](/arc/sparkline)。
- **无物理槽位的云原生实例**：使用带状态徽章的普通列表即可，无需强行套用 1U/2U 机箱隐喻。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Visuals 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<ServerRack Title="Rack A2"
            Location="Amsterdam, hall 1"
            AutoOpenFault="true"
            Units="@(new ServerRackUnit[]
            {
                new() { Id = "edge-sw", Name = "edge-sw", Role = "Top of rack switch", Kind = ServerRackUnitKind.Switch, Load = 0.30, Network = 22 },
                new() { Id = "app-01", Name = "app-01", Role = "Checkout API", Load = 0.52, Memory = 0.61, Network = 1.8, UptimeDays = 12 },
                new() { Id = "app-02", Name = "app-02", Role = "Checkout API", Load = 0.49, Memory = 0.58, Network = 1.7, Status = ServerRackUnitStatus.Error, Issue = "Health check failing, 5xx rate at 22%" },
                new() { Id = "pg-01", Name = "pg-01", Role = "Postgres primary", Size = 2, Load = 0.66, Memory = 0.80, Network = 3.2 },
                new() { Id = "san-01", Name = "san-01", Role = "Backup storage", Kind = ServerRackUnitKind.Storage, Size = 2, Load = 0.14 }
            })" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var rack = new ServerRack
{
    Title = "Rack B4",
    Location = "Frankfurt, hall 2, row C",
    AutoOpenFault = true,
    OnPowerCycleRequested = e => Console.WriteLine($"正在重启 {e.Unit.Name}"),
    OnUnitStatusChanged = e => Console.WriteLine($"{e.UnitId}: {e.OldStatus} -> {e.NewStatus}"),
};
```

当 `Units` 与 `ItemsSource` 均未提供时，`ServerRack` 会默认加载一套 8 台设备的 11U 示例集群（`CreateDefaultUnits()`），其中 `api-03` 处于 `ServerRackUnitStatus.Error` 故障状态。

### 自定义集群与故障注入

通过 `Size` 自由组合 `1U` 与 `2U` 设备，用 `Kind` 切换面板布局（`Server`、`Switch` 或 `Storage`），并在运行时修改 `Status`（或调用 `SetUnitStatus`）触发指示灯抖动、状态胶囊震动、实时无障碍播报和恢复扫光。可将 `OnPowerCycleRequested` 与 `OnUnitStatusChanged` 对接到真实重启与告警接口。

<Demo name="Custom Cluster & Fault Injection" />

### 窄屏紧凑模式与减弱动效

可通过 `WidthHint`（或窄容器）测试 `480 px` 以下的紧凑布局自适应效果，并通过 `MotionLevelOverride` 验证 **Reduced** 或 **Off** 动效等级下的清晰切换与静态遥测展示。

<Demo name="Compact Narrow & Reduced Motion" />

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 单一 `UIClock` 帧循环统一驱动硬止挡抽屉弹簧、导轨卡扣闪光、动态高光、泊松指示灯闪烁、2U 风扇旋转以及滚动 Catmull-Rom 折线图，底层全部绘制在预烘焙纹理与缓存图层的 `DrawingSurface` 上，每帧零 DOM 重建。
- 向下拖动设备时面板 1:1 跟随指针，超过行程止挡后产生橡皮筋阻尼，松手后按甩动初速度无缝交接给弹簧。
- 电源重启（`RestartDuration` 默认 2800 ms，最小 800 ms）依次执行熄灯、风扇滑行停转、错峰全灯自检、启动闪烁，恢复在线时触发健康灯扩散光环、面板斜向扫光、整机架绿色波浪与顶部状态胶囊弹跳。
- 遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：**Full** 启用全部弹簧、指示灯闪烁、风扇旋转与恢复波浪；**Reduced** 以短促淡入淡出展开抽屉、保持灯光与风扇静止但仍刷新数值；**Off** 立即跳变到位。

| 变化 | Full | Reduced | Off |
| --- | --- | --- | --- |
| 抽屉展开 / 收回 | 硬止挡弹簧、伸缩导轨、手拧螺丝与机架微晃 | 短促透明度淡入淡出 | 立即到位 |
| 指示灯与风扇 | 随负载泊松闪烁与风扇旋转 | 灯光常亮，风扇静止 | 灯光常亮，风扇静止 |
| 迷你折线图 | 连续平滑滚动与错峰显现 | 直接显示，数值持续刷新 | 直接显示 |
| 电源重启 | 完整关机、自检、启动与恢复庆祝动效 | 执行重启状态流程，省略装饰位移 | 立即完成状态切换 |

## 无障碍与键盘

- 舞台区暴露带名称的分组（`Label`，默认取 `Title`），顶部状态胶囊通过礼貌型实时区域（`role="status"`、`aria-live="polite"`）播报故障、重启与恢复后的最新健康设备统计。
- 每台设备、前面板电源键以及展开后的顶盖重启按钮均支持 `Tab` 顺序聚焦；键盘聚焦时绘制统一焦点环并将该设备微微前移突出，鼠标点击不显示焦点环。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在机架设备、面板电源按钮及已展开顶盖的重启按钮间移动焦点。 |
| `ArrowUp` / `ArrowDown` | 在上下机架槽位之间移动焦点。 |
| `Home` / `End` | 跳到机架顶部第一台或底部最后一台设备。 |
| `Enter` / `Space` | 滑出或收回当前聚焦设备，或触发当前聚焦的电源按钮。 |
| `Escape` | 收回当前展开的设备抽屉并将焦点返回该设备。 |

## 响应式表现

- 设备高度、挂耳宽度、顶盖深度、机框厚度与手拧螺丝尺寸随容器宽度平滑缩放，最宽至 `640 px`。
- 宽度低于 `480 px` 时，1U 副标题隐藏、内边距收紧、读数框变窄，交换机 24 端口自动裁剪为两行；低于 `380 px` 时隐藏 1U 散热槽让位给主机标签。
- 舞台上下边缘自动裁切并淡出，展开底部设备触发镜头上移时绝不挤压周围页面布局。

## API 参考

`ServerRack` 的公开属性、事件与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Units` | `IReadOnlyList<ServerRackUnit>?` | `null` | 从上到下排列的设备列表；当 `Units` 与 `ItemsSource` 均为空时默认展示八台内置设备。 |
| `ItemsSource` | `IEnumerable<ServerRackUnit>?` | `null` | 可选的设备数据源（支持 `INotifyCollectionChanged` 集合变更监听）。 |
| `Title` | `string` | `"Rack B4"` | 显示在卡片顶部的机架名称标题。 |
| `Location` | `string?` | `"Frankfurt, hall 2, row C"` | 站点副标题，总高度 U 数会自动追加在末尾；设为空或 null 可隐藏。 |
| `OpenUnitId` | `string?` | `null` | 受控的当前展开抽屉设备标识，全部关闭时为 `null`。 |
| `DefaultOpenUnitId` | `string?` | `null` | 未设置 `OpenUnitId` 时入场后自动滑出的默认设备标识。 |
| `AutoOpenFault` | `bool` | `true` | 未指定展开设备时，是否在入场后自动滑出第一台故障设备。 |
| `RestartDuration` | `TimeSpan` | `2800 ms` | 模拟电源重启流程的总时长：关机、断电、全灯自检与启动（最小 `800 ms`）。 |
| `Speed` | `double` | `1.0` | 遥测动画倍率，影响指示灯闪烁频率、风扇转速与折线滚动速度。 |
| `IsPaused` | `bool` | `false` | 将遥测画面冻结在当前帧，同时保持抽屉展开、拖拽与重启交互可用。 |
| `Accent` | `Color?` | `null` | 可选强调色，覆盖活动指示灯、LCD 读数与折线图颜色（默认使用主题 `Series1`）。 |
| `Label` | `string?` | `null` | 机架分组的无障碍名称，默认取 `Title`。 |
| `HintText` | `string?` | `"Click a unit or drag it down to slide it out. Its power button restarts it."` | 舞台下方的交互说明文字；设为空或 null 可隐藏。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选的单实例动效等级覆盖。 |
| `WidthHint` | `float?` | `null` | 逻辑像素宽度提示，用于在窄屏或紧凑容器中触发响应式布局。 |
| `OnOpenUnitChanged` | `Action<ServerRackOpenUnitChangedEventArgs>?` | `null` | 设备抽屉展开、切换或关闭时调用。 |
| `OnPowerCycleRequested` | `Action<ServerRackPowerCycleEventArgs>?` | `null` | 通过面板按钮、顶盖按钮或 `PowerCycle(string)` 启动重启时调用。 |
| `OnUnitStatusChanged` | `Action<ServerRackUnitStatusChangedEventArgs>?` | `null` | 设备进入 `Restarting` 或恢复为 `Healthy` 时调用。 |
| `OnReady` | `Action<ServerRack>?` | `null` | 组件挂载后触发一次，返回实例以便命令式控制。 |
| `CurrentOpenUnitId` | `string?` | `—` | 当前展开抽屉的设备标识，全部关闭时为 `null`（只读）。 |
| `CurrentPowerDraw` | `double` | `—` | 当前平滑计算后的整机架总功耗 kW（只读）。 |
| `ActiveUnits` | `IReadOnlyList<ServerRackUnit>` | `—` | 当前渲染的活动设备列表（只读）。 |
| `Announcement` | `string?` | `—` | 最近一次生成的故障、重启或恢复礼貌型实时播报文本（只读）。 |
| `Class` | `string?` | `null` | 合并到根卡片容器上的额外 Tailwind/Arc 工具类。 |
| `Style` | `string?` | `null` | 合并到根卡片容器上的额外内联 CSS 声明。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性集合。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整物理弹簧、实时泊松指示灯闪烁、风扇旋转与重启庆祝波浪。 |
| `Reduced` | `1` | 减弱动效：抽屉以短淡入淡出切换，灯光与风扇保持静止但数值持续更新。 |
| `Off` | `2` | 关闭动效：抽屉与重启状态立即跳变到位。 |

### `ServerRackUnit`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 机架内设备唯一标识符；为空时回退使用 `Name`。 |
| `Name` | `string` | `""` | 显示在前面板上的主机短名称，例如 `"api-03"`。 |
| `Role` | `string?` | `null` | 显示在主机名下方的职责副标题。 |
| `Kind` | `ServerRackUnitKind` | `ServerRackUnitKind.Server` | 硬件前面板布局：`Server`、`Switch` 或 `Storage`。 |
| `Size` | `int` | `1` | 占用机架高度：`1`（1U）或 `2`（2U）。 |
| `Load` | `double` | `0.4` | 典型 CPU 负载（`[0, 1]`）。 |
| `Memory` | `double` | `0.5` | 典型内存占用率（`[0, 1]`）。 |
| `Network` | `double` | `2.0` | 典型网络吞吐量（Gb/s）。 |
| `Status` | `ServerRackUnitStatus` | `ServerRackUnitStatus.Healthy` | 当前运行状态（设为 `Error` 触发琥珀色脉冲与故障横幅）。 |
| `Issue` | `string?` | `null` | 当 `Status` 为 `Error` 时显示在顶盖屏幕上的故障原因摘要。 |
| `UptimeDays` | `double` | `30` | 机架首次挂载时的初始连续运行天数。 |

### `ServerRackUnitKind`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Server` | `0` | 1U 带横向散热槽服务器，或 2U 六边形网罩后带旋转双风扇的服务器。 |
| `Switch` | `1` | 配备 24 个 RJ45 端口及每端口活动指示灯的机柜顶部交换机。 |
| `Storage` | `2` | 配备 12 个热插拔硬盘位及每盘位活动指示灯的存储扩展柜。 |

### `ServerRackUnitStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Healthy` | `0` | 设备运行正常。 |
| `Error` | `1` | 设备报告故障：健康灯呈琥珀色脉冲闪烁，顶盖显示 `Issue`。 |
| `Restarting` | `2` | 设备正在执行电源重启流程（关机、断电、自检与启动）。 |

### `ServerRackOpenUnitChangedEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldUnitId` | `string?` | `—` | 此前展开的设备标识；若此前全部关闭则为 `null`。 |
| `NewUnitId` | `string?` | `—` | 新展开的设备标识；若全部关闭则为 `null`。 |

### `ServerRackPowerCycleEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Unit` | `ServerRackUnit` | `—` | 发起电源重启的机架设备实例。 |

### `ServerRackUnitStatusChangedEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `UnitId` | `string` | `—` | 状态发生变化的设备标识。 |
| `Unit` | `ServerRackUnit` | `—` | 状态发生变化的设备实例。 |
| `OldStatus` | `ServerRackUnitStatus` | `—` | 变更前的运行状态。 |
| `NewStatus` | `ServerRackUnitStatus` | `—` | 变更后的运行状态。 |

## 相关组件

- [Metric card](/arc/metric-card)：不依赖物理机架布局的单一 KPI 指标卡片。
- [Sparkline](/arc/sparkline)：用于行内展示遥测趋势的迷你折线图。
- [Data grid](/arc/data-grid)：适合数十上百台主机的表格资产清单。
- [Activity rings](/arc/activity-rings)：多目标完成度的同心圆环仪表。

## 源码

- `src/AwA.Arc.Special.Visuals/Data/ServerRack.cs`
- NuGet 包：`AwAUI.Arc.Special`
