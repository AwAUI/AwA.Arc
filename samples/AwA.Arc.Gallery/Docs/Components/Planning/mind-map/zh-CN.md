---
title: "思维导图"
summary: "交互式思维导图组件，支持放射、平衡、右向与左向四种自动布局、行内编辑、撤销/重做历史、防环路拖拽改挂、AOT 安全 JSON 存取与 SVG 导出。"
---

<Demo name="Balanced & radial mind map" />

## 何时使用

`MindMap` 围绕中心主题组织层级化的创意分支、架构大纲与头脑风暴导图，提供 `Radial`（放射）、`Balanced`（左右平衡）、`TreeRight`（向右展开）和 `TreeLeft`（向左展开）四种自动排版算法。用户可双击节点或按 `F2` 进行行内编辑，使用键盘快捷键快速新增子节点与兄弟节点，拖拽节点安全改挂父级（内置环路校验），通过 `Undo` / `Redo` 回退或重做修改，并导出曲线 Bézier SVG 或零反射 JSON 文档。

- **产品探索与头脑风暴白板**：使用 `Tab`（新建子节点）与 `Enter`（新建兄弟节点）快速记录灵感，并随时在 `Balanced` 与 `Radial` 布局间切换而无需手动排位置。
- **系统架构与文档大纲梳理**：通过自定义节点 `Color` 与 `Note` 备注组织模块层级，点击节点边缘的 `−` / `+` 按钮折叠暂不关注的分支。
- **持久化导图与矢量导出**：通过 `SaveJson()` / `LoadJson()`（`MindMapDocument.ToJson()` / `FromJson()`）在 NativeAOT 环境下零反射保存导图结构，或调用 `ExportSvg()` 导出矢量图。

## 何时不用

- **需要多行职称、徽章、自定义卡片模板与搜索高亮的汇报架构图**：请使用[组织架构图](/arc/org-chart)。
- **包含任意有向连接与条件分支的自动化流程图**：请使用[工作流画布](/arc/workflow-canvas)。
- **展示 AI 推理多分支过程树**：请使用[推理树](/arc/reasoning-tree)。
- **嵌入侧边栏的紧凑树形大纲列表**：请使用[树形视图](/arc/tree-view)。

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

<MindMap Document="@_doc"
         Height="420"
         OnDocumentChange="@HandleDocumentChange"
         OnExportSvg="@HandleExportSvg" />

@code {
    readonly MindMapDocument _doc = new(
        "root",
        MindMapLayoutMode.Balanced,
        [
            new("root", null, "AwA.Arc 架构体系"),
            new("core", "root", "核心与设计令牌", Order: 0),
            new("controls", "root", "组件库", Order: 1),
            new("planning", "controls", "规划套件", Order: 0),
            new("reporting", "controls", "报表与打印", Order: 1),
        ]);

    void HandleDocumentChange(MindMapDocument updated) { }
    void HandleExportSvg(string svgMarkup) { }
}
```

### C# 代码用法

```csharp
using AwA.Arc.Planning;

