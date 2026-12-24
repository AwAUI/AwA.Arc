---
title: "滑动操作 (SwipeActions)"
summary: "协同控制的多行滑动操作列表，支持左右滑动露出上下文操作托盘与键盘更多菜单。"
---

<Demo name="Inbox" />

## 何时使用

`SwipeActions` 用于组织一组协同联动的 `SwipeActionsRow` 列表行：前景行内容可向左右滑动，露出底层 `DrawingSurface` 绘制的上下文操作托盘。它专为触控优先的分拣队列而设计，确保同一时间至多只有一行保持展开，并为每一行提供键盘无障碍的“更多操作”菜单，同时完整处理移除行的滑出塌陷与自动恢复。

- **邮件与通知收件箱**：向右滑动标为未读或置顶（`KeepsRow = true`、`SwipeActionTone.Accent`），向左滑动执行归档或删除（`SwipeActionTone.Danger`）。
- **移动端工单与订单队列**：外勤或运营人员直接在列表行上完成结单或改期，无需打开详情页。
- **带防误触保护的审批列表**：在包含“拒绝”等敏感操作的行上关闭 `IsFullSwipeEnabled`，强制用户展开后点击确认，避免长滑误操作。
- **混合行操作配置**：在 `SwipeActions` 上统一声明默认 `LeadingActions` / `TrailingActions`，同时允许个别 `SwipeActionsItem` 或 `SwipeActionsRow` 声明专属操作。

## 何时不用

- **桌面端表格或以鼠标右键操作为主的列表**：请使用[上下文菜单 (ContextMenu)](/arc/context-menu)、[下拉菜单 (DropdownMenu)](/arc/dropdown-menu)或[表格 (Table)](/arc/table)。
- **需要上下拖拽调整条目顺序的列表**：请使用[可排序列表 (ReorderableList)](/arc/reorderable-list)，`SwipeActions` 仅锁定水平轴向滑动。
- **上千行且需要虚拟化、多列排序与筛选的数据集**：请使用[表格 (Table)](/arc/table)或[数据网格 (DataGrid)](/arc/data-grid)。
- **列表之外单独的高风险破坏性操作按钮**：请使用[长按确认 (HoldToConfirm)](/arc/hold-to-confirm)。
- **单侧需要超过两个快捷操作**：滑开宽度会随操作数增加，建议每侧最多放一到两个高频动词，其余收入“更多操作”菜单。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与基础控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<SwipeActions Label="收件箱"
              Items="@_rows"
              LeadingActions="@_leading"
              TrailingActions="@_trailing"
              MoreButtonOpensMenu="true"
              OnActionInvoked="@HandleAction"
              class="w-full max-w-lg" />

@code {
    readonly SwipeAction[] _leading =
    [
        new("unread", "未读", ArcIcons.Mail, SwipeActionTone.Accent) { KeepsRow = true },
    ];

    readonly SwipeAction[] _trailing =
    [
        new("archive", "归档", ArcIcons.Archive, SwipeActionTone.Neutral),
        new("delete", "删除", ArcIcons.Trash2, SwipeActionTone.Danger),
    ];

    readonly SwipeActionsItem[] _rows =
    [
        new("msg-1", "发票 #2041 已逾期", new Text("Northwind Finance · 应付日期 10 月 14 日")),
        new("msg-2", "Acme Analytics 续费报价", new Text("2027 年度续费报价 · 52 个席位")),
    ];

    void HandleAction(string rowId, SwipeAction action)
        => Console.WriteLine($"{action.Label} -> {rowId}");
}
```

### C# 代码用法

```csharp
using AwA.Arc;

