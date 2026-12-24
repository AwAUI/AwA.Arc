---
title: "工具调用"
summary: "可展开的智能体工具调用卡片：展示运行状态、List/Table/JSON/Text 结构化输出、行内 Retry/Allow/Deny 操作以及 ToolCallGroup 回合分组。"
---

<Demo name="Interactive tool invocation card" />

## 何时使用

`ToolCall` 用于呈现智能体对话记录中的单次工具调用：包含 `16 px` 工具图标、自然语言动词短语标题、等宽元信息（如 `"4 results · 1.2s"`）、语义状态图标以及可展开的输入/输出面板。配套的 `ToolCallGroup` 可将同一轮回复中的多次工具调用归并至一张紧凑卡片，顶部带有重叠工具图标栈与汇总标题（`"Using 3 tools"` / `"Used 4 tools"`），并在全部完成后支持 `AutoCollapse` 自动收起。

- **展示智能体执行明细**：在聊天流或运行日志中保留简洁摘要，参数与返回值只需一次点击即可展开核查。
- **人在回路审批（Human-in-the-loop）**：对发消息、写库等敏感调用展示强调色边框、影响说明以及行内 **Deny / Allow** 按钮。
- **可恢复的调用失败**：超时或报错的工具调用在原地显示错误原因与 **Retry** 重试按钮。
- **调试与审计**：支持一键复制格式化的输入参数、结构化输出或错误诊断信息。

## 何时不用

- **按步骤推进的多阶段任务清单**：请使用 [Agent plan](/arc/agent-plan)，`ToolCall` 代表单次工具执行而非计划列表。
- **整次智能体运行的单一状态胶囊**：请使用 [Agent status](/arc/agent-status)。
- **普通对话消息或静态代码展示**：对话文本请用 [Chat thread](/arc/chat-thread)，静态源码展示请用 [Code block](/arc/code-block)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与智能体类控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

传入 `ToolCallItem` 即可渲染带 `16 px` 圆角外框的独立卡片；嵌入容器或分组时可设置 `IsFlush="true"` 去掉外框：

```xml
@using AwA.Arc.Special.Ai

<ToolCall
    DefaultExpanded="true"
    ShowLiveDuration="true"
    Item="@(new ToolCallItem(
        "tc-tickets",
        "Tracker",
        "Searched tickets in finance/close",
        ToolCallStatus.Success,
        [new("project", "finance/close"), new("limit", "10")],
        Summary: "4 results",
        DurationMs: 1180) { ToolMark = ArcIcons.Inbox })" />
```

### C# 代码与 `ToolCallGroup` 组合用法

使用 `ToolCallGroup` 将一轮回复的所有工具调用聚合在一起。由宿主异步驱动状态流转时，可绑定 `OnApprove` / `OnDeny` / `OnRetry`（在独立 `ToolCall` 中设置 `ManagedActions = true` 即可关闭本地默认自模拟切换）：

```csharp
using AwA.Arc.Special.Ai;

var call = new ToolCallItem(
    "tc-post",
    "Slack",
    "Post monthly close summary to #finance-ops",
    ToolCallStatus.Approval,
    [new("channel", "#finance-ops"), new("period", "2026-10")],
    Message: "Posts a message visible to 18 workspace members.")
{
    ToolMark = ArcIcons.Send,
    RunningTitle = "Posting monthly close summary to #finance-ops",
};

var group = new ToolCallGroup
{
    Items = [call],
    IsActive = true,
    AutoCollapse = true,
    ShowLiveDuration = true,
    OnApprove = item => RunApprovedToolAsync(item),
    OnDeny = item => MarkDenied(item),
    OnRetry = item => RetryToolAsync(item),
};
```

## 示例

### ToolCallGroup 与 ToolCallSimulation 实时回放

`ToolCallGroup` 将一轮对话中的全部调用收敛为一张安静卡片：头部展示最多 4 个重叠 `ToolCallMarkStack` 图标圆盘（`20 px`、`4 px` 重叠）与微光 `"Using N tools"` 文案，各行以 `20 ms` 间隔错开滑入，并在全部结束后 `450 ms` 自动折叠（`AutoCollapse`）。

