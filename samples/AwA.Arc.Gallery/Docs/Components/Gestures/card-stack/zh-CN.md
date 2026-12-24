---
title: "卡片堆叠 (CardStack)"
summary: "带跳过/保留印章、撤销历史与重置动画的分层可滑动卡片堆。"
---

<Demo name="Shortlist" />

## 何时使用

`CardStack` 将一组有序的 `CardStackItem` 卡片组织成逐张审阅的交互式卡片堆。用户可以向左或向右拖拽、轻扫顶部卡片，也可以点击底部操作按钮或使用键盘方向键做出决定；同时后方卡片会连续抬升、放大并提亮，左右角落的印章胶囊随拖拽距离渐变显现，并支持 `Undo` 飞回与 `Reset` 逐张发牌重置。

- **商品上架审核**：商品团队逐张查看照片、价格与供应商信息，通过“Reject / Undo / Approve”按钮快速审批新品列表。
- **招聘候选人初筛**：每张卡片聚焦展示一位候选人的核心履历，避免在密集表格中草率扫过重要信息。
- **工作区初始化推荐**：让管理员逐一决定是否启用推荐集成或模板，审阅完成后呈现统一的 `"All cards reviewed"` 结束态。
- **风控或异常交易分诊**：逐笔复核标记交易，每次操作均有礼貌级别的屏幕阅读器播报（`LastAnnouncement`）并支持一键撤销。

## 何时不用

- **需要并排对比多条记录或按列排序**：请使用[表格 (Table)](/arc/table)或[数据网格 (DataGrid)](/arc/data-grid)。
- **仅浏览幻灯片或相册而无需逐张做出保留/跳过决定**：请使用[轮播 (Carousel)](/arc/carousel)。
- **对长列表中的单行执行归档、置顶或删除**：请使用[滑动操作 (SwipeActions)](/arc/swipe-actions)。
- **调整用户已有列表的排序**：请使用[可排序列表 (ReorderableList)](/arc/reorderable-list)。
- **表单中的单个布尔开关**：请使用[复选框 (Checkbox)](/arc/checkbox)或[开关 (Switch)](/arc/switch)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与扩展控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<CardStack Label="目的地清单"
           LeftLabel="跳过"
           RightLabel="保留"
           LeftOutcome="已跳过"
           RightOutcome="已入围"
           Items="@_items"
           OnDecided="@HandleDecided"
           OnDecisionUndone="@HandleUndone"
           OnReset="@HandleReset" />
```

### C# 代码用法

```csharp
using AwA.Arc;

CardStackItem[] items =
[
    new("lisbon", "里斯本", "葡萄牙 · 花砖街道、电车与深夜晚餐。", Badge: "欧洲"),
    new("kyoto", "京都", "日本 · 古寺、庭园与宁静清晨。", Badge: "亚洲"),
    new("oaxaca", "瓦哈卡", "墨西哥 · 市集、梅斯卡尔酒与山间晨光。", Badge: "美洲"),
];

