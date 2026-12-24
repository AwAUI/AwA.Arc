---
title: "工作流画布"
summary: "交互式节点流程图编辑器，支持类型化端口、贝塞尔/正交/直线连线、运行脉冲动画、小地图、缩放控件、分层自动排布、框选、剪贴板与撤销/重做。"
---

<Demo name="AI Agent Orchestration Pipeline" />

## 何时使用

`WorkflowCanvas` 提供可平移、可缩放的节点流程图画布，用于编排和监视多步骤自动化流程、数据流水线与 AI 智能体编排有向无环图（DAG）。它由保留式 `DrawingSurface` 矢量网格与连线图层以及交互式 `WorkflowNodeCard` 组成，开箱支持端口拖拽连线、环路与端口类型校验、网格吸附拖动、框选、剪贴板序列化及事务化撤销/重做。

- **AI 智能体与自动化流程编排器**：让用户通过命名 `WorkflowPort` 连接触发器、大模型节点、工具调用与条件分支，并自动拦截非法连接与环路。
- **实时流水线监控与历史回放**：通过 `AnimateRunningEdges` 在运行中的连线上播放流动脉冲，并用 `WorkflowNodeState`（`Idle`、`Running`、`Succeeded`、`Failed`、`Skipped`、`Warning`）呈现各节点执行状态。
- **大型有向无环图浏览**：在 `Overlay` 中叠加 `WorkflowZoomControls` 与 `WorkflowMinimap`，流畅浏览包含数百个节点的复杂拓扑图。
- **动态生成流程的自动排布**：对于未手动指定坐标的动态工作流，调用 `WorkflowAutoLayout` 按 `LeftToRight` 或 `TopToBottom` 方向自动分层排布。

## 何时不用

- **无分支的简短线性向导**：请使用 [步骤条](/arc/stepper)。
- **按时间顺序排列的扁平事件流**：请使用 [时间线](/arc/timeline) 或 [智能体时间线](/arc/agent-timeline)。
- **以清单文本形式编辑与勾选的智能体计划**：请使用 [智能体计划](/arc/agent-plan)。
- **展示各阶段之间流量占比的分析图**：请使用 [桑基图](/arc/sankey-flow)。

## 用法

安装 `AwAUI.Arc.Workflow`，并在应用启动时注册 Arc 主题令牌与工作流控件：

```bash
dotnet add package AwAUI.Arc.Workflow
```

```csharp
ArcTheme.Register();
AwA.Arc.Workflow.ArcWorkflowControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

将 `WorkflowGraph` 绑定到 `<WorkflowCanvas />`，并在 `Overlay` 中放置 `WorkflowZoomControls` 或 `WorkflowMinimap`：

```xml
@using AwA.Arc.Workflow

<div class="relative h-[500px] w-full overflow-hidden rounded-panel border border-border">
    <WorkflowCanvas Graph="@_graph"
                    EdgeStyle="@WorkflowEdgeStyle.Bezier"
                    GridStyle="@WorkflowGridStyle.Dots"
                    LayoutDirection="@WorkflowLayoutDirection.LeftToRight"
                    SnapToGrid="true"
                    OnEdgeConnected="@HandleEdgeConnected"
                    OnSelectionChanged="@HandleSelectionChanged">
        <Overlay>
            <WorkflowZoomControls />
            <WorkflowMinimap />
        </Overlay>
    </WorkflowCanvas>
</div>
```

### 编程式 C# 用法

创建 `WorkflowGraph`，添加带端口的 `WorkflowNode`，建立连接后将画布与角落辅助控件一同挂载：

```csharp
using AwA.Arc.Workflow;

var graph = new WorkflowGraph
{
    AllowCycles = false,
    EnforcePortDataTypes = true,
};

var trigger = new WorkflowNode { Id = "trigger", Title = "Webhook Trigger", Kind = "trigger", X = 40, Y = 120 };
var agent = new WorkflowNode { Id = "agent", Title = "Planner Agent", Kind = "action", State = WorkflowNodeState.Running, X = 300, Y = 120 };
graph.AddNode(trigger);
graph.AddNode(agent);
graph.TryConnect(trigger.Id, null, agent.Id, null, out _);