new SwipeActions
{
    Label = "支持收件箱",
    MoreButtonOpensMenu = true,
    DeferInvokeUntilCollapsed = true,
    LeadingActions =
    [
        new("pin", "置顶", ArcIcons.Pin, SwipeActionTone.Accent) { KeepsRow = true },
    ],
    TrailingActions =
    [
        new("archive", "归档", ArcIcons.Archive, SwipeActionTone.Neutral),
        new("delete", "删除", ArcIcons.Trash2, SwipeActionTone.Danger),
    ],
    Items =
    [
        new("t-101", "main 分支构建失败", new Text("ci-runner · 4 分钟前")),
        new("t-102", "席位扩容申请", new Text("billing · 18 分钟前")),
    ],
    OnActionInvoked = (id, action) => Console.WriteLine($"{id}: {action.Id}"),
};
```

## 示例

### 拥有独立操作的行

单个 `SwipeActionsRow`（或 `SwipeActionsItem`）可以声明自身的 `LeadingActions` 与 `TrailingActions`，并覆盖 `IsFullSwipeEnabled`（例如在重要审核行关闭全滑，确保破坏性操作必须显式点击）。

<Demo name="Rows with their own actions" />

### 默认保持展开

设置 `DefaultOpenSide="SwipeActionSide.Trailing"`（或调用 `row.Open(SwipeActionSide.Trailing)`）即可让某一行默认以每个操作 `76 px` 的宽度展开停靠。点击外部、按下 `Escape` 或滑动其他行时，它会自动平滑收起。

<Demo name="Resting open" />

## 结构与状态

### 结构组成

1. **列表外框与描边**（`arc-swipe-actions`、`role="list"`）：使用 `rounded-panel bg-surface` 包裹所有行，并在最上层叠放内缩 `1 px` 边框（`arc-swipe-outline`），确保滑出的操作色块完美贴合圆角；当所有行离开时底色与边框平滑透明，也可配置 `HideWhenEmpty` 在空列表时隐藏外框。
2. **行内容宿主**（`data-slot="arc-swipe-row-content"`、`min-h-[64px]`）：承载行主体 `Content`（或 `Children`）、右侧 `32 × 32 px` 的“更多操作”按钮（`data-slot="arc-swipe-more"`）以及按 `SeparatorInset`（默认 `16 px`）左缩进的底部分隔线。
3. **底层操作画布**（`DrawingSurface`、`data-slot="arc-swipe-actions-layer"`）：在前景内容下方绘制所有露出的操作按钮（静止时每个宽 `76 px`，图标位于文案上方）以及透明点击热区（`data-slot="arc-swipe-action"`）。
4. **更多操作菜单**（`ArcMenuSurface`）：在省略号按钮下方 `6 px` 处弹出（最小宽 `176 px`），依次列出前导与尾随操作，并对 `SwipeActionTone.Danger` 项应用危险警示样式。

### 拖拽物理、全滑提交与移除动画

- **方向锁定拖拽**：水平移动超过 `8 px` 阈值后锁定横向拖拽，纵向滑动则直接交还给父级滚动容器；超出展开宽度后进入 `0.55` 阻尼橡皮筋拉伸。
- **全滑提交阈值**：当拖拽超过 `max(openWidth + 48 px, 56% 行宽)`（带 `20 px` 迟滞保护）时，最外侧操作（前导索引 `0`，尾随最末索引）会覆盖拉伸整行并在松手时提交。
- **保留行与移除行**：标记 `KeepsRow = true`（或 `KeepsRowOpen = true`）的操作会立即触发回调并让行弹回原位；移除型操作会让行滑出屏幕，在 `120 ms` 后塌陷高度、`340 ms` 后淡出；若宿主未将其从 `Items` 中删除，将在 `1400 ms` 后自动滑回恢复。设置 `DeferInvokeUntilCollapsed = true` 可等待塌陷动画完成后再触发回调。

### 最佳实践

- 将破坏性操作（`SwipeActionTone.Danger`）放在尾随最外侧，配合清晰的动词（`"删除"`、`"拒绝"`），并在移除后通过轻提示提供撤销入口。
- 对 `"未读"`、`"置顶"` 等状态切换类操作设置 `KeepsRow = true`，让列表行在执行后平滑回弹。
- 始终为 `SwipeActions` 及每个 `SwipeActionsItem` / `SwipeActionsRow` 提供清晰的 `Label`，使“更多操作”按钮（`MoreActionsFormat`，`"More actions for {0}"`）能够准确播报所属行上下文。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 前景平移动画、全滑铺满拉伸、行高塌陷与透明度淡出均由 AwAUI 的 `UIClock` 驱动，通过 `SetVisualOverride`、`SetStyleOverride` 与 `DrawingSurfaceElement.InvalidatePaint()` 命令式更新，逐帧零 DOM 重建。
- 弹簧通道保留松手速度，分别使用 `ArcMotionPresets.Snappy`（展开操作托盘）、`ArcMotionPresets.Smooth`（收起、塌陷与恢复）和 `ArcMotionPresets.Morph`（全滑铺满拉伸）。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放保留速度的弹簧与高度塌陷动画；**Reduced** 直接跳转位置并使用无高度动画的短时淡出；**Off** 立即完成状态切换。

## 无障碍与键盘

- `SwipeActions` 具有 `role="list"` 与 `aria-label="{Label}"`；每个 `SwipeActionsRow` 具有 `role="listitem"` 与 `aria-label="{Label}"`。
- 底层绘制的滑动操作层标记 `aria-hidden="true"`，同时每一行均提供 `32 × 32 px` 的“更多操作”按钮（`aria-haspopup="menu"`、`aria-expanded` 以及按 `MoreActionsFormat` 格式化的 `aria-label`），让键盘与屏幕阅读器用户可执行全部前导与尾随操作。
- 通过菜单执行移除型操作后，焦点会通过 `SwipeActionsGroup.NeighbourFocusTarget` 自动移至相邻行。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在各行内容区与“更多操作”按钮之间移动焦点 |
| `ArrowDown` / `ArrowUp`（聚焦在更多操作按钮时） | 打开浮动“更多操作”菜单 |
| `Enter` / `Space`（聚焦在更多操作按钮时） | 打开菜单（当 `MoreButtonOpensMenu="true"`）或切换展开滑动操作托盘 |
| `Escape` | 关闭打开的“更多操作”菜单，或将展开中的行平滑收起 |

## API 参考

`SwipeActions` 公开属性、方法与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DeferInvokeUntilCollapsed` | `bool` | `false` | 为 `true` 时，移除型操作会等待滑出、`120 ms` 高度塌陷与 `340 ms` 淡出完成后再触发回调。 |
| `Group` | `SwipeActionsGroup?` | `null` | 可选的外部组协调器，用于在多个列表之间同步互斥单行展开。 |
| `HideWhenEmpty` | `bool` | `false` | 没有任何行时是否隐藏外层列表卡片框。 |
| `IsFullSwipeEnabled` | `bool` | `true` | 是否允许滑动超过 `max(openWidth + 48 px, 56% 行宽)` 时直接提交最外层操作。 |
| `Label` | `string` | `"Swipe actions list"` | 列表的无障碍名称（如 `"Inbox"`、`"Tasks"`、`"Notifications"`）。 |
| `MoreActionsFormat` | `string` | `"More actions for {0}"` | 每行“更多操作”按钮 `aria-label` 的格式化模板（`{0}` 为行 `Label`）。 |
| `MoreButtonOpensMenu` | `bool` | `false` | 为 `true` 时点击“更多操作”按钮直接打开浮动下拉菜单；为 `false` 时切换滑动托盘。 |
| `Items` | `IReadOnlyList<SwipeActionsItem>` | `[]` | 数据驱动的协同滑动行列表，确保最多只有一行展开。 |
| `LeadingActions` | `IReadOnlyList<SwipeAction>` | `[]` | 向右滑动时露出的前导操作列表（索引 `0` 为最外层，全滑时提交）。 |
| `TrailingActions` | `IReadOnlyList<SwipeAction>` | `[]` | 向左滑动时露出的尾随操作列表（最后一项为最外层，全滑时提交）。 |
| `ActionInvoked` | `Action<SwipeActionInvokedEventArgs>?` | `null` | 触发操作时激发的详细事件回调，携带操作、侧边、行实例与行 ID。 |
| `OnActionInvoked` | `Action<string, SwipeAction>?` | `null` | 任意前导或尾随操作触发时回调，参数为 `(rowId, action)`。 |
| `Children` | `NodeList?` | `null` | 内联 `SwipeActionsRow` 子节点，自动继承列表组与默认操作配置。 |
| `Class` | `string?` | `null` | 合并到列表根容器的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根元素的未匹配属性字典。 |
| `ActiveGroup` | `SwipeActionsGroup` | `—` | 只读属性，返回当前列表使用的 `SwipeActionsGroup` 协调器。 |
| `OpenRow` | `SwipeActionsRow?` | `null` | 只读属性，返回当前展开的 `SwipeActionsRow`，全部收起时为 `null`。 |

