---
title: "组织架构图"
summary: "层级式组织架构图组件，支持自上而下与从左到右布局、自定义节点模板、搜索高亮、平移缩放适配、防环路拖拽调整汇报关系以及 XML 转义的 SVG 导出。"
---

<Demo name="Interactive org hierarchy" />

## 何时使用

`OrgChart` 使用正交折线连线展示多级组织汇报结构，支持按节点折叠/展开子树并显示下属人数角标、实时搜索匹配高亮、画布平移/缩放/自适应视口、带环路拦截的拖拽改挂以及 XML 转义 SVG 导出。开发者可通过 `RenderNode` 结合 `OrgNodeContext` 渲染头像、职级徽章以及拖拽目标合法性反馈。

- **公司与部门汇报关系图**：在 `TopToBottom`（自上而下）或 `LeftToRight`（从左到右）方向下展示高管、部门负责人与成员，折叠节点时自动显示 `+{DescendantCount}` 汇总角标。
- **交互式组织架构调整**：开启 `AllowReparent = true` 后可将成员拖拽到新主管卡片上，由 `OrgChartEngine.ValidateReparent` 拦截自挂载与子孙环路并触发 `OnReparentRejected`。
- **大型组织人员定位**：通过 `SearchQuery` 或工具栏搜索框实时筛选并高亮匹配的成员卡片。
- **文档与汇报矢量导出**：调用 `ExportSvg()` 或点击工具栏 **SVG** 按钮生成带 XML 安全转义的独立矢量图并通过 `OnExportSvg` 输出。

## 何时不用

- **无需树形连线的可筛选人员花名册**：更关注按部门/角色列表筛选与联系方式时，请使用[团队名录](/arc/team-directory)。
- **支持 `F2` 行内改名与撤销重做的自由脑图**：请使用[思维导图](/arc/mind-map)。
- **导航栏内的紧凑缩进树形列表**：请使用[树形视图](/arc/tree-view)。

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

<OrgChart Nodes="@_nodes"
          Orientation="OrgChartOrientation.TopToBottom"
          AllowReparent="true"
          SearchQuery="@_query"
          Height="420"
          OnReparent="@HandleReparent"
          OnNodeSelect="@HandleSelect" />

@code {
    string _query = "";

    readonly OrgNode[] _nodes =
    [
        new("ceo", null, "Alice Chen", "首席执行官", Badge: "高管"),
        new("vp-eng", "ceo", "Bob Patel", "工程副总裁", Badge: "研发"),
        new("vp-des", "ceo", "Eve Novak", "设计负责人", Badge: "设计"),
        new("em", "vp-eng", "Carol Kim", "平台团队负责人"),
        new("ic", "em", "Dan Rivera", "资深工程师"),
    ];

    void HandleReparent(OrgReparentEvent e) { }
    void HandleSelect(OrgNode? node) { }
}
```

### C# 代码用法

```csharp
using AwA.Arc.Planning;
using AwAUI.UI;

var org = new OrgChart
{
    Nodes = nodes,
    Orientation = OrgChartOrientation.LeftToRight,
    AllowReparent = true,
    Height = 500.0,
    RenderNode = (node, ctx) => new Div
    {
        Class = "flex items-center gap-2 min-w-0",
        Children =
        [
            new Avatar { Fallback = node.AvatarInitials ?? node.Title[..1], Size = AvatarSize.Small },
            new Div
            {
                Class = "flex flex-col min-w-0",
                Children =
                [
                    new Text(node.Title) { Class = "text-xs font-semibold text-foreground truncate" },
                    new Text(node.Subtitle ?? "") { Class = "text-[11px] text-secondary truncate" },
                ],
            },
        ],
    },
    OnReparentRejected = res => Console.WriteLine($"操作被拦截: {res.ErrorReason}"),
};
```

## 结构与状态

`OrgChart` 由搜索/缩放工具栏与交互式画布舞台（`[data-slot="arc-orgchart-stage"]`）组成，舞台内部叠加正交 SVG 连线层和节点卡片（`[data-slot="arc-orgchart-node"]`）：

1. **工具栏**：提供 `"Search org chart..."` 实时搜索 `Input`、`−` / `+` 缩放按钮与百分比读数、**Fit**（`FitToView()`）按钮和 **SVG**（`ExportSvg()`）导出按钮。
2. **正交连线层**：在 `aria-hidden="true"` 的 `Svg` 叠加层中绘制直角折线 `<path>`（`TopToBottom` 模式在垂直中点折弯，`LeftToRight` 模式在水平中点折弯）。
3. **节点卡片**：渲染自定义 `RenderNode(OrgNode, OrgNodeContext)` 或默认堆叠内容（`Title`、可选 `Subtitle` 与 `Badge`）；当 `HasChildren` 为 `true` 时在底部显示折叠胶囊按钮（`[data-slot="arc-orgchart-toggle"]`），标明 `−` 或 `+{DescendantCount}`。

### 交互状态

- **搜索匹配（`IsSearchMatch`）**：匹配当前搜索关键字的卡片以 `--arc-accent` 边框、浅色强调底色与 `--arc-focus-ring` 高亮显示。
- **合法与非法放置目标**：拖拽节点悬停在合法新上级上时显示 `FocusRing`（`IsDropTarget`）；悬停在自身或下属子孙节点上时显示 `--arc-danger` 警示框（`IsInvalidDropTarget`），松手后拦截并触发 `OnReparentRejected`。
- **已折叠（`IsCollapsed`）**：隐藏下属子树，在折叠胶囊上显示 `+{DescendantCount}`，并设置 `aria-expanded="false"`。
- **禁止调级（`AllowReparent = false`）**：禁止拖拽改挂与 `TryReparentNode`，同时保留平移、缩放、搜索、折叠与节点选中。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`OrgChart` 与 `AwAUI.Arc.Planning` 引用的语义令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`、`--arc-surface-raised`

