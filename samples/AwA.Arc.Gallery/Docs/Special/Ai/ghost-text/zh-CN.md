---
title: "幽灵补全文本"
summary: "行内 AI 预测自动补全输入框：停顿后在光标处以柔和墨色续写建议，按 Tab 整段接受、Cmd/Ctrl+Right 逐词接受、Escape 关闭。"
---

<Demo name="Interactive inline AI autocomplete" />

## 何时使用

`GhostText` 是一个在用户停顿前绝不打扰的 AI 辅助文本编辑器。当用户停止输入超过防抖时间 `Delay`（默认 `220 ms`）且去除空白后达到 `MinLength`（`3` 个字符）时，柔和的幽灵补全文字会直接接续在光标后方的同一段落中。按下 `Tab` 通过 OKLab 墨色融合原地接受整段建议，按 `Cmd/Ctrl+Right`（或 `Alt/Option+Right`）逐词接受，按 `Alt+]` 轮换多候选，按 `Escape` 则淡出关闭。

- **长文本业务输入**：拉取请求描述、邮件正文、客服回复、工单详情、更新日志与 CRM 备注。
- **简短单行字段**：邮件主题、提交信息或任务标题，用一句话续写显著减少敲击次数。
- **不打断打字流**：任何需要静候停顿再给出建议、且必须经按键确认才落笔的输入场景。

## 何时不用

- **直接发送消息的聊天框**：请使用 [AI composer](/arc/ai-composer) 或 [Dictation button](/arc/dictation-button)。
- **需要逐块接受/拒绝的代码 Diff 建议**：请使用 [Code suggestion](/arc/code-suggestion)。
- **从已知离散枚举中选取**：请使用 [Combobox](/arc/combobox) 或 [Command palette](/arc/command-palette)。
- **普通表单输入或密码/卡号等敏感字段**：请使用 [Textarea](/arc/textarea) 或 [Input](/arc/input)，避免向外部模型发送敏感内容。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Special.Ai

<GhostText Label="Release summary"
           Placeholder="Start typing to trigger inline AI completion..."
           Rows="3"
           MaxRows="8"
           DelayMs="250"
           SuggestAsync="@StreamSuggestion"
           OnAcceptedDetail="@HandleAccepted" />
```

### C# 编程式用法

```csharp
@using System.Runtime.CompilerServices
@using AwA.Arc.Special.Ai

var field = new GhostText
{
    Label = "Commit message",
    Model = new GhostTextModel("GPT-4o mini"),
    Rows = 3,
    MaxRows = 10,
    SuggestAsync = (text, cancellationToken) =>
        GhostTextResponse.FromStream(StreamCompletionAsync(text, cancellationToken)),
    OnAcceptedDetail = e => Analytics.Track($"accepted_{e.Mode}", e.AcceptedText.Length),
    OnDismissedDetail = e => Analytics.Track("dismissed", e.Suggestion.Length),
};

async IAsyncEnumerable<string> StreamCompletionAsync(
    string text,
    [EnumeratorCancellation] CancellationToken cancellationToken)
{
    await foreach (var chunk in completionApi.StreamAsync(text, cancellationToken))
    {
        yield return chunk;
    }
}
```

简单同步补全可使用 `Suggest`；需要异步、流式（`GhostTextResponse.FromStream`）或多候选时使用 `SuggestAsync`（`GhostTextSuggest`）或 `SuggestCandidates`。若上下文不适合补全，返回 `null` 即可安静跳过而不会闪现 `Thinking`。每次按键都会重置防抖计时并取消尚未完成的上一轮请求。

### 结构组成

1. **上方标签（仅 `IsMultiline`）**：可选的静谧行标题（`Label`）。
2. **统一段落编辑器**：由保留渲染的 `DrawingSurface`（`GhostTextEditorEngine`）在同一段落排版中混合绘制用户实色正文、柔和幽灵续写与 `530 ms` 闪烁光标，并在 `Rows` 与 `MaxRows` 之间以无回弹 `180 ms` 高度缓动伸缩。
3. **底栏 / 行尾条**：包含可选 `Footer` 说明、快捷键提示（`⌘ → word`、`Esc dismiss`、`Alt+] next`，宽度低于 `520 px` 时自动隐藏）以及 `24 px` 胶囊状态芯片（`GhostTextChipEngine`）。

### 建议状态

| `GhostTextStatus` | 胶囊芯片显示 | 编辑器内容 |
| --- | --- | --- |
| `Idle` | 模型徽标与名称（`Model` / `ModelName`） | 仅用户正文 |
| `Thinking` / `Loading` | 微光动画 `"Thinking"` | 仅用户正文 |
| `Ready` | `Tab` 键帽与 `"to accept"`（触屏为 `"Tap to accept"`） | 用户正文后紧接浅色幽灵建议 |
| `Error` | 警示图标与 `"No suggestion · Retry"` | 仅用户正文 |

整段接受后，芯片会短暂显示带对勾的 `"Accepted"`（持续 `1400 ms`），随后恢复为模型名称。

## 示例

### 脚本化实时模拟

在空文本下挂载 `GhostTextSimulation.CreateDefault()`（或自定义 `GhostTextSimulationLine` 脚本）即可播放自动演示：按稳定节奏打字、思考 `520 ms`、每 `90 ms` 流式输出 `3–6` 个词、交替演示 `Tab` 整段接受与逐词接受，并在用户点击或聚焦输入框时立即交出控制权。

<Demo name="Scripted live simulation" />

### 单行与极简无边框变体

设置 `IsMultiline="false"` 会渲染固定 `44 px` 高的单行输入框，随光标横向滚动并将提示与胶囊置于行尾（粘贴的换行符自动转为空格）；设置 `Variant="GhostTextVariant.Plain"` 则去除外边框、背景和焦点环，便于无缝嵌入自定义卡片容器内部。

<Demo name="Single-line & Plain card variants" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnAccepted`、`OnAcceptedDetail`、`OnDismissed`、`OnDismissedDetail`、`OnReady`、`OnStatusChanged`、`OnStatusChangedDetail`、`OnTextChanged`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

