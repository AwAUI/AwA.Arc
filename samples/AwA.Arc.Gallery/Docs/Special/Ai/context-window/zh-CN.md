---
title: "上下文窗口"
summary: "以 200 格 OKLab 华夫格呈现语言模型的上下文预算，按顺序分段填充，配备压缩阈值线、交互式图例与实时操作按钮。"
---

<Demo name="Interactive 200-cell context window" />

## 何时使用

`ContextWindow` 用于直观展示语言模型的上下文窗口中装入了哪些内容，以及还剩多少可用空间。窗口固定划分为 200 个格子，每个格子代表当前模型总容量的两百分之一。格子按阅读顺序依次填充：系统提示（`System`）、工具定义（`Tools`）、文件与记忆（`Files`）、较早消息的摘要（`Summary`）和对话消息（`Messages`），之后是空闲空间（`Free`），为模型回复预留的输出空间（`Reserve`）则以描边格子画在末尾。一条虚线标出触发压缩的阈值位置；网格上方是 36 px 滚动数字读数和模型切换胶囊，旁边是 7 行可交互的分类图例。

- **开发者工具与智能体控制台**：在对话记录旁实时展示会话预算，帮助用户看清长会话为何触发折叠以及大附件占用了多少空间。
- **支持上下文折叠的编码智能体**：把自动和手动压缩过程可视化——较早的对话轮次折叠为一条摘要项，释放的格子以 OKLab 波次重新着回空闲色，状态行报告节省的 token 数量。
- **上下文中的模型切换**：用户通过模型胶囊切换到不同窗口上限的模型（`Models`）时，200 格网格会立即重排，并在超出新窗口阈值时自动提示并触发折叠。
- **产品文档与引导演示**：通过内置演示会话（`InitialItems`、`Turns`、`Files`）向用户直观解释上下文窗口、输出预留和自动压缩机制。

## 何时不用

- **简单的配额或套餐额度**：仅需展示单一已用量与上限时，请使用 [Progress](/arc/progress) 或 [Usage meter](/arc/usage-meter)。
- **在聊天前挑选主模型**：需要对比模型能力与定价时，请使用 [Model picker](/arc/model-picker)；这里的胶囊只用于切换传入的预算规格。
- **跨时间维度的消耗趋势**：需要按天或按请求追踪用量时请使用图表或 [Agent timeline](/arc/agent-timeline)；本组件仅展示单次会话在当前时刻的快照。
- **同屏对比大量会话**：列表中每行放一根微型进度条更易扫描；`ContextWindow` 适合作为单页焦点卡片。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Special.Ai

<ContextWindow Models="@_models"
               Items="@_items"
               Turns="@_turns"
               Files="@_files"
               Threshold="0.80"
               AutoCompact="true"
               OnCompactedDetail="@HandleCompacted"
               OnItemsChanged="@HandleItemsChanged" />
```

### C# 编程式用法

```csharp
@using AwA.Arc.Special.Ai

var window = new ContextWindow
{
    Models =
    [
        new ContextWindowModel("heron-2", "Heron 2", 256_000, 16_000),
        new ContextWindowModel("kestrel-s", "Kestrel S", 128_000, 8_000),
    ],
    Items =
    [
        new ContextWindowItem(ContextWindowCategory.System, "Style guide and instructions", 2_400),
        new ContextWindowItem(ContextWindowCategory.Files, "handbook/billing.md", 14_600),
        new ContextWindowItem(ContextWindowCategory.Messages, "Outline the refunds page", 8_200),
    ],
    Turns = [],
    Files = [],
    Summarizer = folded => Math.Max(2_000, folded.Sum(item => item.Tokens) / 20),
    OnItemsChanged = e => Log($"{e.Change}: {e.Items.Count} items"),
    OnCompactedDetail = e => Log($"Folded {e.FoldedCount} messages into {e.SummaryTokens} tokens ({e.Reason})"),
};

