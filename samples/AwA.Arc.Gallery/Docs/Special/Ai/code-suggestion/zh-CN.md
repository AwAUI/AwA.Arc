---
title: "Code suggestion"
summary: "行内 AI 代码修改建议审阅卡片：内置浅/深色 OKLCH 语法高亮与 Unified/Split 双差异视图，支持流式差异块展开、逐块接受/拒绝/撤销、复制确认及 Cmd/Ctrl+Enter 批量快捷键。"
---

<Demo name="Interactive inline AI diff review" />

## 何时使用

`CodeSuggestion` 在紧凑的语法高亮审阅面板中展示 AI 对单个源码文件提出的修改建议。页眉栏标明修改指令、模型名称，并提供 `Unified` / `Split` 差异模式切换与带确认态的 `Copy` 按钮；代码区内置浅色/深色 OKLCH 语法高亮（红色 `−` 删除行与绿色 `+` 新增行），流式揭示新增行后在每处差异块下方以 0.24 秒弹簧弹出 `Reject` / `Accept` 审阅条，决策后以 0.26 秒弹簧平滑折叠并入文件。

- **编辑器内 AI 补丁审阅**：直接在当前文件片段中逐块审阅 `Accept`、`Reject` 与 `Undo`。
- **智能体落盘前人工把关**：在写入磁盘前核查每一行增删，并通过 `OnResolved` 或 `OnDecisionMade` 获取最终合并代码。
- **配置、策略或 SQL 变更确认**：在行内统一视图或左右分栏对照视图中逐行复核后再应用修改。
- **自播放产品演示**：通过 `CodeSuggestionSimulation`（如 `FetchInvoice`、`RetryPolicy`）零后端展示流式差异与自动审阅过程。

## 何时不用

- **跨多个文件的大型代码评审**：需要对比多文件仓库变更集时，请使用 [Code review](/arc/code-review) 或 [Diff editor](/arc/diff-editor)；`CodeSuggestion` 面向单文件与少量差异块。
- **无修改对比的只读代码展示**：仅需语法高亮展示代码时，请使用 [Code block](/arc/code-block)。
- **非文件改动的工具调用记录**：查看终端命令、HTTP 或数据库调用入参与输出时，请使用 [Tool call](/arc/tool-call)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

在 `.awaui` 标记中配置 `<CodeSuggestion>` 的文件信息、视图模式与快捷功能：

```xml
@using AwA.Arc.Special.Ai

<CodeSuggestion
    FileName="RetryPolicy.cs"
    FilePath="src/Net/RetryPolicy.cs"
    Instruction="Use exponential backoff with jitter and skip 4xx errors"
    DiffViewMode="CodeSuggestionDiffViewMode.Unified"
    ShowViewModeToggle="true"
    ShowCopyButton="true"
    AreShortcutsEnabled="true" />
```

在 C# 中传入原始文件内容 `Code`、差异块 `Hunks`（使用从 0 开始的 `Start`、`Remove` 与 `Insert`），并驱动 `Status`（`Thinking` → `Streaming` → `Ready` / `Error`）：

```csharp
var suggestion = new CodeSuggestion
{
    FileName = "load.ts",
    FilePath = "src/api/load.ts",
    Instruction = "Time out slow requests",
    ModelName = "Claude Sonnet",
    Code = "export async function load(url: string) {\n  const res = await fetch(url);\n  return res.json();\n}",
    Hunks =
    [
        new CodeSuggestionHunk(
            Id: "timeout",
            Summary: "Add a 10s timeout",
            RemovedLines: ["  const res = await fetch(url);"],
            AddedLines: ["  const res = await fetch(url, { signal: AbortSignal.timeout(10_000) });"],
            Start: 1,
            Remove: 1),
    ],
    Status = CodeSuggestionStatus.Ready,
    OnDecisionMade = ev => ApplyPartialPatch(ev.Hunk.Id, ev.Decision, ev.Code),
    OnResolved = ev => File.WriteAllTextAsync(path, ev.Code),
};
```

当 `Code` 与 `Hunks` 均未设置且传入 `Simulation`（例如 `CodeSuggestionSimulation.FetchInvoice` 或 `CodeSuggestionSimulation.RetryPolicy`）时，组件会在 `Full` 动效下自动流式播放并演示逐块审阅。

### 结构