var canvas = new WorkflowCanvas
{
    Graph = graph,
    GridStyle = WorkflowGridStyle.Dots,
    EdgeStyle = WorkflowEdgeStyle.Bezier,
    LayoutDirection = WorkflowLayoutDirection.LeftToRight,
};
canvas.Overlay =
[
    new WorkflowZoomControls { Target = canvas },
    new WorkflowMinimap { Target = canvas },
];
```

### 交互、连线草稿与事务历史

- **平移、缩放与框选**：在空白画布拖动画布平移（设置 `MarqueeOnDrag="true"` 或按住 `Shift` 拖拽触发框选），通过滚轮或双指在 `MinZoom`（`0.25`）与 `MaxZoom`（`2.5`）之间缩放，或调用 `FitToView()`、`ZoomIn()`、`ZoomOut()`。
- **端口连线与校验**：从端口拖出连线时会自动吸附屏幕容差内兼容的目标端口（由 `WorkflowGraph.CanConnect` 校验 `EnforcePortDataTypes` 与 `AllowCycles`），连线完成后触发 `OnEdgeConnected`。
- **撤销/重做与剪贴板**：`WorkflowGraph.History` 自动记录移动、删除、连线与粘贴操作（默认保留 100 步），可调用 `Undo()`、`Redo()`、`CopySelection()`、`PasteSelection()` 与 `DuplicateSelection()`。
- **锁定与自定义节点内容**：设置 `IsLocked="true"`（或单个节点的 `WorkflowNode.IsLocked`）可禁止编辑同时保持选中与平移缩放；传入 `NodeContentRenderer` 可向 `WorkflowNodeCard` 内部注入任意 AwAUI 控件。

## 结构与状态

1. **矢量背景网格层**（`DrawingSurface`）：按当前 `Zoom` 与 `GridSize` 绘制 `Dots` 点阵、`Lines` 网格线或 `None` 空白背景。
2. **连线与箭头层**（`DrawingSurface`）：绘制 `Bezier`、`Orthogonal` 或 `Straight` 连线、方向箭头、中点 `Label` 标签、拖拽草稿线、框选矩形，以及运行中连线的流动脉冲。
3. **世界坐标节点层**：在世界坐标系中定位 `WorkflowNodeCard`，显示命名输入/输出端口（`ShowPortLabels`）、执行状态徽标（`Idle`、`Running`、`Succeeded`、`Failed`、`Skipped`、`Warning`）与可选 `NodeContentRenderer`。
4. **浮层控件层**（`Overlay`）：托管订阅了 `SceneChanged` 的 `WorkflowZoomControls` 与 `WorkflowMinimap`。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到画布视口根节点，`Rest` 通过 `[CaptureUnmatchedAttributes]` 透传未匹配属性。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

开启 `AnimateRunningEdges` 时，`WorkflowCanvas` 以约 30 fps 驱动 `Running` 或 `IsAnimated` 连线上的流光指示器；开启 `SnapToGrid` 时拖动节点松手会自动对齐 `GridSize` 网格。遵循 `ArcThemeManager.MotionLevel`：**Full** 播放流动脉冲与过渡，**Reduced** 减弱动效，**Off** 立即呈现静态结果。

## 无障碍与键盘

- 节点卡片与连线在颜色之外均配有清晰的选中边框与状态图形徽标，不依赖单一颜色传达执行结果。
- 建议通过 `Rest` 为画布设置描述流程用途的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Ctrl+Z` / `Ctrl+Shift+Z`（或 `Ctrl+Y`） | 撤销或重做最近一次图编辑事务（macOS 下使用 `⌘`）。 |
| `Ctrl+C` / `Ctrl+V` / `Ctrl+D` | 复制、粘贴或原地克隆选中节点及其内部连线。 |
| `Ctrl+A` | 全选 `Graph` 中的所有节点与连线。 |
| `Ctrl+0` | 将整个工作流自适应缩放并居中至视口（`FitToView`）。 |
| `+` / `-` | 当 `IsPanZoomEnabled` 为 `true` 时按 `ZoomStep` 放大或缩小。 |
| `Delete` / `Backspace` | 删除未锁定的选中节点与选中连线。 |
| `Escape` | 取消进行中的拖拽、连线或框选交互，或清空当前选中状态。 |

## 响应式与性能说明

- **保留式画布分层**：网格点阵/线条与所有连线均通过批量 `Point` / `LineSegment` 缓冲绘制在独立 `DrawingSurface` 上，数百节点的平移动作与缩放依然流畅。
- **坐标变换工具**：使用 `WorldToScreen`、`ScreenToWorld` 与 `GetVisibleWorldRect` 可在外部工具栏或拖放处理器中精确换算世界与屏幕坐标。

## API 参考