所有保留的 `DrawingSurface` 图层由单一 `UIClock` 帧循环驱动，每帧零 DOM 重建，静止后零空闲计时器：

| 变化 | `Full`（完整） | `Reduced`（减弱） | `Off`（关闭） |
| --- | --- | --- | --- |
| 流式幽灵分块 | `140 ms` 仅透明度淡入 | 立即出现 | 立即出现 |
| `Escape` / 失焦退出 | `110 ms` 淡出 | 立即清除 | 立即清除 |
| 接受补全（`Tab` / `Cmd+Right`） | 在 OKLab 空间于 `200 ms` 内从幽灵墨色平滑融入正文墨色 | 立即落定 | 立即落定 |
| 多行高度伸缩 | `180 ms` 无回弹高度缓动（在 `Rows` 至 `MaxRows` 之间） | 立即切换 | 立即切换 |
| 胶囊芯片状态 | 右锚定 `200 ms` 宽度缓动配合 `100/160 ms` 交叉淡化 | 短交叉淡化 | 立即切换 |
| `Thinking` 微光 | 平缓微光扫过 | 静止 | 静止 |

## 无障碍与键盘

- 底层输入控件设置 `aria-label`（取自 `Label` 或 `Rest`），并在 `IsHintVisible` 为 `true` 时挂载说明 `Tab`、逐词接受与 `Escape` 操作的键盘帮助描述（`Labels.KeysDescription`）。
- 幽灵文本仅在绘图表层渲染而不混入真实输入值，避免读屏器误读未接受文本；由礼貌型实时区域（`aria-live="polite"`）统一播报建议完成、接受、取消、失败及 `Notice` 通知。
- 胶囊芯片在 `Error` 状态下可由 `Tab` 到达触发 `Retry suggestion`，而在 `Ready` 状态下按下 `Tab` 直接接受建议且焦点始终停留在光标末尾。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 在 `Ready` 状态下接受完整建议（`AcceptAll()`）；无建议时按常规逻辑移动焦点。 |
| `Cmd+Right` / `Ctrl+Right` / `Alt+Right` | 在 `Ready` 状态下逐词接受（`AcceptWord()`）；无建议时按常规移动光标。 |
| `Alt+]` | 存在多候选列表时切换下一条候选（`NextCandidate()`）。 |
| `Escape` | 关闭当前幽灵建议（`Dismiss()`）；空闲时放行事件以便外层弹窗正常关闭。 |
| 输入匹配前缀 | 原地消耗幽灵前缀而不重发请求；输入不同字符则清除幽灵并在下次停顿后重新请求。 |

## API 参考