1. **页眉栏**：28×28 模型图标徽章（`ModelMark`）、`Instruction` 指令标题、`ModelName` 副标题、`Unified` / `Split` 模式切换器（`ShowViewModeToggle`）以及变形 `Copy` → `Check` 复制补丁代码按钮（`ShowCopyButton`）。
2. **文件标签栏**：双字母语言标识徽章（`ShowsFileMark`）、`FileName`、文件夹路径 `FilePath`（`>= 520 px` 显示）以及实时 `+N / -M` 变更行数统计。
3. **代码区（`CodeSuggestionViewEngine`）**：左侧固定行号槽与内置浅/深色 OKLCH 语法高亮——待定删除行呈红色底配 `−`，新增行呈绿色底配 `+`。
4. **逐块审阅栏**：在每个待定差异块下方以 0.24 秒弹簧展开的 38 px 操作条，包含摘要、`Reject`、`Accept` 以及决策后的 `Undo`。
5. **页脚栏**：交叉淡化的状态图标与文案（`Reading …`、`Writing changes`、`3 changes to review`、`Applied 2 of 3 changes` 或 `ErrorText`），搭配 `Stop`、`Reject all` / `Accept all` 及 `Regenerate` / `Retry`。

### 分栏差异视图 (C# RetryPolicy)

<Demo name="Split diff view (C# RetryPolicy)" />

设置 `DiffViewMode="CodeSuggestionDiffViewMode.Split"`（或通过页眉切换按钮）即可切换为左右对照分栏视图，左侧展示原文件、右侧展示建议改动，同时完整保留逐块 `Accept`、`Reject`、`Undo`、批量快捷键与复制合并后代码能力。宿主代码也可随时调用 `Accept(id)`、`Reject(id)`、`Undo(id)`、`UndoLast()`、`Stop()`、`Regenerate()`、`CopyCode()`、`SetDiffViewMode(mode)` 与 `Advance(seconds)`。

### 错误恢复状态

<Demo name="Error recovery state" />

当 `Status = CodeSuggestionStatus.Error` 时，原始文件内容保持完好无损，页脚展示警示图标、`ErrorText` 与 `Retry` 按钮（`AllowsRegenerate = true`），点击触发 `OnRegenerate`。

### 窄卡片与长文件

`CodeSuggestion` 按自身宽度自适应（最大 `720 px`）。宽度低于 `520 px` 时自动隐藏 `FilePath`；低于 `440 px` 时收窄行号栏、代码字号缩至 12 px、隐藏差异块摘要文本（按钮仍保留完整无障碍名称），页脚将状态堆叠在通栏操作按钮上方。超长行在代码区内横向滚动而行号与审阅栏保持固定；对于长文件可设置 `MaxCodeHeight` 限制高度并在内部纵向滚动。

### 组合与外壳属性

`CodeSuggestion` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **流式行展开与底色过渡**：差异块出现时删除行在 `240 ms` 内染红，流式新增行以 `120 ms` 展开到 20 px 行高并淡入，审阅条通过无回弹 `0.24 s` 临界阻尼弹簧弹出。
- **接受与拒绝折叠**：接受后删除行与审阅条沿 `0.26 s` 沉降弹簧折叠为零，同时绿色底色在 `240 ms` 内淡出；拒绝后新增行与审阅条对称折叠。
- **页脚切换与复制变形**：页脚状态图标、文案与按钮组原地交叉淡化（100 ms 淡出 / 160 ms 淡入并上移 2 px）；点击 `Copy` 后按钮变形为对勾并保持 `1.9 s`。
- **主题与时钟规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）及 `MotionLevelOverride`，由 AwAUI `UIClock` 驱动。

## 无障碍与键盘