new CardStack
{
    Label = "目的地清单",
    LeftLabel = "跳过",
    RightLabel = "保留",
    LeftOutcome = "已跳过",
    RightOutcome = "已入围",
    Items = items,
    OnDecided = (item, decision) => Console.WriteLine($"{item.Title}: {decision}"),
    OnDecisionUndone = (item, _) => Console.WriteLine($"{item.Title}: 已恢复"),
    OnReset = () => Console.WriteLine("卡片堆已重置"),
};
```

## 示例

### 自定义操作与空状态

将 `LeftLabel` 与 `RightLabel` 替换为贴合业务的动词（如 `"暂不"` 与 `"面试"`），并传入接收 `Reset` 回调的 `EmptyContentBuilder` 构建自定义审阅完成界面。

<Demo name="Custom actions & empty state" />

### 商品上架审核

使用 `ItemTemplate` 构建固定高度商品卡，搭配 `"Reject"` / `"Undo"` / `"Approve"` 按钮与过去式播报结果（`LeftOutcome="rejected"` / `RightOutcome="approved"`）。

<Demo name="Product listing review" />

### 紧凑与窄屏响应式布局

`CardStack` 按自身容器宽度自适应切换布局：宽度低于 `416 px` 时进入紧凑模式（卡片高度从 `304 px` 缩短为 `280 px`）；低于 `360 px` 时进入窄屏模式，将 `Undo` 按钮折叠为 `44 px` 纯图标按钮，确保三个操作按钮始终保持在同一行内。

<Demo name="Compact & narrow responsive deck" />

## 结构与状态

### 结构组成

1. **舞台区**（`data-slot="arc-card-stack-stage"`、`role="group"`、`tabindex="0"`）：最大宽度 `320 px`、高度 `cardHeight + 24 px`（默认 `328 px`，紧凑模式 `304 px`），为下方露出的后方卡片预留空间，避免卡片飞出时产生布局跳动。
2. **卡片槽位**（`data-slot="arc-card-stack-card"`）：最多仅实例化当前 4 张可见卡片及仍在飞出中的卡片；后方卡片按层级每层缩小 `5%`、下移 `12 px` 并叠加自适应暗化遮罩。
3. **卡片正面**（`data-slot="arc-card-stack-face"`）：支持自定义 `ItemTemplate(item)`；未提供模板时，若省略元数据则直接铺满 `item.Content`，否则渲染内置的 `Badge` / `Title` / `Subtitle` / `Content` 布局。
4. **印章胶囊**（`arc-card-stack-keep-stamp`、`arc-card-stack-pass-stamp`）：位于顶角的 `32 px` 高胶囊，分别显示 `RightLabel`（带 `Check` 图标与 OKLCH 混合成功色底纹）与 `LeftLabel`（带 `X` 图标），随水平拖拽距离平滑显隐。
5. **操作按钮行**（`data-slot="arc-card-stack-controls"`）：当 `ShowControls="true"` 时展示 `LeftLabel`、`Undo` 与 `RightLabel` 按钮，均具备 `44 px` 最小触控高度与 `aria-disabled` 状态同步。
6. **空状态面板**（`data-slot="arc-card-stack-empty"`）：全部卡片处理完毕后展示 `EmptyTitle`（默认 `"All cards reviewed"`）与 `"Start over"` 重置按钮，或自定义的 `EmptyContent` / `EmptyContentBuilder(Reset)`。

### 命令式 API 与数据更新

- 可直接调用 `Decide(CardDecision)`、`Undo()` 或 `Reset()` 从外部工具栏或快捷键驱动卡片堆，并通过只读属性 `CurrentIndex`、`CanUndo`、`IsMotionRunning` 与 `LastAnnouncement` 读取实时状态。
- `CardStack` 会校验 `Items` 中的 `Id` 序列：当集合 ID 序列变化时自动将卡片堆 cleanly 重置回索引 `0`。

### 最佳实践

- 为 `LeftOutcome` 与 `RightOutcome` 提供明确的结果词（如 `"已跳过"`、`"已入围"`），让 `LastAnnouncement` 与屏幕阅读器播报听起来自然完整。
- 卡片正面内容控制在 `320 × 304 px`（紧凑模式下高度为 `280 px`）以内，避免标题或徽章被裁剪。
- 当业务允许重新复核时，在空状态通过 `EmptyContentBuilder` 提供明确的重新开始入口。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 抓取顶部卡片上半部分时会随拖拽方向同向倾斜，抓取下半部分则反向倾斜；未达阈值的松手会保留松手速度沿 `ArcMotionPresets.Morph` 弹簧回弹归位，超过阈值或快速轻扫则将卡片抛出舞台并连续抬升后方卡片。
- `Undo()` 会让最后一张卡片沿原飞出向量飞回顶部，`Reset()` 按从最深处到顶层的顺序交错发牌归位；所有帧动画均通过 `SetStyleOverride` 命令式更新，逐帧零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 通过 AwAUI 的 `UIClock` 播放保留速度的抛飞、倾斜与弹簧回位动画；**Reduced** 改为无位移的原位淡入淡出；**Off** 立即到达终态。

## 无障碍与键盘

- 可聚焦舞台区带有 `role="group"`、`aria-label="{Label}"` 与 `aria-roledescription="card stack"`；当前顶部卡片带有 `aria-label="{LabelFor(item)}, {idx + 1} of {count}"`，后方卡片标记 `aria-hidden="true"`。
- 每次决定、撤销与重置都会更新视觉隐藏的 `aria-live="polite"` `aria-atomic="true"` 播报区（`data-slot="arc-card-stack-announcer"`）。
- 底部按钮在不可用时保持在 Tab 顺序中并设置 `aria-disabled="true"`；`Undo` 按钮即使在窄屏纯图标模式下也保留 `aria-label="Undo"`。

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 舞台区聚焦时将顶部卡片判为左侧（跳过）或右侧（保留）；按下 Ctrl/Cmd 时不拦截 |
| `Backspace` / `Z` / `Ctrl+Z` / `Cmd+Z` | 当 `CanUndo` 为 `true` 时撤销上一次决定 |
| `Tab` / `Shift+Tab` | 在卡片舞台区与 Left / Undo / Right 操作按钮间移动焦点 |
| `Enter` / `Space` | 激活当前聚焦的 Left、Undo、Right 或 Start over 按钮 |

## API 参考

`CardStack` 公开属性、方法与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CardHeight` | `double?` | `null`（默认 `304`，紧凑 `280`） | 可选的显式卡片高度（逻辑像素）；舞台会自动额外预留 `24 px` 展示后方卡片边缘。 |
| `EmptyTitle` | `string` | `"All cards reviewed"` | 全部卡片决策完毕后显示的默认标题。 |
| `Label` | `string` | `"Cards"` | 可聚焦卡片舞台区的无障碍分组名称。 |
| `LeftLabel` | `string` | `"Pass"` | 左侧/跳过按钮与左滑印章胶囊的显示文案。 |
| `LeftOutcome` | `string?` | `null` | 左侧决策在无障碍播报中使用的结果词（例如 `"skipped"`）。 |
| `RightLabel` | `string` | `"Keep"` | 右侧/保留按钮与右滑印章胶囊的显示文案。 |
| `RightOutcome` | `string?` | `null` | 右侧决策在无障碍播报中使用的结果词（例如 `"shortlisted"`）。 |
| `ShowControls` | `bool` | `true` | 是否在舞台下方渲染 Left、Undo 与 Right 操作按钮行。 |
| `Items` | `IReadOnlyList<CardStackItem>` | `[]` | 有序卡片队列；更改 `Id` 序列会干净地重置卡片堆。 |
| `EmptyContent` | `Node?` | `null` | 全部决策完毕后替换默认空状态面板的自定义节点。 |
| `EmptyContentBuilder` | `Func<Action, Node>?` | `null` | 接收 `Reset` 回调以构建交互式自定义空状态的工厂函数。 |
| `ItemTemplate` | `Func<CardStackItem, Node>?` | `null` | 自定义卡面渲染器；未设置时回退到 `Title` / `Subtitle` / `Badge` / `Content`。 |
| `LabelSelector` | `Func<CardStackItem, string>?` | `null` | 提取卡片短名称用于无障碍标签与状态播报。 |
| `OnDecided` | `Action<CardStackItem, CardDecision>?` | `null` | 卡片向左或向右决策完成时触发。 |
| `OnDecisionUndone` | `Action<CardStackItem, CardDecision>?` | `null` | 撤销上一次决策时触发。 |
| `OnReset` | `Action?` | `null` | 重置卡片堆回到第一张卡片时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根元素的未匹配属性字典。 |
| `CanUndo` | `bool` | `false` | 只读属性，指示当前是否存在可撤销的决策历史。 |
| `CurrentIndex` | `int` | `0` | 只读属性，返回当前顶部卡片索引（全部审阅完毕后等于 `Items.Count`）。 |
| `IsMotionRunning` | `bool` | `false` | 只读属性，指示当前是否有弹簧或补间动画正在运行。 |
| `LastAnnouncement` | `string?` | `null` | 只读属性，返回最近一次礼貌级别屏幕阅读器播报文本。 |