`GhostText` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Delay` | `TimeSpan` | `220 ms` | 调用补全解析器前的停顿防抖时长。 |
| `DelayMs` | `int` | `220` | 触发新补全请求前的毫秒级防抖延迟。 |
| `Disabled` | `bool` | `false` | 禁用输入与交互，并将整体透明度降至 `0.55`。 |
| `IsHintVisible` | `bool` | `true` | 是否显示状态胶囊芯片与快捷键提示。 |
| `IsMultiline` | `bool` | `true` | 是否为多行自适应编辑器（`false` 时为 `44 px` 单行带内联芯片）。 |
| `Label` | `string?` | `null` | 多行模式下输入框上方显示的可选静谧标题。 |
| `Labels` | `GhostTextLabels` | `Default` | 全部芯片文案、键帽、提示与读屏播报配置。 |
| `MaxRows` | `int` | `10` | 多行模式开始内部滚动前的最大可见行数。 |
| `MinLength` | `int` | `3` | 发起补全请求前去除首尾空白后的最少字符数。 |
| `Model` | `GhostTextModel?` | `null` | 模型元数据（名称、可选 `12 px` 徽标与颜色）。 |
| `ModelName` | `string` | `"GPT-4o mini"` | 未设置 `Model` 时空闲芯片显示的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | 单实例覆盖 `Full` / `Reduced` / `Off` 动效等级。 |
| `Notice` | `string?` | `null` | 通过实时区域发送的一次性礼貌播报消息。 |
| `Placeholder` | `string` | `"Start typing to trigger inline AI completion..."` | 输入框为空时显示的占位文本。 |
| `Rows` | `int` | `3` | 多行模式下的最小可见行数。 |
| `Simulation` | `GhostTextSimulation?` | `null` | 脚本化自动打字、流式输出与接受演示配置；点击或聚焦即接管。 |
| `Text` | `string?` | `null` | 初始或受控输入文本。 |
| `Variant` | `GhostTextVariant` | `Default` | 外观变体：带边框 `Default`（`Field`）、`Compact` 或无边框 `Plain`。 |
| `Footer` | `string?` | `null` | 多行模式下底栏起始处显示的可选备注文本。 |
| `OnAccepted` | `Action<string>?` | `null` | 接受整段或单词补全时触发，传入被接受文本。 |
| `OnAcceptedDetail` | `Action<GhostTextAcceptedEventArgs>?` | `null` | 接受补全时触发，传入包含 `AcceptedText` 与 `Mode` 的参数。 |
| `OnDismissed` | `Action?` | `null` | 关闭当前建议时触发。 |
| `OnDismissedDetail` | `Action<GhostTextDismissedEventArgs>?` | `null` | 关闭建议时触发，传入被关闭的建议文本。 |
| `OnReady` | `Action<GhostText>?` | `null` | 组件挂载完成时触发，便于调用 `AcceptAll`、`Request`、`FocusField`。 |
| `OnStatusChanged` | `Action<GhostTextStatus>?` | `null` | 补全状态机切换时触发。 |
| `OnStatusChangedDetail` | `Action<GhostTextStatusChangedEventArgs>?` | `null` | 状态切换时触发，传入 `OldStatus` 与 `NewStatus`。 |
| `OnTextChanged` | `Action<string>?` | `null` | 输入框文本发生任何变化时触发。 |
| `Suggest` | `Func<string, string?>?` | `null` | 同步补全解析回调，接收当前全文。 |
| `SuggestAsync` | `GhostTextSuggest?` | `null` | 异步补全解析器，支持返回文本、`Task<string?>`、`IAsyncEnumerable<string>` 或候选列表。 |
| `SuggestCandidates` | `Func<string, IReadOnlyList<string>?>?` | `null` | 可选多候选解析器，配合 `Alt+]` 轮换候选。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |
| `CandidateCount` | `int` | `只读` | 当前建议可用的候选数量。 |
| `CandidateIndex` | `int` | `只读` | 当前激活候选从 0 开始的索引。 |
| `IsStreaming` | `bool` | `只读` | 建议分块当前是否仍在流式到达中。 |
| `Status` | `GhostTextStatus` | `只读` | 当前建议状态（`Idle`、`Thinking`、`Ready`、`Error`）。 |
| `Suggestion` | `string` | `只读` | 当前显示的幽灵建议文本。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整分块淡入、OKLab 墨色融合、高度缓动与胶囊弹簧动画。 |
| `Reduced` | `1` | 减弱动效：短胶囊交叉淡化，省略分块淡入、墨色渐变与高度缓动。 |
| `Off` | `2` | 关闭动效：幽灵文字、高度变化与胶囊状态立即到位。 |

### `GhostTextAcceptMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `All` | `0` | 通过 `Tab`、轻点胶囊或 `AcceptAll()` 接受整条建议。 |
| `Word` | `1` | 通过 `Cmd/Ctrl/Alt+Right` 或 `AcceptWord()` 接受下一个词。 |

### `GhostTextAcceptedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AcceptedText` | `string` | `—` | 并入正文的文本内容（整条建议或单个词）。 |
| `Mode` | `GhostTextAcceptMode` | `—` | 接受模式（`All` 或 `Word`）。 |

### `GhostTextDismissedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Suggestion` | `string` | `—` | 被关闭时仍显示着的剩余幽灵建议文本。 |