var map = new MindMap
{
    Document = new MindMapDocument(
        RootId: "root",
        Layout: MindMapLayoutMode.Radial,
        Nodes:
        [
            new("root", null, "Q4 发布计划"),
            new("eng", "root", "工程研发", Order: 0),
            new("docs", "root", "文档体系", Order: 1),
            new("perf", "eng", "AOT 性能基准", Order: 0, Note: "确认零裁剪警告"),
        ]),
    Height = 480.0,
    OnNodeSelect = node => Console.WriteLine(node?.Text),
    OnDocumentChange = doc => SaveJson(doc.ToJson()),
};
```

## 结构与状态

`MindMap` 由顶部编辑工具栏与支持平移缩放的画布舞台（`[data-slot="arc-mindmap-stage"]`）组成，舞台内嵌 SVG 连线层与胶囊节点（`[data-slot="arc-mindmap-node"]`）：

1. **工具栏**：包含 `Radial` / `Balanced` / `Right` / `Left` 分段布局切换器、**Child** / **Sibling** / **Delete** 节点操作按钮、**Undo** / **Redo** 历史按钮、**Fit**（`FitToView()`）居中适配按钮和 **SVG**（`ExportSvg()`）导出按钮。
2. **三次 Bézier 曲线连线层**：在 `aria-hidden="true"` 的 `Svg` 叠加层中绘制连接父子节点锚点的平滑曲线 `<path>`。
3. **主题胶囊节点**：根节点（`Depth == 0`）采用 `--arc-accent` 填充与 `--arc-accent-foreground` 文字；分支节点采用表面色胶囊，包含子节点时在右侧显示折叠切换按钮（`[data-slot="arc-mindmap-toggle"]`）。

### 交互状态

- **选中**：当前节点高亮 `--arc-accent` 边框与 `--arc-focus-ring` 焦点环。
- **行内编辑（`EditingNodeId`）**：在 `400ms` 内双击节点或按 `F2` 会将节点文本切换为小型 `Input` 输入框（`Enter` 提交，`Escape` 取消）。
- **拖拽改挂**：将节点拖拽释放到另一节点上时会调用 `ReparentNode`，先通过 `MindMapEngine.CanReparent` 检查是否成环，再记录撤销快照。
- **只读（ReadOnly）**：禁用新增子节点/兄弟节点、删除、行内编辑与拖拽改挂，保留布局切换、分支折叠、平移缩放、Fit 与 SVG 导出。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`MindMap` 与 `AwAUI.Arc.Planning` 引用的语义令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`、`--arc-surface-raised`

## 动效

- 画布平移（`_panX`、`_panY`）与缩放（`_zoom`，范围 `0.3..2.5`）在指针拖动与滚轮事件中直接更新世界坐标容器变换。
- 工具栏按钮遵循 `ArcThemeManager.MotionLevel`，在 **Reduced** 或 **Off** 模式下由 `arc-planning.css` 关闭悬停/激活过渡。

## 无障碍与键盘

- **语义角色**：根容器暴露 `role="tree"` 与 `aria-label`（取自 `AriaLabel`，默认 `"Mind map"`）；每个节点暴露 `role="treeitem"` 与 `TabIndex="0"`；装饰性连线 SVG 标记 `aria-hidden="true"`。
- **实时播报**：新增子/兄弟节点、删除分支、撤销与重做操作均通过 `[data-slot="arc-planning-announcer"]`（`role="status"`、`aria-live="polite"`）播报状态。
- **折叠按钮标签**：展开/折叠开关带有 `"Expand {Text}"` / `"Collapse {Text}"` 的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 舞台聚焦且非只读时，为当前选中节点添加子主题。 |
| `Enter` | 非行内编辑状态下为选中节点添加兄弟主题；行内编辑状态下提交文本。 |
| `F2` | 对当前选中节点开启行内编辑模式。 |
| `Escape` | 取消当前行内编辑并还原原文本。 |
| `Delete` / `Backspace` | 删除选中节点及其整个子树（根节点不可删除）。 |
| `Ctrl+Z` / `Cmd+Z` | 通过 `MindMapHistory` 撤销上一次文档变更。 |
| `Ctrl+Shift+Z` / `Cmd+Shift+Z` / `Ctrl+Y` | 重做上一次被撤销的变更。 |

## 响应式与性能说明

- **响应式**：`FitToView` 读取舞台实际 `BoundingRect` 并计算居中缩放比例（限制在 `0.3..1.5`），四周保留 `56px` 内边距。
- **性能**：`MindMapHistory` 保存不可变 `MindMapDocument` 快照（默认上限 `100` 步），`MindMapDocument.ToJson()` 与 `FromJson()` 基于源生成的 `PlanningJsonContext` 实现零反射序列化。