// 由宿主会话实时追加对话轮次：
window.AddItem(new ContextWindowItem(ContextWindowCategory.Messages, "Summarize open tickets", 9_400));
```

当 `Models`、`Items`、`Turns` 和 `Files` 均未提供或为空时，卡片会以空白预算打开：无模型胶囊、200 格全为空闲，且隐藏 **Send message** 与 **Attach file** 按钮。将 `Models`、`InitialItems`、`Turns` 或 `Files` 留空为 `null` 时会自动加载内置演示会话（`Atlas 1` 1M、`Cirrus M` 512K、`Kestrel S` 400K）；若将 `Turns` 或 `Files` 设为空列表 `[]`，则会隐藏内置模拟按钮，完全由宿主通过 `Items` 和 `AddItem` 驱动。

### 结构组成

1. **顶部读数**：36 px 等宽滚动已用 token 数、基线对齐的 `"of 1M tokens"`，以及下方的整数已用百分比（溢出时可超过 100% 并附带警告或危险着色）、`"used"`、分隔圆点与剩余空闲 token 数。
2. **模型胶囊**：展示当前模型可选的 24 × 24 SVG `Mark`、名称、弱化显示的窗口大小，以及带弹簧旋转动画的箭头；点击可打开支持键盘导航的单选菜单。`Models` 为空时自动隐藏。
3. **预算条与 200 格网格**：上方可选的 5 px 分段比例条（`ShowBudgetBar`），下方为 20 × 10 华夫格，按 `System`、`Tools`、`Files`、`Summary`、`Messages`、`Free` 与描边 `Reserve` 顺序填充。阈值线之后的空闲格子色调略浅。
4. **阈值线与说明文字**：一条虚线落在最接近 `Threshold` 的行边界上（默认 `0.80` 位于第 8 行后）；网格左下角显示单格 token 大小，右下角显示 `"Compacts at 80%"`。
5. **交互式图例**：七行分类明细（`System prompt`、`Tools`、`Files & memory`、`Summary`、`Conversation`、`Free`、`Output reserve`），包含色块、滚动 token 数和百分比；已用部分与剩余部分之间以较粗分隔线隔开。悬停或点击任意行可隔离高亮其对应格子（其余格子淡化至 `0.28`，其余行淡化至 `0.45`）。
6. **底栏操作与状态行**：包含 **Send message**（主按钮）、**Attach file**（次按钮）、可选的 **Trim oldest**（`ShowTrimAction`）与 **Clear**（`ShowClearAction`）以及 **Compact now**（幽灵按钮），下方配有一条交叉淡化的图标加文本状态行。

### 格子计算与数字格式

当前模型的 `WindowTokens` 均分为 200 格，因此每格代表 `WindowTokens / 200` token（例如 1M 窗口每格 `5K`，512K 每格 `2.6K`，400K 每格 `2K`）。各分类采用“累计四舍五入（远离零点）”算法分配格数：按分类顺序累加 token 总量并四舍五入到整数格边界，每个分类占据相邻边界之间的格子，从而保证即使小分类不足半格时，已用格子总数仍与总用量一致。输出预留（`Reserve`）单独计算并从第 200 格向前排布；发生溢出时，先排布的分类会在预留区之前截断，确保末尾描边的预留格始终受保护。

token 数量在低于 1,000 时显示整数（`"996"`），低于 10K 时保留一位小数且省略末尾 `.0`（`"4.1K"`、`"2K"`），低于 1M 显示整千（`"509K"`），达到 1M 起显示 `"1M"` / `"1.2M"`。百分比低于 10% 时保留一位小数（`"0.4%"`、`"1.0%"`），10% 及以上显示整数（`"29%"`）。

## 示例

### 裁剪、压缩与清空控制

开启 `ShowTrimAction` 与 `ShowClearAction` 后，底栏会在 **Send message**、**Attach file** 和 **Compact now** 旁暴露 **Trim oldest** 与 **Clear** 按钮。每次操作都会在 OKLab 色彩空间触发网格重绘波次（`Append` 每格 9 ms、`Insert` 每格 3 ms、`Relayout` 每格 1.4 ms），并平滑滚动全部 8 组等宽数字。

<Demo name="Trim, Compact & Clear context controls" />

### 接近阈值与溢出保护

当用量达到 `Threshold` 的 85%（默认 `0.80` 下即 `68%`）时进入预警区。在 `AutoCompact="true"` 下，超过阈值后会在 540 ms 自动触发折叠（切换到更小模型后为 600 ms），保留最新的 `KeepRecentMessages`（默认 `2`）条消息，其余较早的 `Messages` 合并进 `Summary`（可通过 `Summarizer` 自定义摘要大小，默认为被折叠 token 的 6%，限制在 4K–24K）。附加文件永远不会被折叠；当关闭 `AutoCompact` 或仅剩最新消息时，已用比例可超过 100%，而网格末尾的 `Reserve` 预留格仍保持完整受保护。

<Demo name="Near-threshold & Overflow protection" />

### 响应式断点（640 px 堆叠图例与 420 px 紧凑页眉）

断点基于卡片内容宽度（卡片宽度减去两侧共 48 px 内边距，或通过 `ContainerWidthOverride` 固定）自动切换：内容宽度 `<= 640 px`（`IsStacked`）时，图例移至网格下方，格子间距与圆角从 3 px 收紧为 2 px；`<= 420 px`（`IsCompactHeader`）时，模型胶囊折行至读数下方，操作按钮自动换行。

<Demo name="Responsive breakpoints (640 px stacked & 420 px compact header)" />

### 自定义文案与减弱动效

所有界面文案、分类名称、token/格大小格式化器以及屏幕阅读器播报都可通过 `Labels`（`ContextWindowLabels`）定制。在 `ArcMotionLevel.Reduced` 或 `ArcMotionLevel.Off`（或通过 `MotionLevelOverride`）下，格子换色、数字滚动、悬停淡化与折叠阶段会立即定格，同时保留完整状态播报且不运行任何空闲计时器。

<Demo name="Custom labels & Reduced motion" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnCompacted`、`OnCompactedDetail`、`OnItemsChanged`、`OnModelChanged`、`OnReady`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`ContextWindow` 通过单一 `UIClock` 帧循环驱动所有保留的 `DrawingSurface` 图层，在动画期间零 DOM 重建，静止后零空闲计时器：