- **结构化差异描述**：每个待定删除行与新增行在无障碍描述中均带有 `"Removed:"` 与 `"Added:"` 前缀，并配合可见 `−`/`+` 符号，不依赖单一颜色传达增删语义。
- **按差异块命名的按钮与焦点接力**：`Accept` 与 `Reject` 按钮均附带差异块摘要（`AcceptHunk`、`RejectHunk`）；完成某个差异块决策后，焦点自动移至下一个待定差异块或回到代码区，不会落回页面根部。
- **礼貌型实时播报**：状态切换、单块决策（`"Accepted: Add retry limits. 2 changes to review"`）与最终完成摘要均通过 `aria-live="polite"` 播报。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次经过页眉按钮、可滚动代码区、各差异块的 `Reject` / `Accept` / `Undo` 按钮以及页脚操作按钮。 |
| `Enter` / `Space` | 激活当前获得焦点的差异块或页脚按钮（`Accept`、`Reject`、`Undo`、`Accept all`、`Reject all`、`Stop`、`Regenerate`、`Retry`）。 |
| `Cmd/Ctrl + Enter` | 当 `AreShortcutsEnabled` 为 `true` 时一键接受全部待定差异块。 |
| `Cmd/Ctrl + Backspace` | 当 `AreShortcutsEnabled` 为 `true` 时一键拒绝全部待定差异块。 |
| `Cmd/Ctrl + Z` | 当 `AreShortcutsEnabled` 为 `true` 时撤销最近一次差异块决策。 |
| `ArrowLeft` / `ArrowRight` | 当代码区获得焦点时左右滚动超长代码行。 |

## API 参考

`CodeSuggestion` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowsRegenerate` | `bool` | `true` | 审阅完成后显示 `Regenerate`，`Status` 为 `Error` 时显示 `Retry`。 |
| `AllowsStop` | `bool` | `false` | `Thinking` 与 `Streaming` 阶段在页脚显示 `Stop` 按钮。 |
| `AreShortcutsEnabled` | `bool` | `true` | 是否启用 `Cmd/Ctrl+Enter`（全部接受）、`Cmd/Ctrl+Backspace`（全部拒绝）与 `Cmd/Ctrl+Z`（撤销）。 |
| `AutoPlay` | `bool` | `true` | 在 `Full` 动效下是否开启模拟流式与自动审阅循环。 |
| `Code` | `string?` | `null` | 原始文件文本（以 `\n` 分行）；配合 `Simulation` 留空即可播放演示。 |
| `DiffViewMode` | `CodeSuggestionDiffViewMode` | `Unified` | 差异视图模式（行内 `Unified` 或左右对照 `Split`）。 |
| `ErrorText` | `string` | `"The model stopped responding. Nothing was changed."` | `EffectiveStatus` 为 `Error` 时页脚显示的错误提示语。 |
| `FileName` | `string` | `"RetryPolicy.cs"` | 标签栏文件名，其扩展名决定语法高亮规则与双字母语言徽章。 |
| `FilePath` | `string?` | `"src/Net/RetryPolicy.cs"` | 宽度 `>= 520 px` 时显示在 `FileName` 后的目录路径。 |
| `Instruction` | `string` | `"Use exponential backoff with jitter and skip 4xx errors"` | 显示在页眉作为标题的用户修改指令。 |
| `Labels` | `CodeSuggestionLabels` | `Default` | 状态文案、按钮文本与无障碍名称的本地化配置表。 |
| `MaxCodeHeight` | `float` | `Infinity` | 代码区域最大逻辑像素高度（`Infinity` 表示自适应展开不出现纵向滚动条）。 |
| `ModelMark` | `SvgDocument?` | `null` | 可选页眉 24×24 描边模型 SVG 图标（默认 `ArcIcons.Sparkles`）。 |
| `ModelMarkColor` | `Color?` | `null` | `ModelMark` 的可选自定义着色。 |
| `ModelName` | `string?` | `"Claude Sonnet"` | 显示在指令标题下方的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选单实例动效级别覆盖（`Full`、`Reduced` 或 `Off`）。 |
| `ShowCopyButton` | `bool` | `true` | 是否在页眉显示变形 `Copy` → `Check` 复制代码按钮。 |
| `ShowViewModeToggle` | `bool` | `true` | 是否在页眉显示 `Unified` / `Split` 视图切换按钮。 |
| `ShowsFileMark` | `bool` | `true` | 是否在文件标签栏显示双字母语言徽章。 |
| `Simulation` | `CodeSuggestionSimulation?` | `null` | 内置流式与自审阅模拟会话（`FetchInvoice`、`RetryPolicy`）。 |
| `Status` | `CodeSuggestionStatus?` | `null` | 受控生命周期状态（`Thinking`、`Streaming`、`Ready`、`Error`）。 |
| `UsesManualTime` | `bool` | `false` | 设为 `true` 时动画与模拟节拍仅通过 `Advance(seconds)` 手动推进。 |
| `Hunks` | `IReadOnlyList<CodeSuggestionHunk>?` | `null` | 建议差异块列表（支持独立行列表或基于文件锚点的 `Start`/`Remove`/`Insert` 跨度）。 |
| `OnCopy` | `Action<string>?` | `null` | 点击复制补丁代码时触发，传入当前完整文本。 |
| `OnDecision` | `Action<CodeSuggestionHunk, CodeSuggestionDecision>?` | `null` | 某个差异块决策变更时触发的简写回调。 |
| `OnDecisionMade` | `Action<CodeSuggestionDecisionEvent>?` | `null` | 差异块决策变更时触发的详细回调，附带差异块、决策及最新合并代码。 |
| `OnReady` | `Action<CodeSuggestion>?` | `null` | 组件挂载完成后触发一次，传入实例引用。 |
| `OnRegenerate` | `Action?` | `null` | 点击 `Regenerate` 或 `Retry` 时触发。 |
| `OnResolved` | `Action<CodeSuggestionResolvedEvent>?` | `null` | 全部差异块决策完成后触发，传入最终代码与已接受/拒绝 ID 列表。 |
| `OnStop` | `Action?` | `null` | 在 `Thinking` 或 `Streaming` 阶段点击 `Stop` 时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `EffectiveStatus` | `CodeSuggestionStatus` | `Ready` | 当前生效的只读生命周期状态。 |
| `PendingCount` | `int` | `0` | 尚待审阅决策的差异块只读数量。 |
| `UsesSample` | `bool` | `false` | 当前是否正在使用 `Simulation` 示例数据的只读标志。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧折叠、240 ms 着色过渡、行流式淡入与自动演示循环。 |
| `Reduced` | `1` | 减弱动效：挂载直接以已定格态呈现，瞬间折叠并配合短页脚淡化。 |
| `Off` | `2` | 立即切换状态，无动画也无活动计时器。 |

### `CodeSuggestionDecision` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Pending` | `0` | 尚未做出审阅决策。 |
| `Accepted` | `1` | 已接受：删除行折叠收起，新增行落入文件。 |
| `Rejected` | `2` | 已拒绝：建议新增行折叠收起，保留原文件行。 |

### `CodeSuggestionDecisionEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Hunk` | `CodeSuggestionHunk` | `—` | 决策发生变化的差异块。 |
| `Decision` | `CodeSuggestionDecision` | `—` | 应用的决策（`Accepted`、`Rejected` 或撤销后的 `Pending`）。 |
| `Code` | `string` | `—` | 按截至当前所有已接受决策合并后的文件内容。 |

### `CodeSuggestionDiffViewMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Unified` | `0` | 行内统一差异视图（删除行在上方，新增行紧随其下）。 |
| `Split` | `1` | 左右分栏对比视图（左侧为原文件，右侧为建议修改后的文件）。 |

### `CodeSuggestionHunk` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供 `Accept(id)`、`Reject(id)` 与 `Undo(id)` 引用的唯一差异块 ID。 |
| `Summary` | `string` | `—` | 2–6 个词的简短改动摘要，用于审阅栏显示与按钮无障碍名称。 |
| `RemovedLines` | `IReadOnlyList<string>` | `—` | 该差异块替换或删除的原始代码行列表。 |
| `AddedLines` | `IReadOnlyList<string>` | `—` | 建议替换或新增的代码行列表。 |
| `Start` | `int` | `-1` | `Code` 中从 0 开始的起始行索引（`-1` 表示独立片段并自动合成上下文）。 |
| `Remove` | `int` | `0` | 删除的原文件行数（纯插入时为 `0`；未指定时默认取 `RemovedLines.Count`）。 |
| `EffectiveRemove` | `int` | `computed` | 差异合成时实际应用的删除行数。 |
| `Insert` | `IReadOnlyList<string>` | `[]` | 流式追加新增行时使用的 `AddedLines` 等效列表。 |
| `InsertText` | `string` | `""` | 按换行符分隔的新增文本便捷属性。 |