## 配套类型

### `CardDecision`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Left` | `0` | 拒绝或跳过顶部卡片（对应 `LeftLabel`，默认 `"Pass"`）。 |
| `Right` | `1` | 保留或批准顶部卡片（对应 `RightLabel`，默认 `"Keep"`）。 |

### `CardStackItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于节点键控与检测队列重置的稳定唯一标识。 |
| `Title` | `string` | `—` | 默认卡面中显示的主标题。 |
| `Subtitle` | `string?` | `null` | 显示在 `Title` 下方的可选副标题描述。 |
| `Badge` | `string?` | `null` | 显示在默认卡面顶部的可选状态徽章。 |
| `Content` | `Node?` | `null` | 渲染在卡面中的可选自定义节点。 |

## 相关组件

- [滑动操作](/arc/swipe-actions)：带前导与尾随上下文操作托盘的协同滑动列表行。
- [长按确认](/arc/hold-to-confirm)：需持续按住才能触发破坏性操作的进度填充按钮。
- [表情回应](/arc/reactions)：点击切换高亮状态并伴随弹簧冲击动画的计数胶囊栏。
- [轮播](/arc/carousel)：无需保留/跳过决策的幻灯片与媒体画廊浏览。
- [表格](/arc/table)：通过对齐列并排比较和排序大量记录。

## 源码

- `src/AwA.Arc.Extras/Media/CardStack.cs`
- NuGet 包：`AwAUI.Arc`