| 变化 | `Full`（完整） | `Reduced`（减弱） | `Off`（关闭） |
| --- | --- | --- | --- |
| 网格换色 | OKLab 预乘波次（追加 9 ms/格、插入/压缩 3 ms/格、切换模型 1.4 ms/格，总长封顶 360 ms；单格过渡 240 ms） | 立即切换 | 立即切换 |
| 读数与图例数字 | 从当前显示值起以 400 ms ease-out 三次曲线滚动 | 立即切换 | 立即切换 |
| 折叠扫描 | 720 ms 从最旧到最新依次变暗扫描（0.35 → 0.5）后落定 | 立即落定 | 立即落定 |
| 自动压缩延迟 | 越过阈值后 540 ms、切换小模型后 600 ms 启动 | 立即启动 | 立即启动 |
| 状态行 | 原地交叉淡化（旧行 100 ms 淡出，新行 160 ms 淡入并上移 3 px） | 立即替换 | 立即替换 |
| 图例悬停隔离 | 160 ms 渐变（其余格子 `0.28`，其余行 `0.45`） | 立即切换 | 立即切换 |

## 无障碍与键盘

- 卡片外层作为具名 `region`（`"Context window"`）呈现，网格提供完整描述当前模型、已用/窗口 token、各分类用量与压缩阈值的无障碍文本（仅在离散变更时更新，不在动画每帧刷新）。
- 图例使用 `list` 角色，每行完整朗读分类名、token 数和占比，因此不依赖颜色传达信息；悬停或点击仅用于视觉隔离。
- 模型切换胶囊设置 `aria-haspopup="menu"`、`aria-expanded`，下拉菜单项使用 `menu` / `menuitemradio` 与 `aria-checked`。
- 礼貌型实时区域（`aria-live="polite"`）会播报发送、附加、模型切换、阈值警告与压缩结果；在 `Summarizing` 折叠期间，键盘焦点会暂存至隐藏状态占位节点，折叠完成后自动交还原按钮（或 Send message）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在模型切换胶囊、Send message、Attach file、可选 Trim/Clear 与 Compact now 之间移动焦点。 |
| `Enter` / `Space` | 在胶囊上打开模型菜单，在菜单中确认选中的模型，或触发当前聚焦的底栏操作。 |
| `ArrowUp` / `ArrowDown` | 在胶囊上打开菜单，或在模型单选菜单项之间循环切换。 |
| `Escape` | 关闭模型菜单并将焦点返回至模型胶囊。 |