## 动效

- 画布平移（`PanX`、`PanY`）与缩放（`Zoom`，范围 `0.25..2.5`）在指针拖动与滚轮缩放时直接更新世界坐标容器变换。
- 工具栏按钮遵循 `ArcThemeManager.MotionLevel`，在 **Reduced** 或 **Off** 模式下由 `arc-planning.css` 关闭按钮过渡。

## 无障碍与键盘

- **语义角色**：根容器暴露 `role="tree"` 与 `aria-label`（取自 `AriaLabel`，默认 `"Organization chart"`）；每个节点卡片暴露 `role="treeitem"`、`TabIndex="0"`，有子节点时设置 `aria-expanded="true|false"`；连接线 SVG 标记 `aria-hidden="true"`。
- **实时播报**：调级成功或因环路被拦截时，通过 `[data-slot="arc-planning-announcer"]`（`role="status"`、`aria-live="polite"`）播报详细反馈。
- **按钮标签**：缩放、适配、SVG 导出及节点折叠开关（`"Expand {Title}"` / `"Collapse {Title}"`）均具备明确的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次在搜索输入框、缩放/适配/SVG 工具栏按钮与可聚焦 `treeitem` 节点卡片间切换焦点。 |
| `Enter` / `Space` | 激活当前聚焦的工具栏按钮或节点展开/折叠开关。 |

## 响应式与性能说明

- **响应式**：`FitToView` 读取舞台渲染矩形 `BoundingRect` 并计算缩放比例（限制在 `0.25..1.5`），四周预留 `48px` 内边距以适应不同面板尺寸。
- **性能**：`OrgChartEngine.ComputeLayout` 采用单次整洁树排版算法（默认节点宽高 `188 × 68`），`ExportSvg()` 通过 `PlanningParts.EscapeXml` 对所有节点文本进行 XML 转义。

## API 参考