## 配套类型

### `SwipeAction`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 传入事件回调的稳定操作标识符。 |
| `Label` | `string` | `—` | 显示在图标下方及“更多操作”菜单中的简短动词标签。 |
| `Icon` | `SvgDocument?` | `null` | 可选的 `20 px` 图标，同时绘制在操作块与下拉菜单中。 |
| `Tone` | `SwipeActionTone` | `SwipeActionTone.Neutral` | 操作背景及菜单项的语义色调。 |
| `KeepsRowOpen` | `bool` | `false` | 执行后是否保持滑动托盘处于展开状态而不收起或移除行。 |
| `OnInvoke` | `Action?` | `null` | 触发该操作时执行的单操作可选回调。 |
| `KeepsRow` | `bool` | `false` | 为 `true` 时立即触发操作并让行弹簧归位，而不是滑出并塌陷移除行。 |

### `SwipeActionInvokedEventArgs`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Action` | `SwipeAction` | `—` | 被触发执行的 `SwipeAction`。 |
| `Side` | `SwipeActionSide` | `—` | 触发操作所在的侧边（`Leading` 或 `Trailing`）。 |
| `Row` | `SwipeActionsRow` | `—` | 触发该操作的 `SwipeActionsRow` 实例。 |
| `RowId` | `string?` | `null` | 有效行标识符（依次取 `RowId`、`Key` 或 `Label`）。 |