### `CodeSuggestionLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CardName` | `Func<string, string>` | `—` | 根据 `Instruction` 生成卡片无障碍分组名称的函数（`"Code suggestion: …"`）。 |
| `CodeName` | `Func<string, string>` | `—` | 根据 `FileName` 生成代码区域无障碍名称的函数。 |
| `Reading` | `Func<string, string>` | `—` | Thinking 阶段状态格式化函数（`"Reading fetch-invoice.ts"`）。 |
| `Writing` | `string` | `"Writing changes"` | 差异块正在流式输出时的状态文案。 |
| `ToReview` | `Func<int, string>` | `—` | 待审阅计数格式化函数（`"3 changes to review"`）。 |
| `Applied` | `Func<int, int, string>` | `—` | 至少接受一处改动完成后的状态格式化函数（`"Applied 2 of 3 changes"`）。 |
| `RejectedAll` | `Func<int, string>` | `—` | 全部差异块均被拒绝后的状态格式化函数。 |
| `NoChanges` | `string` | `"No changes"` | 不含任何差异块时的完成状态文案。 |
| `Accept` | `string` | `"Accept"` | 单个差异块接受按钮文本。 |
| `Reject` | `string` | `"Reject"` | 单个差异块拒绝按钮文本。 |
| `Undo` | `string` | `"Undo"` | 已决策差异块的撤销按钮文本。 |
| `AcceptHunk` | `Func<string, string>` | `—` | 差异块接受按钮无障碍名称格式化函数（`"Accept Retry 429…"`）。 |
| `RejectHunk` | `Func<string, string>` | `—` | 差异块拒绝按钮无障碍名称格式化函数。 |
| `Change` | `Func<int, string>` | `—` | 差异块缺少 `Summary` 时的编号兜底文案（`"change 2"`）。 |
| `AcceptAll` | `string` | `"Accept all"` | 页脚全部接受按钮文本。 |
| `RejectAll` | `string` | `"Reject all"` | 页脚全部拒绝按钮文本。 |
| `AcceptAllHintMac` | `string` | `"⌘↵"` | macOS 下全部接受按钮显示的快捷键提示。 |
| `AcceptAllHint` | `string` | `"Ctrl+↵"` | 非 macOS 平台下全部接受按钮显示的快捷键提示。 |
| `Stop` | `string` | `"Stop"` | 读取或写入阶段页脚停止按钮文本。 |
| `Regenerate` | `string` | `"Regenerate"` | 审阅结束后页脚重新生成按钮文本。 |

### `CodeSuggestionResolvedEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Code` | `string` | `—` | 全部差异块决策完成后的最终合并文件内容。 |
| `Accepted` | `IReadOnlyList<string>` | `—` | 用户接受的差异块 ID 列表。 |
| `Rejected` | `IReadOnlyList<string>` | `—` | 用户拒绝的差异块 ID 列表。 |

### `CodeSuggestionSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Code` | `string?` | `null` | 模拟原始文件内容（以 `\n` 分行）。 |
| `Hunks` | `IReadOnlyList<CodeSuggestionHunk>?` | `null` | 模拟按文件顺序流式输出的完整差异块集合。 |
| `FileName` | `string?` | `null` | 模拟文件名，用于选择语法高亮与语言徽章。 |
| `FilePath` | `string?` | `null` | 宽屏页眉中显示的模拟文件路径。 |
| `Instruction` | `string?` | `null` | 模拟修改指令标题。 |
| `ModelName` | `string?` | `null` | 标题下方显示的模拟模型名称。 |
| `ModelMark` | `SvgDocument?` | `null` | 可选模拟用 24×24 自定义模型图标。 |
| `ModelMarkColor` | `Color?` | `null` | 可选 `ModelMark` 自定义强调色。 |

### `CodeSuggestionStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Thinking` | `0` | 模型正在阅读原文件，状态栏带微光且尚未显示差异块。 |
| `Streaming` | `1` | 模型正在流式输出差异块，新增代码行逐行淡入展开。 |
| `Ready` | `2` | 流式输出完成，每个待定差异块下方出现 `Reject` 与 `Accept`。 |
| `Error` | `3` | 建议生成失败，原文件保持不变，底部展示 `ErrorText` 与 `Retry`。 |

## 相关组件

- [Code block](/arc/code-block)：不带差异审阅交互的语法高亮代码块查看器。
- [Diff editor](/arc/diff-editor)：适合大文件对比的专用差异编辑器。
- [Agent cursor](/arc/agent-cursor)：带协作光标覆盖层的 AI 文档改写卡片。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent plan](/arc/agent-plan)：可编辑、可分步执行的智能体计划清单。

## 源码

- `src/AwA.Arc.Special.Ai.Writing/Ai/CodeSuggestion.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