## API 参考

`ContextWindow` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoCompact` | `bool` | `true` | 越过阈值 540 ms 后或切换到更小模型 600 ms 后是否自动折叠较早消息。 |
| `ContainerWidthOverride` | `double?` | `null` | 固定容器宽度覆盖值，用于测试 640 px 堆叠图例与 420 px 紧凑页眉布局。 |
| `KeepRecentMessages` | `int` | `2` | 压缩时保留在末尾的最新对话消息条数。 |
| `Labels` | `ContextWindowLabels` | `Default` | 所有可见文案、格式化回调与读屏标签配置。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例覆盖 `Full` / `Reduced` / `Off` 动效等级。 |
| `SelectedModel` | `ContextWindowModel?` | `First model` | 当前选中的模型，决定胶囊显示与 200 格预算计算。 |
| `ShowBudgetBar` | `bool` | `true` | 是否在 200 格网格上方显示 5 px 比例分段预算条。 |
| `ShowClearAction` | `bool` | `false` | 是否在底栏显示可选的“Clear”按钮。 |
| `ShowTrimAction` | `bool` | `false` | 是否在底栏显示可选的“Trim oldest”按钮。 |
| `Threshold` | `double` | `0.80` | 触发压缩的窗口占比（`0.01..1.0`），同时决定虚线所在行边界。 |
| `Files` | `IReadOnlyList<ContextWindowTurn>?` | `null` | Attach file 追加的预设文件列表（`null` 使用内置 3 个文件，空列表隐藏该按钮）。 |
| `InitialItems` | `IReadOnlyList<ContextWindowItem>?` | `null` | 初始预算条目种子；与 `Items` 均为 `null` 时加载默认示例会话。 |
| `Items` | `IReadOnlyList<ContextWindowItem>?` | `null` | 窗口中的受控条目列表；设置后优先于 `InitialItems`。 |
| `Models` | `IReadOnlyList<ContextWindowModel>?` | `Atlas 1 / Cirrus M / Kestrel S` | 可选模型列表，包含窗口容量、输出预留与可选 SVG 徽标。 |
| `Turns` | `IReadOnlyList<ContextWindowTurn>?` | `null` | Send message 追加的预设轮次列表（`null` 使用内置 5 轮，空列表隐藏该按钮）。 |
| `OnCompacted` | `Action<long>?` | `null` | 压缩完成时触发，传入生成的摘要 token 数。 |
| `OnCompactedDetail` | `Action<ContextWindowCompactedEventArgs>?` | `null` | 压缩完成时触发，传入折叠消息详情、前后总 token 与触发原因。 |
| `OnItemsChanged` | `Action<ContextWindowItemsChangedEventArgs>?` | `null` | 条目因发送、附加、添加、裁剪、清空、重置或压缩发生变化后触发。 |
| `OnModelChanged` | `Action<ContextWindowModel>?` | `null` | 通过胶囊或 `SelectModel` 切换模型后触发。 |
| `OnReady` | `Action<ContextWindow>?` | `null` | 组件完成初始化挂载后触发，便于宿主命令式驱动。 |
| `Summarizer` | `Func<IReadOnlyList<ContextWindowItem>, long>?` | `6% (4K..24K)` | 可选的自定义摘要 token 估算回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |
| `ActiveModel` | `ContextWindowModel?` | `只读` | 由 `SelectedModel` 与 `Models` 解析得到的当前生效模型。 |
| `CanCompact` | `bool` | `只读` | 当前可折叠消息数量是否超过 `KeepRecentMessages`。 |
| `FreeTokens` | `long` | `只读` | 扣除已用条目与输出预留后的剩余空闲 token 数。 |
| `IsCompactHeader` | `bool` | `只读` | 当前是否处于紧凑页眉断点（`<= 420 px`）。 |
| `IsOver` | `bool` | `只读` | 用量是否已达到或超过阈值或窗口总上限。 |
| `IsStacked` | `bool` | `只读` | 当前是否处于堆叠图例断点（`<= 640 px`）。 |
| `IsWarning` | `bool` | `只读` | 用量是否已进入接近阈值预警区（`Threshold` 的 85%）。 |
| `Phase` | `ContextWindowPhase` | `只读` | 当前所处压缩阶段（`Idle` 或 `Summarizing`）。 |
| `UsedTokens` | `long` | `只读` | 当前所有条目的 token 总和。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理、OKLab 波次与滚动数字动画。 |
| `Reduced` | `1` | 减弱动效：短交叉淡化，省略波次扫过与数字滚动。 |
| `Off` | `2` | 关闭动效：格子换色、读数与状态立即定格，不启用空闲循环。 |

### `ContextWindowCategory` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `System` | `0` | 系统提示词及其他固定指令。 |
| `Tools` | `1` | 工具定义（函数声明、已连接的服务器）。 |
| `Files` | `2` | 附加文件与记忆内容；压缩操作永不折叠此类条目。 |
| `Summary` | `3` | 替代已折叠消息生成的摘要；不会再次被折叠。 |
| `Messages` | `4` | 对话轮次（用户消息、工具结果、助手回复）；压缩会折叠其中较旧的条目。 |

### `ContextWindowChange` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Sent` | `0` | Send message 添加了下一轮对话。 |
| `Attached` | `1` | Attach file 添加了下一个文件。 |
| `Added` | `2` | 宿主代码通过 `AddItem` 添加了条目。 |
| `Compacted` | `3` | 压缩将较早消息折叠为摘要。 |
| `Trimmed` | `4` | Trim 移除了最旧的可移除条目。 |
| `Cleared` | `5` | Clear 清空了对话消息与摘要。 |
| `Reset` | `6` | Reset 恢复了初始条目。 |

