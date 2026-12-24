---
title: "可排序列表"
summary: "支持拖拽手柄、Alt/Ctrl+方向键键盘重排、无障碍上下移动按钮、锁定条目与 60Hz FLIP 滑移动效的列表组件。"
---

<Demo name="Interactive sprint priority queue" />

## 何时使用

`ReorderableList` 用于让用户手动调整较短序列的先后顺序，且顺序本身具有业务含义（如迭代优先级队列、发布流水线步骤、播放队列或置顶快捷入口）。每行提供拖拽抓手、`Alt+Arrow` / `Ctrl+Arrow` 键盘快捷键以及可选的无障碍上/下移按钮（`ShowMoveButtons`），重排时通过平滑的 FLIP 弹簧动画完成换位。

- **研发迭代优先级队列**：产品负责人通过拖拽或键盘微调工作项排期，行内同时展示副标题说明与优先级徽标。
- **发布流水线与审批步骤**：调整工作流检查阶段顺序，并通过单个 `ReorderableListItem` 的 `Disabled = true` 将必经卡点锁定在原地。
- **任务或媒体播放队列**：允许运维或用户直接调节待处理任务顺位，无需打开编辑弹窗输入序号。
- **工作区置顶导航自定义**：让用户按个人偏好排列快捷方式顺序并按账号持久化保存。

## 何时不用

- **顺序由列字段决定**（如按截止日期、金额或状态排序）：使用 [数据表格](/arc/table) 通过列头排序。
- **对行执行快速滑动操作**（归档、延后、删除）而不改变顺序：使用 [滑动操作](/arc/swipe-actions)。
- **包含数百条记录的超长列表**：`ReorderableList` 不做虚拟化且每次重排都会触发全体行布局过渡；大规模数据请拆分或改用 [数据表格](/arc/table)。
- **多层级树形结构**：使用支持 `Draggable` 跨目录移动的 [树视图](/arc/tree-view) 或 [树表格](/arc/tree-table)。
- **无排序语义的固定选项切换**：使用 [纸片组](/arc/chip-group)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与表格控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<ReorderableList AriaLabel="Sprint priority queue"
                 Items="@_tasks.Value"
                 ItemsChanged="@(next => _tasks.Value = next)"
                 OnReorder="@HandleReorder"
                 ShowMoveButtons="true" />
```

### 命令式 C# 用法

```csharp
var list = new ReorderableList
{
    AriaLabel = "Sprint priority queue",
    Items =
    [
        new("auth", "OAuth PKCE flow", "Security · 3 pts", Badge: "P0", Icon: ArcIcons.ShieldCheck),
        new("billing", "Invoice webhook retries", "Platform · 2 pts", Badge: "P1", Icon: ArcIcons.Server),
        new("docs", "Publish migration guide", "Docs · 1 pt", Badge: "P2", Icon: ArcIcons.FileCode),
    ],
    ItemsChanged = next => SaveOrder(next),
    OnReorder = (from, to) => Log($"Moved row {from} -> {to}"),
};
```

### 结构剖析

1. **拖拽抓手**（`data-slot="arc-reorder-handle"`）：行首 `size-7` 手柄展示 `ArcIcons.GripVertical`（标记 `aria-hidden="true"`），按下即刻进入拖拽状态；点击启用行的其他空白区域并在移动超过 4 px 阈值后同样会启动拖拽。
2. **图标、标题、副标题与徽标**：支持前置 `SvgDocument` `Icon`、自动截断的 `Title`、可选弱化 `Subtitle` 以及尾部胶囊 `Badge`。
3. **上移 / 下移按钮**（`ShowMoveButtons`、`data-slot="arc-reorder-up"`、`data-slot="arc-reorder-down"`）：行尾渲染带无障碍标签（`"Move <Title> up"` / `"Move <Title> down"`）的上下箭头按钮，到达边界或相邻项为 `Disabled` 时自动禁用。
4. **落点槽位指示器**（`data-slot="arc-reorder-drop-slot"`）：指针拖拽期间在目标位置后方绘制虚线高亮边框，明确预览即将落入的位置。

### 锁定步骤与全表只读

在单个 `ReorderableListItem` 上设置 `Disabled = true` 可将关键流水线步骤固定在原位（拖拽或移动按钮均不能跨越锁定的行）；在 `ReorderableList` 组件上设置 `Disabled = true` 则可锁定整个列表为只读。

<Demo name="Locked steps & disabled list" />

```csharp
new ReorderableList
{
    AriaLabel = "Release pipeline",
    Items =
    [
        new("lint", "Static analysis", "Locked pre-flight gate", Badge: "Locked", Icon: ArcIcons.ShieldCheck, Disabled: true),
        new("unit", "Unit test suite", "1,420 assertions", Badge: "CI", Icon: ArcIcons.Check),
        new("canary", "Canary rollout", "5% edge traffic", Badge: "Deploy", Icon: ArcIcons.Globe),
    ],
};
```

### 受控与非受控顺序管理

- **受控模式**：传入 `Items` 并在 `ItemsChanged` 中更新外部列表状态，同时可选在 `OnReorder` 中记录 `(fromIndex, toIndex)`。
- **非受控模式**：传入初始 `Items` 并省略 `ItemsChanged`，`ReorderableList` 会在内部维护重排后的数组并在每次移动后触发 `OnReorder`。

### 组合与通用属性

所有 AwA.Arc 控件均支持统一的 AwAUI 组合挂钩：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`、`--arc-surface-muted`