### `GhostTextLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultModelName` | `string` | `—` | 未指定模型名称时芯片显示的默认名称。 |
| `Thinking` | `string` | `—` | 等待首批数据块期间芯片显示的微光文案。 |
| `ToAccept` | `string` | `—` | 就绪时 `Tab` 键帽后的文案（`"to accept"`）。 |
| `TapToAccept` | `string` | `—` | 无 `Tab` 键的触屏设备上就绪芯片显示的文案。 |
| `Accepted` | `string` | `—` | 接受建议后芯片短暂显示的确认文案。 |
| `NoSuggestion` | `string` | `—` | 请求失败时错误芯片显示的文案。 |
| `Retry` | `string` | `—` | 错误芯片内重试按钮文案。 |
| `TabKey` | `string` | `—` | `Tab` 键帽显示文本。 |
| `EscapeKey` | `string` | `—` | `Esc` 键帽显示文本。 |
| `MacWordModifier` | `string` | `—` | macOS 上逐词接受修饰键帽文本（`"⌘"`）。 |
| `WordModifier` | `string` | `—` | 非 macOS 平台逐词接受修饰键帽文本（`"Ctrl"`）。 |
| `WordHint` | `string` | `—` | 逐词快捷键修饰符后的说明文案（`"word"`）。 |
| `DismissHint` | `string` | `—` | Escape 键帽后的说明文案（`"dismiss"`）。 |
| `NextKey` | `string` | `—` | 存在多候选时显示的键帽文本（`"Alt+]"`）。 |
| `NextHint` | `string` | `—` | `NextKey` 后的说明文案（`"next"`）。 |
| `AcceptSuggestion` | `string` | `—` | `Ready` 状态下芯片的无障碍名称。 |
| `RetrySuggestion` | `string` | `—` | `Error` 状态下芯片的无障碍名称。 |
| `ModelChip` | `Func<string, string>` | `—` | 空闲状态模型芯片无障碍名称格式化回调。 |
| `KeysDescription` | `string` | `—` | 绑定到输入框的读屏键盘操作说明。 |
| `SuggestionAnnouncement` | `Func<string, string>` | `—` | 建议完成时礼貌型实时区域播报格式化回调。 |

### `GhostTextModel` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 空闲状态胶囊芯片展示的模型名称。 |
| `Mark` | `SvgDocument?` | `—` | 名称旁可选的 `12 px` 描边 SVG 徽标。 |
| `MarkColor` | `Color?` | `—` | `Mark` 的可选着色。 |

### `GhostTextSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Script` | `IReadOnlyList<GhostTextSimulationLine>?` | `—` | 按顺序自动打字并流式补全的脚本行列表。 |
| `Suggest` | `GhostTextSuggest?` | `—` | 用户点击接管手动输入后使用的兜底补全解析器。 |
| `IsRunning` | `bool` | `—` | 脚本化自动打字演示当前是否正在运行。 |

### `GhostTextSimulationLine` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Typed` | `string` | `—` | 模拟脚本逐字输入的前缀文本。 |
| `Reply` | `string` | `—` | 紧接 `Typed` 之后流式输出的幽灵续写内容。 |

### `GhostTextStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 无活动建议与请求，芯片显示模型徽标与名称。 |
| `Thinking` | `1` | 请求进行中等待首批文本，芯片显示微光 `"Thinking"`。 |
| `Loading` | `1` | `Thinking` 的兼容别名。 |
| `Ready` | `2` | 建议已展示在光标处（可能仍在流式到达），按 `Tab` 可接受。 |
| `Error` | `3` | 请求抛出异常或失败，芯片显示 `"No suggestion · Retry"`。 |

### `GhostTextStatusChangedEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldStatus` | `GhostTextStatus` | `—` | 切换前的旧建议状态。 |
| `NewStatus` | `GhostTextStatus` | `—` | 切换后的当前建议状态。 |

### `GhostTextVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Default` | `0` | 带边框、表面背景、悬停边框与键盘焦点环的标准输入框。 |
| `Field` | `0` | `Default` 的兼容别名。 |
| `Compact` | `1` | 内边距更紧凑的带边框输入框。 |
| `Plain` | `2` | 无边框、无背景、无外焦点环的纯平嵌入样式。 |

## 相关组件

- [Textarea](/arc/textarea)：不带 AI 补全的多行纯文本输入框。
- [Input](/arc/input)：单行纯文本输入框。
- [Mention input](/arc/mention-input)：支持 `@` 提及自动补全弹出层的输入控件。
- [Code suggestion](/arc/code-suggestion)：支持按块接受/拒绝的代码 Diff 建议控件。
- [Text shimmer](/arc/text-shimmer)：用于思考状态的微光文字动效组件。
- [Agent status](/arc/agent-status)：紧凑的实时智能体活动状态胶囊。

## 源码

- `src/AwA.Arc.Special.Ai.Writing/Ai/GhostText.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