<Demo name="ToolCallGroup with live ToolCallSimulation replay" />

### 结构化输出：List、Table、着色 JSON 与 Error

根据 `StructuredOutput`（或自动解析 `Output` 中的 JSON/文本）自动切换视图：支持 `ToolCallListOutput`（`32 px` 行高、超出 5 行折叠）、`ToolCallTableOutput`（`30 px` 等宽表格、超出 5 行折叠）、`ToolCallJsonOutput`（无反射 OKLab 语法着色、超出 10 行折叠）与 `ToolCallTextOutput` / 错误诊断换行展示。

<Demo name="Structured outputs: List, Table, Tinted JSON & Error" />

### 紧凑 (< 440 px) 与极窄 (< 370 px) 响应式断点

宽度低于 `440 px` 时，操作按钮折行到说明文字下方，展开区左侧缩进从 `38 px` 收窄至 `12 px`，元信息仅保留耗时；低于 `370 px` 时元信息自动隐藏，全程零 DOM 重建。

<Demo name="Compact (< 440 px) & Tight (< 370 px) responsive breakpoints" />

## 结构与状态

1. **行头（最小高度 `40 px`）**：`16 px` 工具图标 `ToolMark`、微光或交叉上浮切换的动词标题（`RunningTitle`、`ApprovalTitle`、`ErrorTitle` 或 `Title`）、等宽元信息（`Summary · Duration` 或实时计时器）、行内胶囊按钮（`Error` 态显示 **Retry**，`Approval` 态显示 **Deny / Allow**）、`16 px` 矢量状态图标及弹簧旋转箭头。
2. **原因说明行**：在 `Error` 或 `Approval` 状态下于标题下方显示 `12 px` 说明文本（`item.Message`）。
3. **输入/输出展开区**：弹簧高度动画包裹的等宽 Input 键值网格与格式化 Output 容器（或自定义 `OutputTemplate`），均配有一键 **Copy → Check** 按钮（保持 `1.9 s`）及 `"Show N more"` / `"Show less"` 弹簧折叠按钮。
4. **空状态行**：将 `Item` 显式设为 `null` 时展示弱化扳手图标与 `"No tool call"`，不可展开。

### 输出类型对比

| 类型 | 视觉呈现 | 折叠阈值 | 剪贴板复制格式 |
| --- | --- | --- | --- |
| `ToolCallListOutput` | 等宽前缀编号、标题与标签（`32 px` 行高） | 超过 5 行后折叠 | 每条占一行 |
| `ToolCallTableOutput` | 表头与等宽单元格（`30 px` 行高，支持横向滚动） | 超过 5 行后折叠 | 含表头的制表符分隔行 |
| `ToolCallJsonOutput` | 两空格缩进、语法着色 JSON（`20 px` 行高） | 超过 10 行后折叠 | 格式化 JSON 字符串 |
| `ToolCallTextOutput` | 保留换行符的纯文本段落 | 从不折叠 | 原始文本 |

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。回调均采用标准 C# 委托（`Action<T>`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

所有动画运行在单个 `UIClock` 循环上，空闲时零计时器、零逐帧 DOM 重建，并遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：

| 变化 | 完整 (`Full`) | 减弱 (`Reduced`) | 关闭 (`Off`) |
| --- | --- | --- | --- |
| 展开 / 收起面板与折叠区 | 弹簧高度变化；内容在 `160 ms` 内淡入 | 立即调整高度 | 立即完成 |
| 状态矢量图标 | `Running` 态 `450°/s` 旋转指示器；`Success` 态 `330 ms` 对勾描边绘制 | 静止呼吸状态灯 | 立即切换 |
| 标题与组头文本替换 | 新文本 `240 ms` 上浮 `0.3 em` 淡入，旧文本 `-0.24 em` 上移淡出 | `130 ms` 透明度淡化 | 立即替换 |
| 运行中微光 | 活跃标题与 `"Using N tools"` 每 `1.8 s` 扫过一次微光 | 静止文本 | 静止文本 |
| 分组展开行入场 | 各行间隔 `20 ms` 错开，带 `6 px` 弹簧下落定位 | 立即显示 | 立即显示 |