`WorkflowCanvas` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AnimateRunningEdges` | `bool` | `true` | 为 `Running` 或 `IsAnimated` 的连线播放流动方向脉冲动画。 |
| `Clipboard` | `WorkflowClipboard?` | `null` | 复制/粘贴/克隆快捷键使用的剪贴板实例（默认 `WorkflowClipboard.Shared`）。 |
| `EdgeStyle` | `WorkflowEdgeStyle` | `WorkflowEdgeStyle.Bezier` | 默认连线路径风格（`Bezier`、`Orthogonal` 或 `Straight`）。 |
| `Graph` | `WorkflowGraph?` | `null` | 包含类型化端口、环路校验、剪贴板与事务历史的可变图模型。 |
| `GridSize` | `double` | `20` | 背景网格间距及网格吸附步长（世界单位）。 |
| `GridStyle` | `WorkflowGridStyle` | `WorkflowGridStyle.Dots` | 背景网格样式（`Dots`、`Lines` 或 `None`）。 |
| `IsLocked` | `bool` | `false` | 为 `true` 时禁止交互式拖拽、连线、删除与粘贴编辑。 |
| `IsPanZoomEnabled` | `bool` | `true` | 是否允许通过指针拖拽与滚轮缩放平移画布。 |
| `LayoutDirection` | `WorkflowLayoutDirection` | `WorkflowLayoutDirection.LeftToRight` | 默认端口朝向与 `AutoArrange` 的主流动方向。 |
| `MarqueeOnDrag` | `bool` | `false` | 为 `true` 时在空白画布左键拖拽直接启动框选而非平移（按住 `Shift` 始终可切换）。 |
| `MaxZoom` | `double` | `2.5` | 允许的最大缩放倍率。 |
| `MinZoom` | `double` | `0.25` | 允许的最小缩放倍率。 |
| `ShowPortLabels` | `bool` | `false` | 在节点卡片的命名端口旁显示浮动文字标签。 |
| `SnapToGrid` | `bool` | `false` | 拖动或自动排布节点时吸附到 `GridSize` 的整数倍坐标。 |
| `ZoomStep` | `double` | `0.15` | `ZoomIn` 与 `ZoomOut` 使用的缩放增量比例。 |
| `Overlay` | `NodeList?` | `null` | 可选浮层子节点（例如 `WorkflowMinimap` 或 `WorkflowZoomControls`）。 |
| `NodeContentRenderer` | `Func<WorkflowNode, Node?>?` | `null` | 注入到每个 `WorkflowNodeCard` 内部的可选自定义内容渲染器。 |
| `OnEdgeClick` | `Action<WorkflowEdge>?` | `null` | 点击连线时触发的回调。 |
| `OnEdgeConnected` | `Action<WorkflowEdge>?` | `null` | 通过拖拽端口交互式创建新连线时触发的回调。 |
| `OnNodeClick` | `Action<WorkflowNode>?` | `null` | 点击节点卡片时触发的回调。 |
| `OnNodeDoubleClick` | `Action<WorkflowNode>?` | `null` | 双击节点卡片时触发的回调。 |
| `OnSelectionChanged` | `Action<IReadOnlyList<WorkflowNode>, IReadOnlyList<WorkflowEdge>>?` | `null` | 节点或连线选中集合发生变化时触发的回调。 |
| `OnViewportChanged` | `Action<double, Point>?` | `null` | 缩放倍率或平移偏移量发生变化时触发的回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |
| `EffectiveLocked` | `bool` | `false` | 只读属性，返回综合 `IsLocked` 与 `ToggleLock()` 后的实际锁定状态。 |
| `Offset` | `Point` | `(0, 0)` | 只读属性，返回世界原点 `(0, 0)` 在屏幕上的 `Point` 偏移量。 |
| `PanX` | `double` | `0` | 只读属性，世界原点在屏幕上的水平平移量。 |
| `PanY` | `double` | `0` | 只读属性，世界原点在屏幕上的垂直平移量。 |
| `ViewportSize` | `Size` | `800×500` | 当前视口逻辑像素尺寸（首次布局前默认 `800×500`）。 |
| `Zoom` | `double` | `1.0` | 只读属性，当前被限制在 `[MinZoom, MaxZoom]` 区间内的缩放倍率。 |

## 配套类型

### `WorkflowClipboard`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Current` | `WorkflowClipboardData?` | `—` | 最近一次复制或剪切的图片段数据载荷。 |
| `HasData` | `bool` | `—` | 当 `Current` 包含可供粘贴的节点或连线时为 true。 |

### `WorkflowClipboardData`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Format` | `string` | `—` | 剪贴板载荷的序列化格式标识。 |
| `Version` | `int` | `—` | 序列化载荷的模式版本号。 |
| `Nodes` | `List<WorkflowNodeDto>` | `—` | 复制到剪贴板的节点序列化快照列表。 |
| `Edges` | `List<WorkflowEdgeDto>` | `—` | 连接复制节点的连线序列化快照列表。 |
| `IsEmpty` | `bool` | `—` | `Nodes` 为空时为 true。 |

