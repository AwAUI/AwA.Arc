---
title: "物流跟踪"
summary: "包裹当前所在位置：预计送达时间、从下单到送达的五个状态步骤、绘有配送车辆位置的路线图，以及按时间倒序排列的扫描记录。"
---

<Demo name="Delivery tracker" />

## 何时使用

`DeliveryTracker` 在一个完整的卡片区块内回答“我的包裹到哪了？”。顶部展示承运商、动态预计送达时间、订单号徽章和阶段预览切换胶囊；中部通过五步进度条追踪 `Ordered` 到 `Delivered` 的全流程；自绘路线画布沿着三次贝塞尔曲线标出中转节点与当前配送车位置；底部时间线按从新到旧列出全部扫描记录。

- **商城或订阅平台的订单详情页**：让买家直观查看单个包裹的配送阶段与预计到达时间。
- **短信、邮件或推送通知落地页**：从物流提醒点开后即可一站式核对目的地、单号与历史扫描节点。
- **客服与售后工作台**：客服人员可快速核实各阶段扫描时间戳，并一键复制运单号。

## 何时不用

- **需要真实地图瓦片与经纬度逐段导航**：请使用 [Geo map](/arc/geo-map) 或 [Choropleth explorer](/arc/choropleth-explorer)；本组件中的路线为示意性矢量曲线。
- **同一订单拆分为多个包裹并行跟踪**：先用 [Table](/arc/table) 或 [Data grid](/arc/data-grid) 列出包裹列表，再为选中包裹打开单个 `DeliveryTracker`。
- **与物流无关的通用流程或动态**：请直接使用 [Stepper](/arc/stepper) 与 [Timeline](/arc/timeline)。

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

<DeliveryTracker OrderId="ARC-48291"
                 Carrier="Arc Express · Priority Air"
                 TrackingCode="1Z999AA10123456784"
                 Destination="742 Valencia St, San Francisco, CA"
                 InitialStage="3" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var tracker = new DeliveryTracker
{
    OrderId = "ARC-90412",
    Carrier = "Larkpost · Two-Day Ground",
    TrackingCode = "LP-8840-2910-441",
    Destination = "410 Terry Ave N, Seattle, WA",
    InitialStage = 2,
    Scans =
    [
        new("Arrived at regional sortation hub", "Portland, OR", "Today, 7:15 AM", 2, IsMilestone: true),
        new("Departed fulfillment facility", "Reno, NV", "Yesterday, 6:40 PM", 2),
        new("Packed & sealed", "Fulfillment Center #4", "Yesterday, 1:10 PM", 1, IsMilestone: true),
        new("Order confirmed & label printed", "Online Store", "Mon, 9:05 AM", 0, IsMilestone: true),
    ],
};
```

### 结构与阶段状态

1. **顶部标题栏**：展示包裹图标、`"Delivery tracker"` 标题与副标题，右侧显示当前阶段状态 `Badge`（派送中为 `Accent`，已签收为 `Success`，其余阶段为 `Default`）及描边订单号 `#OrderId`。
2. **到达时间与阶段切换栏**：左侧显示 `Carrier` 与随阶段变化的预计送达文案（例如第 `3` 阶段为 `"Arriving today by 4:30 PM"`，第 `4` 阶段为 `"Delivered · Today at 2:18 PM"`），右侧提供五个阶段胶囊按钮（`Ordered`、`Packed`、`Shipped`、`Out for Delivery`、`Delivered`）。
3. **五步流程条**：内嵌与当前阶段同步的 `Stepper`，点击任意步骤节点即可切换预览阶段并同步刷新路线和扫描列表。
4. **矢量路线卡片**：通过 `DrawingSurface` 绘制从始发站到目的地的三次贝塞尔路线、五个阶段圆点及当前进度光晕标记，并附带路线百分比、收货地址 `Destination` 与运单号 `CopyButton`。
5. **倒序扫描历史**：筛选出所有 `StageIndex <= stage` 的 `Scans` 记录渲染在 `Timeline` 中，最新一条根据是否已送达自动高亮为 `TimelineTone.Accent` 或 `TimelineTone.Success`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`

## 动效

- 切换阶段会更新 `DrawingSurface` 的 `PaintVersion`、`Stepper` 状态与过滤后的 `Timeline`，并自动继承 `Stepper`、`Badge`、`CopyButton` 及胶囊按钮对 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）的响应。
- 在 **Reduced** 模式下，卡片与按钮过渡退化为 `120ms` 透明度渐变；在 **Off** 模式下，所有状态立即切换。

## 无障碍与键盘

- **状态播报**：通过 `Stepper` 或阶段胶囊切换状态时，会更新 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），向屏幕阅读器播报当前所处的配送阶段。
- **运单号复制**：运单号旁内置键盘可达的 `CopyButton`，复制成功后按钮文案由 `"Copy"` 切换为 `"Copied"`。
- **键盘导航**：使用 `Tab` / `Shift+Tab` 可依次聚焦阶段切换胶囊、`Stepper` 步骤节点与运单号 `CopyButton`，按 `Enter` 或 `Space` 激活当前控件。

## API 参考

`DeliveryTracker` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OrderId` | `string` | `"ARC-48291"` | 显示在标题栏右侧描边徽章中的订单编号（自动添加 `#` 前缀）。 |
| `Carrier` | `string` | `"Arc Express · Priority Air"` | 显示在预计送达标题上方的承运商与运输方式说明。 |
| `TrackingCode` | `string` | `"1Z999AA10123456784"` | 显示在路线图下方等宽字体区域的运单号，附带 `CopyButton`。 |
| `Destination` | `string` | `"742 Valencia St, San Francisco, CA"` | 路线图下方定位图标旁展示的收货地址。 |
| `InitialStage` | `int` | `3` | 初始阶段索引（`0` 为 Ordered 至 `4` 为 Delivered），会自动限制在 `0..4` 范围内。 |
| `Scans` | `IReadOnlyList<DeliveryScanEvent>?` | `null` | 按时间倒序排列的扫描记录列表；为 `null` 或空时使用内置的 7 条示例记录。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `DeliveryScanEvent`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 时间线中显示的扫描事件主标题。 |
| `Location` | `string` | `—` | 扫描发生地点或转运中心名称。 |
| `Timestamp` | `string` | `—` | 展示在事件右侧的格式化日期与时间文本。 |
| `StageIndex` | `int` | `—` | 该记录所属的阶段索引（`0..4`），仅当不超过当前阶段时显示。 |
| `IsMilestone` | `bool` | `false` | 为 `true` 时使用 `ArcIcons.Package` 图标，否则使用 `ArcIcons.CircleDot`。 |

## 相关组件

- [Wallet card](/arc/wallet-card)：支付卡组件，支持冻结结霜、卡号显隐复制、月度限额与近期交易。
- [Seat map](/arc/seat-map)：交互式场馆选座图，带价格档位图例、上限控制与费用明细。
- [Turntable viewer](/arc/turntable-viewer)：48 帧 360° 玻璃音箱旋转展示卡片，支持拖拽惯性与材质切换。
- [Stepper](/arc/stepper)：可独立用于各类线性步骤流程的步骤条组件。
- [Timeline](/arc/timeline)：用于展示按时间排列的历史记录时间线组件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/DeliveryTracker.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