## API 参考

`MindMap` 的公开属性、只读状态与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Document` | `MindMapDocument?` | `null` | 包含根节点 ID、布局模式及节点列表的导图文档。 |
| `ReadOnly` | `bool` | `false` | 禁用新增、删除、行内编辑与拖拽改挂。 |
| `Height` | `double` | `480` | 舞台容器高度（逻辑像素，最小 `200`）。 |
| `AriaLabel` | `string` | `"Mind map"` | 暴露在根 `tree` 元素上的无障碍名称。 |
| `OnDocumentChange` | `Action<MindMapDocument>?` | `null` | 节点增删、改名、折叠、布局切换或撤销/重做后触发。 |
| `OnNodeSelect` | `Action<MindMapNode?>?` | `null` | 点击选中某个主题节点时触发。 |
| `OnExportSvg` | `Action<string>?` | `null` | 调用 `ExportSvg()` 时接收生成的 SVG 字符串。 |
| `CurrentDocument` | `MindMapDocument` | `—` | 只读：包含本地最新编辑结果的当前导图文档。 |
| `SelectedNodeId` | `string?` | `—` | 只读：当前选中节点的 ID。 |
| `EditingNodeId` | `string?` | `—` | 只读：当前处于行内编辑状态的节点 ID，未编辑时为 `null`。 |
| `CanUndo` | `bool` | `—` | 只读：撤销栈是否包含可回退历史记录。 |
| `CanRedo` | `bool` | `—` | 只读：重做栈是否包含可恢复历史记录。 |
| `Zoom` | `double` | `—` | 只读：当前画布缩放比例（`0.3..2.5`）。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传到渲染的根元素。 |

## 配套类型

### `MindMapLayoutMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Radial` | `0` | 围绕居中根节点呈放射状均匀分布一级分支。 |
| `Balanced` | `1` | 将一级分支均衡分配到根节点左右两侧。 |
| `TreeRight` | `2` | 所有分支统一从根节点向右展开。 |
| `TreeLeft` | `3` | 所有分支统一从根节点向左展开。 |

### `MindMapDocument` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `RootId` | `string` | `—` | 中心根节点的 ID。 |
| `Layout` | `MindMapLayoutMode` | `—` | 当前自动布局模式（`Radial`、`Balanced`、`TreeRight` 或 `TreeLeft`）。 |
| `Nodes` | `IReadOnlyList<MindMapNode>` | `—` | 通过 `ParentId` 建立父子关联的扁平节点集合。 |

### `MindMapNode` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 节点唯一标识。 |
| `ParentId` | `string?` | `—` | 父节点 ID，根节点为 `null`。 |
| `Text` | `string` | `—` | 显示在主题胶囊内的文本。 |
| `Color` | `Color?` | `null` | 可选的分支连线与强调色。 |
| `Collapsed` | `bool` | `false` | 是否折叠该节点下属分支。 |
| `Order` | `int` | `0` | 同级兄弟节点之间的排序值。 |
| `Note` | `string?` | `null` | 可选备注文本，会随 JSON 快照一并序列化保存。 |

## 相关组件

- [Org chart](/arc/org-chart)：支持自定义卡片模板、搜索高亮与防环路改挂的组织架构图。
- [Workflow canvas](/arc/workflow-canvas)：支持多步骤自动化编排的有向节点连线画布。
- [Reasoning tree](/arc/reasoning-tree)：用于查看 AI 推理多分支过程的树状视图。
- [Tree view](/arc/tree-view)：用于侧边栏与大纲导航的紧凑树形列表控件。

## 源码

- `src/AwA.Arc.Planning/MindMap/MindMap.cs`
- `src/AwA.Arc.Planning/MindMap/MindMapModels.cs`
- `src/AwA.Arc.Planning/MindMap/MindMapEngine.cs`
- NuGet 包：`AwAUI.Arc.Planning`