### `SwipeActionSide`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 列表行处于闭合静止状态，未露出任何操作托盘。 |
| `Leading` | `1` | 位于左侧边缘的操作，向右滑动时露出。 |
| `Trailing` | `2` | 位于右侧边缘的操作，向左滑动时露出。 |

### `SwipeActionTone`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Neutral` | `0` | 柔和中性填充，适用于归档、稍后提醒等可逆整理操作。 |
| `Accent` | `1` | 主题强调色填充，适用于置顶、标为未读等正向或主要操作。 |
| `Success` | `2` | 成功绿色填充，适用于完成或批准类操作。 |
| `Warning` | `3` | 警告琥珀色填充，适用于需要留意的提醒类操作。 |
| `Danger` | `4` | 危险红色填充，适用于删除、拒绝等破坏性操作。 |

### `SwipeActionsGroup`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OpenRow` | `SwipeActionsRow?` | `null` | 当前组内处于展开状态的行，全部收起时为 `null`。 |
| `OpenRowId` | `string?` | `null` | 当前展开行的有效标识符，全部收起时为 `null`。 |
| `AreAllRowsLeaving` | `bool` | `false` | 当组内至少有一行且所有已注册行均处于离开动画中时为 `true`。 |

### `SwipeActionsItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定行键控及 `RowId` 标识符。 |
| `Label` | `string` | `—` | 用于 `aria-label` 与“更多操作”按钮的无障碍行标题。 |
| `Content` | `Node` | `—` | 渲染在行前景区域的主内容节点。 |
| `LeadingActions` | `IReadOnlyList<SwipeAction>?` | `null` | 可选的行级前导操作，覆盖父级 `SwipeActions.LeadingActions`。 |
| `TrailingActions` | `IReadOnlyList<SwipeAction>?` | `null` | 可选的行级尾随操作，覆盖父级 `SwipeActions.TrailingActions`。 |
| `IsFullSwipeEnabled` | `bool?` | `null` | 行级全滑覆盖开关；为 `null` 时继承父级 `SwipeActions` 配置。 |
| `SeparatorInset` | `double?` | `null` | 可选的底部分隔线左侧缩进像素值。 |