### `ContextWindowCompactReason` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Manual` | `0` | 用户点击 Compact now 或代码调用 `Compact()`。 |
| `Threshold` | `1` | 发送消息、附加文件或 `AddItem` 使总量越过压缩阈值。 |
| `ModelSwitch` | `2` | 切换到更小窗口的模型后，现有用量超过新阈值。 |

### `ContextWindowCompactedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `FoldedItems` | `IReadOnlyList<ContextWindowItem>` | `—` | 本次压缩中被折叠的对话条目列表。 |
| `FoldedCount` | `int` | `—` | 被折叠的对话消息数量。 |
| `FoldedTokens` | `long` | `—` | 被折叠消息释放的原始 token 总数。 |
| `SummaryTokens` | `long` | `—` | 折叠后写入摘要条目的 token 数。 |
| `Before` | `long` | `—` | 压缩前的已用总 token 数。 |
| `After` | `long` | `—` | 压缩后的已用总 token 数。 |
| `Reason` | `ContextWindowCompactReason` | `—` | 触发本次压缩的原因（`Manual`、`Threshold` 或 `ModelSwitch`）。 |
| `IsAutomatic` | `bool` | `—` | 是否为自动触发（`Threshold` 或 `ModelSwitch`）。 |
| `SavedTokens` | `long` | `—` | 本次压缩净节省的 token 数（`Before - After`）。 |

### `ContextWindowItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 条目的稳定唯一标识。 |
| `Label` | `string` | `—` | 用于状态栏与无障碍播报的简短标签。 |
| `Category` | `ContextWindowCategory` | `—` | 所属预算分类，决定网格顺序及是否参与折叠。 |
| `Tokens` | `long` | `—` | 该条目占用的 token 数。 |