## 无障碍与键盘

- 每一行与分组头均使用真实按钮暴露 `aria-expanded`，并组合工具名、短语、状态文本与元信息生成完整 `aria-label`。
- 状态绝不单靠颜色区分：五种 `ToolCallStatus` 各有独立矢量图形（旋转圈、对勾、告警圆、盾牌问号、禁止符）与明确语义文案。
- **Retry**、**Allow**、**Deny** 通过 `Labels.ActionName(action, title)` 绑定具体调用目标（如 `"Allow: Post monthly close summary to #finance-ops"`）。
- 礼貌实时区域（`role="status"`、`aria-live="polite"`）播报状态变更、复制确认以及模拟运行说明。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在分组标题、各工具调用行、行内 **Retry / Deny / Allow** 按钮、复制按钮与展开/收起折叠按钮间移动焦点。 |
| `Enter` / `Space` | 展开或收起分组或调用行，或触发聚焦的操作、复制与折叠按钮。 |

## 响应式与性能说明

- **响应式断点**：独立 `ToolCall` 最宽拉伸至 `560 px`（放在 `ToolCallGroup` 内通过 `IsFlush` 去除外框）。低于 `440 px`（`IsCompact`）时元信息仅保留耗时，说明文字允许换行，按钮下移至说明下方，主体左侧缩进从 `38 px` 缩至 `12 px`；低于 `370 px`（`IsTight`）时隐藏元信息。宽表格与长 JSON 在独立滚动容器内横向滚动，不会撑宽卡片。
- **零反射 NativeAOT 安全 JSON**：`ToolCallJsonOutput` 基于 `System.Text.Json.Nodes` 与自研轻量分词器（`ToolCallJson`）绘制在保留式 `DrawingSurface` 上，完全兼容 NativeAOT 裁剪。

## API 参考

`ToolCall` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultExpanded` | `bool` | `true`（`IsFlush` 时为 `false`） | 非受控模式下（`IsExpanded` 为 `null`）的初始展开状态。 |
| `IsExpanded` | `bool?` | `null` | 受控展开状态；为 `null` 时由组件内部管理展开与折叠。 |
| `IsFlush` | `bool` | `false` | 去掉 `16 px` 独立外框，用于无缝嵌入 `ToolCallGroup`。 |
| `Item` | `ToolCallItem?` | `默认演示项` | 工具调用数据载荷；显式设为 `null` 可展示 `"No tool call"` 空状态。 |
| `Labels` | `ToolCallLabels` | `Default` | 标题、复制提示、折叠文本、按钮与无障碍播报的完整本地化表。 |
| `ManagedActions` | `bool` | `false` | 为 `true` 时点击 Allow/Deny/Retry 仅触发回调而不自动修改内部状态。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例动效覆盖（`Full` / `Reduced` / `Off`）；为 `null` 时跟随 `ArcThemeManager`。 |
| `ShowLiveDuration` | `bool` | `false` | `Running` 状态下实时显示等宽经过时间计时器（零 DOM 重建）。 |
| `OnApprove` | `Action<ToolCallItem>?` | `null` | 用户在 `Approval` 调用上点击 **Allow** 时触发。 |
| `OnCopied` | `Action<ToolCallItem, string>?` | `null` | 用户复制 Input、Output 或 Error 文本时触发。 |
| `OnDeny` | `Action<ToolCallItem>?` | `null` | 用户在 `Approval` 调用上点击 **Deny** 时触发。 |
| `OnExpandedChanged` | `Action<bool, bool>?` | `null` | 展开状态改变时触发，参数为 `(expanded, isAutomatic)`。 |
| `OnReady` | `Action<ToolCall>?` | `null` | 组件初始化挂载完成后触发，传出当前 `ToolCall` 实例。 |
| `OnRetry` | `Action<ToolCallItem>?` | `null` | 用户在 `Error` 调用上点击 **Retry** 时触发。 |
| `OutputTemplate` | `Func<ToolCallItem, Node?>?` | `null` | 自定义结果渲染器；返回 `null` 时回退到内置输出视图。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根节点的未匹配属性集合。 |
| `DisplayedItem` | `ToolCallItem` | `—` | 只读属性，返回当前屏幕上渲染的调用项。 |
| `EffectiveExpanded` | `bool` | `true` | 只读属性，表示当前 Input/Output 面板是否处于展开状态。 |
| `EffectiveStatus` | `ToolCallStatus` | `Approval` | 只读属性，返回当前有效展示的执行状态。 |
| `IsEmpty` | `bool` | `false` | 只读属性，表示 `Item` 是否被显式设为 `null`。 |
| `MetaText` | `string?` | `—` | 只读属性，返回当前行头右侧展示的元信息字符串。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧高度展开、旋转指示器、对勾描边绘制与文本上浮切换。 |
| `Reduced` | `1` | 减弱动效：保留透明度淡化与静止呼吸图标，取消位移与旋转动画。 |
| `Off` | `2` | 关闭动效：展开、状态切换与文本替换立即完成。 |

### `ToolCallArgument`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Key` | `string` | `""` | 在等宽 Input 网格中展示的参数键名。 |
| `Value` | `string` | `""` | 与 `Key` 配对的参数值字符串。 |