### `SwipeActionsRow`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `RowId` | `string?` | `null` | 上报给 `SwipeActionsGroup` 与事件回调的可选行标识符。 |
| `Label` | `string` | `"Row"` | 用于 `role="listitem"` 与“更多操作”命名的无障碍行标签。 |
| `LeadingActions` | `IReadOnlyList<SwipeAction>` | `[]` | 向右滑动时露出的前导操作列表（索引 `0` 在全滑时提交）。 |
| `TrailingActions` | `IReadOnlyList<SwipeAction>` | `[]` | 向左滑动时露出的尾随操作列表（最末索引在全滑时提交）。 |
| `OpenSide` | `SwipeActionSide?` | `null` | 受控的当前展开侧边。 |
| `DefaultOpenSide` | `SwipeActionSide` | `SwipeActionSide.None` | 非受控模式下挂载时默认展开的侧边。 |
| `OpenSideChanged` | `Action<SwipeActionSide>?` | `null` | 展开侧边变化时触发的回调。 |
| `OnActionInvoked` | `Action<SwipeAction>?` | `null` | 当前行任意前导或尾随操作触发时调用。 |
| `ActionInvoked` | `Action<SwipeActionInvokedEventArgs>?` | `null` | 触发操作时激发的详细事件回调，携带操作、侧边、行与行 ID。 |
| `IsFullSwipeEnabled` | `bool?` | `null` | 行级全滑覆盖开关；为 `null` 时继承父级 `SwipeActions`。 |
| `SeparatorInset` | `double` | `16` | 底部分隔线的左侧缩进像素值。 |
| `ActionExtent` | `double` | `76` | 单个操作静止时的露出宽度（像素）。 |
| `ShowMoreButton` | `bool` | `true` | 是否显示供键盘与鼠标用户使用的 `32 × 32`“更多操作”按钮。 |
| `MoreButtonOpensMenu` | `bool?` | `null` | 为 `true` 时点击直接弹出下拉菜单，为 `false` 时切换滑动托盘，为 `null` 时继承父级设置。 |
| `DeferInvokeUntilCollapsed` | `bool?` | `null` | 为 `true` 时移除型操作等待塌陷淡出动画结束后再触发回调；为 `null` 时继承父级设置。 |
| `MoreActionsFormat` | `string?` | `null` | 覆盖“更多操作”按钮 `aria-label` 的格式化字符串。 |
| `Group` | `SwipeActionsGroup?` | `null` | 可选的外部组协调器；置于 `SwipeActions` 内部时自动继承。 |
| `Content` | `Node?` | `null` | 行前景主体内容节点。 |
| `Children` | `NodeList?` | `null` | 当 `Content` 为 `null` 时使用的备用子节点列表。 |
| `Class` | `string?` | `null` | 合并到行容器的附加 Tailwind 工具类。 |

## 相关组件

- [长按确认](/arc/hold-to-confirm)：需持续按住才能触发破坏性操作的进度填充按钮。
- [表情回应](/arc/reactions)：点击切换高亮状态并伴随弹簧冲击动画的计数胶囊栏。
- [卡片堆叠](/arc/card-stack)：带跳过/保留印章、撤销历史与重置动画的卡片堆。
- [上下文菜单](/arc/context-menu)：适合桌面鼠标右键交互的列表行菜单。
- [可排序列表](/arc/reorderable-list)：支持拖拽调整行顺序的纵向列表。

## 源码

- `src/AwA.Arc.Primitives/Gestures/SwipeActions.cs`
- NuGet 包：`AwAUI.Arc`