### `ContextWindowItemsChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<ContextWindowItem>` | `—` | 变更后的窗口条目列表。 |
| `Change` | `ContextWindowChange` | `—` | 触发列表变更的操作类型。 |
| `Item` | `ContextWindowItem?` | `—` | 本次新增、移除或生成的摘要条目（如适用）。 |

### `ContextWindowLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Region` | `string` | `—` | 卡片外层 `region` 的无障碍名称。 |
| `OfTokens` | `Func<string, string>` | `—` | 读数旁窗口上限后缀格式化回调（如 `"of 1M tokens"`）。 |
| `Used` | `string` | `—` | 已用百分比后的文本（如 `"used"`）。 |
| `FreeTokens` | `Func<string, string>` | `—` | 剩余空闲 token 文案格式化回调（如 `"532K free"`）。 |
| `CellSize` | `Func<string, string>` | `—` | 网格左下角单格容量说明格式化回调。 |
| `CompactsAt` | `Func<int, string>` | `—` | 网格右下角压缩阈值说明格式化回调（如 `"Compacts at 80%"`）。 |
| `SystemPrompt` | `string` | `—` | `ContextWindowCategory.System` 的图例名称。 |
| `Tools` | `string` | `—` | `ContextWindowCategory.Tools` 的图例名称。 |
| `Files` | `string` | `—` | `ContextWindowCategory.Files` 的图例名称。 |
| `Summary` | `string` | `—` | `ContextWindowCategory.Summary` 的图例名称。 |
| `Messages` | `string` | `—` | `ContextWindowCategory.Messages` 的图例名称。 |
| `Free` | `string` | `—` | 未分配空闲空间的图例名称。 |
| `Reserve` | `string` | `—` | 输出预留空间的图例名称。 |
| `NoSummary` | `string` | `—` | 尚未生成摘要时 Summary 图例行显示的占位文案。 |
| `SummaryItem` | `string` | `—` | 自动生成摘要 `ContextWindowItem` 的默认标签。 |
| `Legend` | `string` | `—` | 分类图例列表的无障碍名称。 |
| `LegendRow` | `Func<string, string, string, string>` | `—` | 按分类名、token 数和占比生成图例行读屏文本的回调。 |
| `Send` | `string` | `—` | Send message 按钮文案。 |
| `Attach` | `string` | `—` | Attach file 按钮文案。 |
| `Compact` | `string` | `—` | Compact now 按钮文案。 |

### `ContextWindowModel` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 模型选项的稳定唯一标识。 |
| `Name` | `string` | `—` | 胶囊和下拉菜单中显示的模型名称。 |
| `WindowTokens` | `long` | `—` | 上下文窗口总容量（token）。 |
| `ReserveTokens` | `long` | `—` | 在窗口末尾为模型回复保留的输出 token 数。 |
| `Mark` | `SvgDocument?` | `—` | 可选的 24 × 24 描边 SVG 模型徽标。 |
| `MarkColor` | `Color?` | `—` | `Mark` 的可选着色。 |
| `Window` | `long` | `—` | `WindowTokens` 的兼容别名。 |
| `Reserve` | `long` | `—` | `ReserveTokens` 的兼容别名。 |

### `ContextWindowPhase` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 空闲状态，操作按钮和模型切换器可用。 |
| `Summarizing` | `1` | 正在将较早消息折叠为摘要，操作按钮和模型切换器暂时禁用。 |

### `ContextWindowTurn` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 添加该轮次或附件时在状态行播报的简短名称。 |
| `Tokens` | `long` | `—` | 该轮次或附件新增的 token 数。 |

## 相关组件

- [Progress](/arc/progress)：用于展示单一配额或完成进度的线性进度条。
- [Prompt cache](/arc/prompt-cache)：展示共享提示前缀在请求间命中的缓存视图。
- [Agent loop](/arc/agent-loop)：按步骤展示智能体收集上下文与推理的循环流程。
- [Agent status](/arc/agent-status)：紧凑的实时智能体活动状态胶囊。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Model picker](/arc/model-picker)：包含模型能力、上下文上限与定价的完整模型选择器。

## 源码

- `src/AwA.Arc.Special.Ai.Ops/Ai/ContextWindow.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