### `WorkflowEdge`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | `WorkflowGraph` 内的唯一连线标识符。 |
| `SourceNodeId` | `string` | `—` | 上游源 `WorkflowNode` 的标识符。 |
| `SourcePortId` | `string?` | `—` | 源节点上的可选输出端口标识符。 |
| `TargetNodeId` | `string` | `—` | 下游目标 `WorkflowNode` 的标识符。 |
| `TargetPortId` | `string?` | `—` | 目标节点上的可选输入端口标识符。 |
| `Label` | `string?` | `—` | 显示在连线中点附近的可选文本标签。 |
| `Style` | `WorkflowEdgeStyle?` | `—` | 可选的单条连线路由风格覆写（为 `null` 时继承画布 `EdgeStyle`）。 |
| `IsAnimated` | `bool` | `—` | 为 `true` 时沿连线显示流动脉冲动画。 |
| `IsSelected` | `bool` | `—` | 该连线当前是否处于选中状态。 |
| `State` | `WorkflowNodeState` | `—` | 该连线的执行或校验状态。 |

### `WorkflowEdgeDto`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 可序列化的连线标识符。 |
| `SourceNodeId` | `string` | `—` | 序列化后的源节点标识符。 |
| `SourcePortId` | `string?` | `—` | 序列化后的可选源端口标识符。 |
| `TargetNodeId` | `string` | `—` | 序列化后的目标节点标识符。 |
| `TargetPortId` | `string?` | `—` | 序列化后的可选目标端口标识符。 |
| `Label` | `string?` | `—` | 序列化后的中点连线标签。 |
| `Style` | `WorkflowEdgeStyle?` | `—` | 序列化后的单条连线路由风格覆写。 |
| `IsAnimated` | `bool` | `—` | 序列化后的流动脉冲动画标志。 |
| `State` | `WorkflowNodeState` | `—` | 序列化后的连线执行状态。 |

### `WorkflowEdgeStyle`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Bezier` | `0` | 沿端口法线平滑进出的三次贝塞尔曲线。 |
| `Orthogonal` | `1` | 带轻微圆角的直角正交折线路由。 |
| `Straight` | `2` | 两端点之间的直接直线段。 |

### `WorkflowGraph`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<WorkflowNode>` | `—` | 工作流图中的有序节点集合。 |
| `Edges` | `IReadOnlyList<WorkflowEdge>` | `—` | 工作流图中的有序有向连线集合。 |
| `History` | `WorkflowHistory` | `—` | 绑定到该图的撤销/重做历史管理器。 |
| `AllowCycles` | `bool` | `false` | 为 `false`（默认）时，`CanConnect` 会拒绝形成环路的连接。 |
| `EnforcePortDataTypes` | `bool` | `true` | 为 `true`（默认）时，`CanConnect` 会校验端口 `DataType` 兼容性。 |
| `IconRegistry` | `Func<string, SvgDocument>?` | `null` | 在 JSON 导入与粘贴时将 `IconKey` 还原为 `SvgDocument` 的查找回调。 |
| `Version` | `int` | `—` | 每次结构、坐标或选中状态变更时单调递增的版本号。 |
| `SelectedNodes` | `IReadOnlyList<WorkflowNode>` | `—` | 返回当前所有被选中的节点列表。 |
| `SelectedEdges` | `IReadOnlyList<WorkflowEdge>` | `—` | 返回当前所有被选中的连线列表。 |

### `WorkflowGridStyle`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Dots` | `0` | 随视口缩放的规则点阵背景。 |
| `Lines` | `1` | 规则正交网格线背景。 |
| `None` | `2` | 无网格标记的纯色画布背景。 |

### `WorkflowHistory`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsEnabled` | `bool` | `true` | 是否将编辑操作记入撤销栈。 |
| `MaxEntries` | `int` | `100` | 历史栈最多保留的撤销条目数量。 |
| `CanUndo` | `bool` | `—` | 存在至少一条可撤销记录时为 true。 |
| `CanRedo` | `bool` | `—` | 存在至少一条可重做记录时为 true。 |
| `UndoCount` | `int` | `—` | 当前可撤销步数。 |
| `RedoCount` | `int` | `—` | 当前可重做步数。 |
| `IsInTransaction` | `bool` | `—` | 当前是否处于已开启的批量编辑事务中。 |
| `NextUndoLabel` | `string?` | `—` | 下一个可撤销事务的描述标签。 |
| `NextRedoLabel` | `string?` | `—` | 下一个可重做事务的描述标签。 |