### `ToolCallItem`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定唯一标识符，确保状态变化时保留行的展开状态。 |
| `ToolName` | `string` | `—` | 读屏器在标题前朗读的工具名称（如 `"Tracker"`）。 |
| `Title` | `string` | `—` | 已完成状态下的过去时动词短语标题。 |
| `Status` | `ToolCallStatus` | `—` | 执行状态（`Running`、`Success`、`Error`、`Approval`、`Denied`）。 |
| `Arguments` | `IReadOnlyList<ToolCallArgument>` | `—` | 展示在 Input 区域的键值参数列表。 |
| `Summary` | `string?` | `null` | 行头右侧展示的简短结果摘要（为 `null` 时从输出自动推导）。 |
| `Message` | `string?` | `null` | `Error` 或 `Approval` 状态下标题下方显示的原因或影响说明。 |
| `Output` | `string?` | `null` | 未提供 `StructuredOutput` 时自动解析为 JSON 或纯文本的原始输出。 |
| `DurationMs` | `int?` | `null` | 未提供 `Duration` 时使用的执行耗时（毫秒）。 |
| `Input` | `IReadOnlyList<ToolCallArgument>` | `—` | 指向 `Arguments` 的兼容别名属性。 |
| `ToolMark` | `SvgDocument?` | `null` | `24 × 24` 描边工具图标（行内 `16 px`、分组堆叠 `12 px`）；`null` 时使用扳手图标。 |
| `ToolMarkColor` | `Color?` | `null` | 可选 `ToolMark` 显式着色；为 `null` 时跟随主题前景色。 |
| `RunningTitle` | `string?` | `null` | `Running` 状态下显示的现在进行时短语；为 `null` 时回退到 `Title`。 |
| `ApprovalTitle` | `string?` | `null` | `Approval` 状态下显示的请求短语；为 `null` 时回退到 `Title`。 |
| `ErrorTitle` | `string?` | `null` | `Error` 状态下显示的失败短语；为 `null` 时回退到 `Title`。 |
| `StructuredOutput` | `ToolCallOutput?` | `null` | 显式结构化输出对象（`List`、`Table`、`Json` 或 `Text`）。 |
| `Duration` | `TimeSpan?` | `null` | 显式执行时长；优先级高于 `DurationMs`。 |
| `EffectiveDuration` | `TimeSpan?` | `null` | 综合 `Duration` 与 `DurationMs` 解析出的有效时长。 |
| `EffectiveOutput` | `ToolCallOutput?` | `null` | 综合 `StructuredOutput` 或自动解析 `Output` 得到的最终输出对象。 |