`OrgChart` 的公开属性、只读状态与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<OrgNode>?` | `null` | 通过 `ParentId` 建立汇报关系的层级节点列表。 |
| `RenderNode` | `Func<OrgNode, OrgNodeContext, Node>?` | `null` | 可选自定义节点模板，接收 `OrgNode` 与计算后的 `OrgNodeContext`。 |
| `Orientation` | `OrgChartOrientation` | `OrgChartOrientation.TopToBottom` | 树形排版方向（`TopToBottom` 或 `LeftToRight`）。 |
| `SearchQuery` | `string?` | `null` | 受控传入的搜索关键词，用于高亮匹配节点。 |
| `SelectedNodeId` | `string?` | `null` | 受控传入的当前选中节点 ID。 |
| `AllowReparent` | `bool` | `true` | 是否允许防环路拖拽改挂和 `TryReparentNode`。 |
| `Height` | `double` | `500` | 舞台视口高度（逻辑像素，最小 `200`）。 |
| `AriaLabel` | `string` | `"Organization chart"` | 暴露在根 `tree` 容器上的无障碍名称。 |
| `OnReparent` | `Action<OrgReparentEvent>?` | `null` | 节点改挂成功后触发，返回更新后的节点列表。 |
| `OnReparentRejected` | `Action<OrgReparentResult>?` | `null` | 环路检测或校验拒绝改挂操作时触发。 |
| `OnNodeSelect` | `Action<OrgNode?>?` | `null` | 点击选中节点卡片时触发。 |
| `OnToggleCollapse` | `Action<string, bool>?` | `null` | 折叠或展开下属子树时触发，传入 `(nodeId, isCollapsed)`。 |
| `OnExportSvg` | `Action<string>?` | `null` | 导出 SVG 时接收 XML 转义后的矢量文本。 |
| `CurrentNodes` | `IReadOnlyList<OrgNode>` | `—` | 只读：包含最新改挂调整后的当前节点列表。 |
| `Zoom` | `double` | `—` | 只读：当前画布缩放倍率（`0.25..2.5`）。 |
| `PanX` | `double` | `—` | 只读：当前水平平移偏移（像素）。 |
| `PanY` | `double` | `—` | 只读：当前垂直平移偏移（像素）。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传到渲染的根元素。 |

## 配套类型

### `OrgChartOrientation` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `TopToBottom` | `0` | 根节点居于顶部，下属团队向下逐层展开。 |
| `LeftToRight` | `1` | 根节点居于左侧，下属团队向右逐层展开。 |

### `OrgNode` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 节点唯一标识。 |
| `ParentId` | `string?` | `—` | 直属上级节点 ID；顶层根节点为 `null`。 |
| `Title` | `string` | `—` | 主标题（姓名或部门名称）。 |
| `Subtitle` | `string?` | `null` | 副标题（如岗位名称或团队职能）。 |
| `Badge` | `string?` | `null` | 显示在副标题下方的可选紧凑徽章标签。 |
| `AvatarInitials` | `string?` | `null` | 供自定义 `RenderNode` 模板使用的头像缩写文本。 |
| `AccentColor` | `Color?` | `null` | 附加在节点上的可选强调色元数据。 |
| `Collapsed` | `bool` | `false` | 该节点子树的初始折叠状态。 |
| `Tag` | `object?` | `null` | 附加在节点上的任意业务对象。 |

### `OrgNodeContext` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsSelected` | `bool` | `—` | 该节点当前是否被选中。 |
| `IsSearchMatch` | `bool` | `—` | 该节点是否命中当前 `SearchQuery`。 |
| `IsCollapsed` | `bool` | `—` | 该节点的下属分支是否处于折叠状态。 |
| `HasChildren` | `bool` | `—` | 该节点是否至少包含一个下属节点。 |
| `DescendantCount` | `int` | `—` | 该节点下方嵌套后代节点总数。 |
| `IsDropTarget` | `bool` | `—` | 拖拽过程中作为合法上级目标悬停时为 `true`。 |
| `IsInvalidDropTarget` | `bool` | `—` | 拖拽过程中作为自身或子孙环路非法目标悬停时为 `true`。 |

### `OrgReparentEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `NodeId` | `string` | `—` | 被移动的节点 ID。 |
| `OldParentId` | `string?` | `—` | 移动前的原上级节点 ID。 |
| `NewParentId` | `string?` | `—` | 移动后的新上级节点 ID。 |
| `UpdatedNodes` | `IReadOnlyList<OrgNode>` | `—` | 反映最新层级关系的更新后节点集合。 |

### `OrgReparentResult` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Succeeded` | `bool` | `—` | 校验通过且调级成功时为 `true`。 |
| `NodeId` | `string` | `—` | 被评估的目标节点 ID。 |
| `OldParentId` | `string?` | `—` | 尝试前的原上级节点 ID。 |
| `NewParentId` | `string?` | `—` | 请求改挂的新上级节点 ID。 |
| `ErrorReason` | `string?` | `null` | 校验失败原因说明（如检测到环路或功能已禁用）。 |

## 相关组件

- [Team directory](/arc/team-directory)：以列表与筛选器为主的团队成员名录区块。
- [Mind map](/arc/mind-map)：支持行内编辑、多种辐射布局与撤销重做的思维导图。
- [Tree view](/arc/tree-view)：适合侧边栏与导航目录的紧凑缩进树控件。
- [Dashboard host](/arc/dashboard-host)：支持全局筛选总线的可拖拽仪表盘宿主容器。

## 源码

- `src/AwA.Arc.Planning/OrgChart/OrgChart.cs`
- `src/AwA.Arc.Planning/OrgChart/OrgChartModels.cs`
- `src/AwA.Arc.Planning/OrgChart/OrgChartEngine.cs`
- NuGet 包：`AwAUI.Arc.Planning`