### `WorkflowLayoutDirection`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `LeftToRight` | `0` | 节点按从左到右方向水平展开。 |
| `TopToBottom` | `1` | 节点按从上到下方向垂直展开。 |

### `WorkflowNode`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | `WorkflowGraph` 内的唯一节点标识符。 |
| `Title` | `string` | `—` | 显示在节点卡片顶部的主标题。 |
| `Subtitle` | `string?` | `—` | 显示在 `Title` 下方的副标题或状态详情。 |
| `Kind` | `string?` | `—` | 语义化节点种类（例如 `"trigger"`、`"action"`、`"condition"`）。 |
| `Category` | `string?` | `—` | 可选的展示分类或分组标签。 |
| `Icon` | `SvgDocument?` | `—` | 渲染在节点头部的可选矢量图标。 |
| `IconKey` | `string?` | `—` | 跨 JSON 导入导出保留的可序列化图标键名。 |
| `X` | `double` | `—` | 世界坐标系左边界横坐标。 |
| `Y` | `double` | `—` | 世界坐标系上边界纵坐标。 |
| `Width` | `double` | `—` | 节点卡片宽度（世界单位）。 |
| `Height` | `double` | `—` | 节点卡片高度（世界单位）。 |
| `State` | `WorkflowNodeState` | `—` | 节点当前的执行或校验状态。 |
| `Ports` | `List<WorkflowPort>` | `—` | 附着在该节点上的输入/输出端口列表。 |
| `Data` | `object?` | `—` | 关联的进程内任意业务载荷（不随 JSON 序列化）。 |
| `Metadata` | `Dictionary<string, string>` | `—` | 跨复制粘贴与 JSON 导入导出保留的字符串键值元数据。 |
| `IsLocked` | `bool` | `—` | 为 `true` 时禁止交互式拖动与删除该节点。 |
| `IsSelected` | `bool` | `—` | 该节点当前是否处于选中状态。 |
| `Bounds` | `Rect` | `—` | 由 `X`、`Y`、`Width`、`Height` 推导出的世界空间矩形边界。 |
| `Center` | `Point` | `—` | 节点卡片在世界空间中的中心点坐标。 |

### `WorkflowNodeDto`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 可序列化的唯一节点标识符。 |
| `Title` | `string` | `—` | 可序列化的节点主标题。 |
| `Subtitle` | `string?` | `—` | 可序列化的可选节点副标题。 |
| `Kind` | `string?` | `—` | 可序列化的语义节点种类。 |
| `Category` | `string?` | `—` | 可序列化的分类标签。 |
| `IconKey` | `string?` | `—` | 供 `WorkflowGraph.IconRegistry` 还原图标的序列化键名。 |
| `X` | `double` | `—` | 序列化后的世界横坐标。 |
| `Y` | `double` | `—` | 序列化后的世界纵坐标。 |
| `Width` | `double` | `—` | 序列化后的卡片宽度（世界单位）。 |
| `Height` | `double` | `—` | 序列化后的卡片高度（世界单位）。 |
| `State` | `WorkflowNodeState` | `—` | 序列化后的节点执行状态。 |
| `IsLocked` | `bool` | `—` | 序列化后的单节点锁定标志。 |
| `Ports` | `List<WorkflowPortDto>?` | `—` | 序列化后的节点端口列表。 |
| `Metadata` | `Dictionary<string, string>?` | `—` | 序列化后的字符串元数据字典。 |

### `WorkflowNodeState`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 流程尚未运行时的默认静息状态。 |
| `Running` | `1` | 节点正在执行中，触发连线流动脉冲动画。 |
| `Succeeded` | `2` | 节点已成功执行完成。 |
| `Failed` | `3` | 节点执行出错并以危险状态高亮提示。 |
| `Skipped` | `4` | 节点因未走到的分支而被跳过。 |
| `Warning` | `5` | 节点执行完成或暂停时附带非致命告警。 |

## 相关组件

- [步骤条](/arc/stepper)：无分支连线的直线式分步向导。
- [智能体计划](/arc/agent-plan)：可编辑的 AI 智能体任务清单视图。
- [智能体时间线](/arc/agent-timeline)：按单一时间轴回放多智能体运行轨迹。
- [桑基图](/arc/sankey-flow)：展示各阶段之间流量分布的比例图。
- [停靠布局](/arc/dock-layout)：常用于托管 `WorkflowCanvas` 编辑器的 IDE 级停靠工作区。

## 源码

- `src/AwA.Arc.Workflow/WorkflowCanvas.cs`
- NuGet 包：`AwAUI.Arc.Workflow`