## 动效

- **拖拽抬起与让位**：被拖拽行轻微放大（`scale(1.015)`）并叠加浮起阴影，其余行沿 `ease-arc-snappy` 曲线围绕落点指示器平滑让位。
- **60Hz FLIP 弹簧滑移**：通过上下移动按钮、`Alt+Arrow` / `Ctrl+Arrow`、松手落位或外部更新 `Items` 触发重排时，`RowFlipAnimator` 会驱动留存行平滑滑入新位置，无需销毁重建 DOM。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放弹簧 FLIP 与抬起动画，**Reduced** 退化为无空间位移的短过渡，**Off** 立即到位。

## 无障碍与键盘

- **语义角色**：根容器设置 `role="list"` 与 `AriaLabel`（默认为 `"Reorderable list"`），每行标记 `role="listitem"`、`data-item-id` 与 `data-index`。
- **ARIA 属性**：拖拽抓手标记 `aria-hidden="true"`，而上下移动按钮具有清晰的 `aria-label`（`"Move <Title> up"` / `"Move <Title> down"`）。
- **焦点与锁定行**：启用行可聚焦（`tabindex="0"`）并展示 `focus-visible:ring-2 focus-visible:ring-focus-ring`；禁用行设置 `tabindex="-1"` 并阻止相邻行跨越。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在启用的列表行及对应的上移/下移按钮之间移动焦点。 |
| `Alt+ArrowUp` / `Ctrl+ArrowUp` | 将当前聚焦行上移一位（相邻行被禁用时不可移动）。 |
| `Alt+ArrowDown` / `Ctrl+ArrowDown` | 将当前聚焦行下移一位（相邻行被禁用时不可移动）。 |
| `Enter` / `Space`（在移动按钮上） | 触发将对应行上移或下移一位。 |
| `Escape` | 取消正在进行的指针拖拽并恢复拖拽前顺序。 |

## API 参考

`ReorderableList` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | 列表容器的无障碍标签（默认 `"Reorderable list"`）。 |
| `Disabled` | `bool` | `false` | 禁用所有拖拽、键盘与按钮重排交互。 |
| `ShowMoveButtons` | `bool` | `true` | 是否在每行右侧显示无障碍上移/下移按钮。 |
| `Items` | `IReadOnlyList<ReorderableListItem>` | `[]` | 列表中渲染的有序条目集合。 |
| `ItemsChanged` | `Action<IReadOnlyList<ReorderableListItem>>?` | `null` | 每次重排完成后传入新顺序列表的回调。 |
| `OnReorder` | `Action<int, int>?` | `null` | 任意项移动后触发，参数为 `(fromIndex, toIndex)`。 |
| `Class` | `string?` | `null` | 合并到列表根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根渲染元素的未匹配属性字典。 |

## 配套类型

### `ReorderableListItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 条目稳定唯一标识，用作 FLIP 动画追踪键。 |
| `Title` | `string` | `—` | 行主标题文本，同时用于生成移动按钮的无障碍名称。 |
| `Subtitle` | `string?` | `null` | 显示在主标题下方的可选副标题说明。 |
| `Badge` | `string?` | `null` | 显示在行尾的可选胶囊徽标（如优先级、阶段或序号）。 |
| `Icon` | `SvgDocument?` | `null` | 显示在拖拽抓手与标题之间的可选前置图标。 |
| `Disabled` | `bool` | `false` | 锁定当前条目位置，禁止拖动或跨越它调整顺序。 |

## 相关组件

- [数据表格](/arc/table)：当排序依据来自列字段数值而非人工拖拽时使用。
- [树视图](/arc/tree-view)：支持可选 `Draggable` 跨目录拖拽移动的层级树。
- [树表格](/arc/tree-table)：支持排序、展开与三态勾选的层级树表格。
- [滑动操作](/arc/swipe-actions)：无需重排顺序、通过滑动呼出行级快捷操作的组件。

## 源码

- `src/AwA.Arc.Tables/Tables/ReorderableList.cs`
- NuGet 包：`AwAUI.Arc`