### `ToolCallLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Input` | `string` | `"Input"` | 等宽 Input 参数区上方标题。 |
| `Output` | `string` | `"Output"` | Output 结果区上方标题。 |
| `Error` | `string` | `"Error"` | 处于 `Error` 状态时替代 `Output` 的标题。 |
| `CopyInput` | `string` | `"Copy input"` | Input 复制按钮的无障碍名称。 |
| `CopyOutput` | `string` | `"Copy output"` | Output 复制按钮的无障碍名称。 |
| `CopyError` | `string` | `"Copy error"` | Error 复制按钮的无障碍名称。 |
| `Copied` | `string` | `"Copied"` | 复制成功后追加在实时播报中的确认文本。 |
| `CopyFailed` | `string` | `"Copy failed"` | 剪贴板写入失败时的播报后缀。 |
| `ShowMoreLines` | `Func<int, string>` | `—` | 带有 `n` 行折叠内容的 JSON/文本折叠按钮文本。 |
| `ShowMoreRows` | `Func<int, string>` | `—` | 带有 `n` 行折叠内容的列表/表格折叠按钮文本。 |
| `ShowLess` | `string` | `"Show less"` | 全部展开后的收起按钮文本。 |
| `EmptyTitle` | `string` | `"No tool call"` | `Item` 显式为 `null` 时显示的空状态标题。 |
| `Retry` | `string` | `"Retry"` | 失败调用行内重试按钮的文本。 |
| `Allow` | `string` | `"Allow"` | 等待审批调用行内允许按钮的文本。 |
| `Deny` | `string` | `"Deny"` | 等待审批调用行内拒绝按钮的文本。 |
| `ActionName` | `Func<string, string, string>` | `—` | 格式化操作按钮无障碍名称的函数（如 `"Allow: Post note"`）。 |
| `DeniedMeta` | `string` | `"Denied"` | 已拒绝调用在行头右侧显示的弱化元信息文本。 |
| `ApprovalPlaceholder` | `string` | `—` | 等待审批时输出区的占位提示文本。 |
| `DeniedPlaceholder` | `string` | `—` | 被拒绝调用的输出区占位提示文本。 |
| `RunningPlaceholder` | `string` | `—` | 运行中调用的输出区占位提示文本。 |

### `ToolCallOutput`（抽象基类）

| 子类 | 数据结构 | 默认折叠阈值 | 说明 |
| --- | --- | --- | --- |
| `ToolCallListOutput` | `IReadOnlyList<ToolCallListEntry>` | `5 行` | `32 px` 紧凑列表项，含等宽前导标识、标题与标签。 |
| `ToolCallTableOutput` | `Columns` + `Rows` | `5 行` | `30 px` 等宽表格行，支持横向滚动与制表符分隔复制。 |
| `ToolCallJsonOutput` | `JsonNode?` | `10 行` | 兼容 NativeAOT 的两空格缩进语法着色 JSON 块。 |
| `ToolCallTextOutput` | `string` | `不折叠` | 保留换行符的纯文本结果或已发送消息预览。 |

### `ToolCallStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Running` | `0` | 调用执行中：标题扫过微光并显示旋转指示器。 |
| `Success` | `1` | 调用成功：绘制对勾，显示摘要与耗时。 |
| `Error` | `2` | 调用失败：标题下方显示原因并提供行内重试按钮。 |
| `Approval` | `3` | 等待人工审批：强调色轮廓、说明行与 Deny / Allow 按钮。 |
| `Denied` | `4` | 已被用户拒绝，未实际执行。 |

## 相关组件

- [Agent status](/arc/agent-status)：展示整次智能体运行状态的紧凑胶囊组件。
- [Agent plan](/arc/agent-plan)：智能体执行前的步骤清单组件。
- [Agent timeline](/arc/agent-timeline)：按统一时间轴回放多智能体步骤的轨迹视图。
- [Reasoning block](/arc/reasoning-block)：展示模型思考过程的可折叠推理块。
- [Code block](/arc/code-block)：带语法高亮与复制功能的静态代码展示块。

## 源码

- `src/AwA.Arc.Special.Ai.Agents/Ai/ToolCall.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
