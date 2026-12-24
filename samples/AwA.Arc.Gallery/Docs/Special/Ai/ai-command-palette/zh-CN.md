---
title: "AI command"
summary: "双模式 Cmd+K 搜索与 Ask AI 命令面板：支持词前缀模糊匹配筛选页面与操作，或按 Tab 切换向模型提问并流式输出带 [n] 引用与可执行后续操作的回答。"
---

<Demo name="Interactive Search & Ask AI command palette" />

## 何时使用

`AiCommandPalette` 在同一块固定高度面板中结合了快速命令搜索与自然语言 AI 问答。输入内容时，按词前缀权重匹配并高亮工作区页面与操作（附带等宽快捷键帽）；按下 `Tab`（或点击滑动的 `Ask AI` 胶囊）即可将当前查询转为向模型提问，在原位流式呈现带编号来源标签、`[n]` 双向联动引用以及可直接回车执行的后续操作行（如 `Create issue in Linear`、`Open doc`）。

- **全局 `Cmd+K` / `Ctrl+K` 命令入口**：在同一个面板中同时支持页面跳转、命令执行与工作区知识提问。
- **无匹配时回退 AI 提问**：当本地导航条目未命中时，末尾的 `"Ask AI about “…”"` 行可直接将查询交给 `Ask AI` 模式。
- **带可执行后续动作的问答**：将流式回答、可点击的 `[n]` 来源引用与异步后续动作（`AiCommandPaletteAction.Run`）整合在一起，支持行内加载、描边对勾与失败回车重试。

## 何时不用

- **多轮连续追问对话**：需要围绕上下文多轮来回追问时，请使用 [AI chat](/arc/ai-chat) 或 [Chat thread](/arc/chat-thread)；`AiCommandPalette` 一次专注回答一个问题。
- **无 AI 需求的纯命令导航**：仅需要本地页面与快捷键检索时，请使用 [Command palette](/arc/command-palette)。
- **表单字段内自动补全**：用于单个表单输入值联想时，请使用 [Combobox](/arc/combobox) 或 [Search field](/arc/search-field)。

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

在 `.awaui` 标记中配置 `<AiCommandPalette>`（放入弹窗或浮层时可开启 `IsElevated="true"` 添加浮层阴影）：

```xml
@using AwA.Arc.Special.Ai

<AiCommandPalette
    ModelName="Claude Sonnet"
    DefaultMode="AiCommandPaletteMode.Search"
    IsElevated="true"
    ResultsHeight="392" />
```

在 C# 中传入 `Items`、`SuggestedQuestions` 与异步 `Responder`（通过 `AiCommandPaletteAskContext` 调用 `SetSources` 与 `Append`；若需弹窗承载，可将其直接放入 [Dialog](/arc/dialog) 或 [Popover](/arc/popover) 并启用 `IsElevated = true`）：

```csharp
var palette = new AiCommandPalette
{
    ModelName = "Claude Sonnet",
    Items = commands,
    SuggestedQuestions = ["Why did billing webhook retries spike?", "Where is invoice export configured?"],
    OnItemInvoked = item => Navigate(item.Id),
    OnSourceSelected = (source, fromCitation) => OpenSource(source),
    Responder = async ctx =>
    {
        var reply = await aiService.AskAsync(ctx.Question, ctx.CancellationToken);
        ctx.SetSources(reply.Sources);
        await foreach (var delta in reply.Stream)
        {
            ctx.Append(delta);
        }
        return new AiCommandPaletteAnswer
        {
            Actions =
            [
                new AiCommandPaletteAction(
                    "issue",
                    "Create issue in Linear",
                    "Created issue",
                    Meta: "ENG",
                    Mark: ArcIcons.CircleDot,
                    Run: ct => CreateIssueAsync(ctx.Question, ct)),
            ],
        };
    },
};
```

### 结构

1. **顶部输入栏**：可变形的 Search / Ask AI 图标、始终保持焦点的 `UIInput` 输入框以及 160 ms 平滑滑动的模式切换胶囊（`Search` / `Ask AI`）。
2. **固定高度结果舞台（`ResultsHeight`，默认 `392 px`）**：在三种视图间原地交叉淡化（100 ms 淡出 / 160 ms 淡入并上移 2 px）——带 130 ms 滑动高亮的搜索结果列表、Ask AI 推荐问题列表以及流式回答视图，全程不改变面板外框高度。
3. **回答视图**：包含 1.4 秒 OKLCH 思考微光、160 ms 淡入编号来源标签、支持双向悬停/聚焦高亮的 `[n]` 行内引用、`Copy` → `Check` 与 `Regenerate` 按钮，以及带动画的后续操作行。
4. **40 px 页脚栏**：左侧显示模型标志与名称，右侧显示随上下文交叉淡化的快捷键提示。

### Ask AI 模式与推荐问题

<Demo name="Ask AI mode with suggested questions" />

设置 `DefaultMode="AiCommandPaletteMode.Ask"`（或受控设置 `Mode`）可直接以 Ask AI 模式打开并展示 `SuggestedQuestions`。按 `Enter` 或点击任意推荐问题即可触发 `Responder`（或 `AnswerProvider` / `Simulation`）；代码也可直接调用 `Ask(question)`、`SetMode(mode)`、`SetQuery(query)`、`Reset()`、`Move(delta)`、`PressEnter()`、`PressTab()`、`PressEscape()`、`CopyAnswer()`、`RegenerateAnswer()` 与 `StopWalkthroughForGood()`。

当未设置 `Items` 与 `Responder` 时，可配合 `Simulation`（`AiCommandPaletteSimulation`）与 `AutoPlay="true"` 播放确定性的演示引导，并在首次鼠标点击或键盘按键后永久停止。

### 紧凑宽度与减弱动效

<Demo name="Compact width & Reduced motion" />

`AiCommandPalette` 随容器宽度自适应（最大 680 px）。宽度低于 540 px 时，页脚自动隐藏 `↑ ↓ Navigate` 提示以保持其余快捷键清晰可读，来源标签自动折行。在 `ArcMotionLevel.Reduced` 下，回答以 24 词大步长切换且不做逐词淡入，高亮指示直接跳转，自动演练也不会播放。

### 组合与外壳属性

`AiCommandPalette` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **模式与高亮滑动**：`Search` / `Ask AI` 胶囊在 160 ms 内滑动切换；搜索列表高亮背景在 130 ms 内平滑滑向选中行（查询词变化时直接跳至首行）。
- **视图交叉淡化**：结果列表、推荐问题与流式回答在固定 `ResultsHeight` 内原地交叉淡化（100 ms 淡出 / 160 ms 淡入并上移 2 px）。
- **流式文本与后续动作**：回答按每 34 ms 写入 3–7 词、每批 140 ms 淡入的节奏呈现（`Reduced`/`Off` 下为每 240 ms 24 词且无淡入）；后续动作行由旋转加载动画过渡至描边对勾或警示图标，`Copy` 在复制后变形为 `Check` 并保持 1.9 秒。
- **主题与时钟规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）及 `MotionLevelOverride`，由 AwAUI `UIClock` 驱动。

## 无障碍与键盘

- **输入框焦点保持**：上下方向键仅移动结果列表选中态，焦点始终留在输入框内，不打断连续键入。
- **引用与来源双向关联**：行内 `[n]` 引用按钮与顶部来源标签均携带完整 `aria-label`（`SourceName`），悬停或聚焦其中一方时会同步点亮另一方。
- **礼貌型实时播报**：提出的问题、完整答复、后续动作结果与模拟状态提示（`"Simulated, nothing was sent"`）通过 `aria-live="polite"` 播报。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowUp` / `ArrowDown` | 在搜索结果、推荐问题或后续操作行之间上下移动选中项（到头循环）。 |
| `Enter` | 激活选中的命令、提交问题、执行后续操作，或重试失败的问答与操作。 |
| `Tab` | 在 `Search` 与 `Ask AI` 模式间切换（可将当前搜索词直接转为 AI 提问）。 |
| `Escape` | 从 `Ask AI` 返回 `Search`（同时取消流式生成）；在 `Search` 下先清空非空查询，查询已空时触发 `OnCloseRequested`。 |

## API 参考

`AiCommandPalette` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | 在 `Full` 动效下是否循环播放自动演示，直至首次用户交互。 |
| `DefaultMode` | `AiCommandPaletteMode` | `Search` | 初始面板模式（`Search` 或 `Ask`）。 |
| `IsElevated` | `bool` | `false` | 是否应用浮层投影阴影（适用于对话框或弹出层场景）。 |
| `Labels` | `AiCommandPaletteLabels` | `Default` | 组件使用的本地化文案与格式化函数集合。 |
| `Mode` | `AiCommandPaletteMode?` | `null` | 可选受控模式覆盖值（`Search` 或 `Ask`）。 |
| `ModelName` | `string` | `"Claude Sonnet"` | 显示在页脚与回答页眉中的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 覆盖主题动效级别（`Full`、`Reduced`、`Off`）。 |
| `Query` | `string?` | `null` | 可选初始或受控查询文本。 |
| `ResultsHeight` | `float` | `392` | 结果视口的固定逻辑像素高度；输入与流式输出期间永不跳变。 |
| `Simulation` | `AiCommandPaletteSimulation?` | `null` | 确定性模拟工作区，适用于演示、原型与自动化测试。 |
| `Items` | `IReadOnlyList<AiCommandPaletteItem>?` | `null` | 可搜索的命令与导航条目列表；未设置时回退到 `Simulation` 或默认条目。 |
| `SuggestedQuestions` | `IReadOnlyList<string>?` | `null` | `Ask AI` 模式且输入框为空时展示的推荐问题列表。 |
| `AnswerProvider` | `Func<string, string>?` | `null` | `Responder` 为 `null` 时使用的同步回答提供器。 |
| `OnActionCompleted` | `Action<AiCommandPaletteAction>?` | `null` | 后续建议操作执行完成时触发。 |
| `OnActionCompletedDetail` | `Action<AiCommandPaletteAction, string>?` | `null` | 后续操作完成时触发，同时传入最终结果标签。 |
| `OnCloseRequested` | `Action?` | `null` | 在空 `Search` 查询状态下按下 `Escape` 时触发。 |
| `OnCopyAnswer` | `Action<string>?` | `null` | 用户复制纯文本回答（已剥离引用标记）时触发。 |
| `OnItemInvoked` | `Action<AiCommandPaletteItem>?` | `null` | 激活命令列表项时触发。 |
| `OnModeChanged` | `Action<AiCommandPaletteMode>?` | `null` | 在 `Search` 与 `Ask` 模式间切换时触发。 |
| `OnReady` | `Action<AiCommandPalette>?` | `null` | 挂载完成后触发一次，传入当前组件实例。 |
| `OnSourceSelected` | `Action<AiCommandPaletteSource, bool>?` | `null` | 点击来源标签或行内 `[n]` 引用时触发：`(source, fromCitation)`。 |
| `Responder` | `Func<AiCommandPaletteAskContext, Task<AiCommandPaletteAnswer>>?` | `null` | 异步流式回答器，支持通过 `SetSources` / `Append` 推送来源与增量文本。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

## 配套类型

### `AiCommandPaletteAction` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定的动作标识符。 |
| `Label` | `string` | `—` | 展示在回答下方的操作行标题。 |
| `DoneLabel` | `string` | `—` | `Run` 完成且未返回自定义文本时显示的默认完成标签。 |
| `Meta` | `string?` | `null` | 标签旁的弱化补充信息（如 `"ENG · Billing"`）。 |
| `Mark` | `SvgDocument?` | `null` | 可选 16 px 描边图标。 |
| `Run` | `Func<CancellationToken, Task<string>>?` | `null` | 可选异步执行委托，返回完成标签；抛出异常则进入失败态（按 `Enter` 重试）。 |
| `RunningLabel` | `string?` | `null` | 执行中显示的自定义文案；为 `null` 时使用 `Labels.Running`。 |
| `ErrorLabel` | `string?` | `null` | 失败时显示的自定义文案；为 `null` 时使用 `Labels.ActionFailed`。 |
| `DoneMeta` | `string?` | `null` | 完成后显示的补充元信息（如 `"Simulated, nothing was sent"`）。 |

### `AiCommandPaletteAnswer` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string?` | `null` | 含 `[n]` 引用的完整纯文本回答；仅在未使用 `Append` 流式写入时生效。 |
| `Sources` | `IReadOnlyList<AiCommandPaletteSource>?` | `null` | 引用来源列表；仅在未提前调用 `SetSources` 时生效。 |
| `Actions` | `IReadOnlyList<AiCommandPaletteAction>?` | `null` | 展示在回答下方的后续可执行操作列表。 |

### `AiCommandPaletteAskContext` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Question` | `string` | `—` | 用户提交的去首尾空白问题文本。 |
| `CancellationToken` | `CancellationToken` | `—` | 用户重新提问、切回 `Search` 或组件卸载时自动取消的令牌。 |

### `AiCommandPaletteItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定的命令或导航条目 ID。 |
| `Label` | `string` | `—` | 列表中显示的主标题。 |
| `Group` | `string` | `—` | 用于结果分组的分区标题。 |
| `Meta` | `string?` | `null` | 标题旁的弱化附注文本。 |
| `Shortcut` | `string?` | `null` | 右侧以等宽键帽渲染的快捷键提示。 |
| `Keywords` | `string?` | `null` | 参与词前缀匹配过滤的额外关键词。 |
| `Icon` | `SvgDocument?` | `null` | 可选 16 px 描边图标；为 `null` 时绘制默认小图标。 |
| `IsSuggested` | `bool` | `false` | 列表中存在任意 `IsSuggested = true` 项时，空查询仅展示推荐项。 |
| `Execute` | `Action?` | `null` | 激活该条目时直接执行的回调。 |

### `AiCommandPaletteLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PaletteName` | `string` | `"Command palette"` | 命令面板容器的无障碍名称。 |
| `SearchPlaceholder` | `string` | `—` | `Search` 模式下的输入框占位符。 |
| `AskPlaceholder` | `string` | `—` | `Ask` 模式下的输入框占位符。 |
| `SearchMode` | `string` | `"Search"` | 模式切换器中搜索段文本。 |
| `AskMode` | `string` | `"Ask AI"` | 模式切换器中 AI 问答段文本。 |
| `AskAbout` | `Func<string, string>` | `—` | 回退提问行格式化函数（`"Ask AI about “billing”"`）。 |
| `AskGroup` | `string` | `"Ask AI"` | 回退提问行上方的分区标题。 |
| `DefaultGroup` | `string` | `"Results"` | 未指定 `Group` 条目的默认分区标题。 |
| `NoResults` | `Func<string, string>` | `—` | 无匹配结果时显示的提示文本。 |
| `SuggestedQuestions` | `string` | `"Suggested questions"` | Ask AI 空输入状态下推荐问题列表标题。 |
| `Thinking` | `string` | `"Searching your workspace"` | 首个答案片段到达前显示的闪烁状态文案。 |
| `SuggestedActions` | `string` | `"Suggested actions"` | 回答下方推荐后续操作区标题。 |
| `AnswerFailed` | `string` | `"Couldn't answer"` | `Responder` 抛出异常时的错误标题。 |
| `Retry` | `string` | `"Try again"` | 失败后重新提问操作行文本。 |
| `Running` | `Func<string, string>` | `—` | 执行中动作文案格式化函数（`"Create issue in Linear…"`）。 |
| `Done` | `string` | `"Done"` | `Run` 返回空值时的默认完成文案。 |
| `ActionFailed` | `string` | `"Failed"` | 动作 `Run` 委托抛出异常时的默认失败文案。 |
| `Simulated` | `string` | `"Simulated, nothing was sent"` | 标明模拟执行未发送真实请求的元信息与播报文本。 |
| `SourceName` | `Func<int, string, string>` | `—` | 来源标签与行内引用的无障碍名称格式化函数（`"Source 2: billing-api #1893"`）。 |
| `AnsweredBy` | `Func<string, string>` | `—` | 模型署名无障碍标签格式化函数（`"Answered by Claude Sonnet"`）。 |

### `AiCommandPaletteMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Search` | `0` | 通过排序词前缀匹配过滤本地 `Items`。 |
| `Ask` | `1` | 将查询作为问题交给 `Responder` 并原地流式展示回答。 |

### `AiCommandPaletteSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<AiCommandPaletteItem>?` | `null` | 模拟工作区页面与动作列表。 |
| `Questions` | `IReadOnlyList<string>?` | `null` | `Ask AI` 为空时提供的模拟推荐问题。 |
| `Answers` | `IReadOnlyList<AiCommandPaletteSimulationAnswer>?` | `null` | 按关键词前缀匹配的预设模拟回答。 |
| `SearchQuery` | `string?` | `null` | 自动演示过程中切换到 `Ask AI` 前键入的模拟搜索词。 |

### `AiCommandPaletteSimulationAnswer` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Keywords` | `string?` | `null` | 空格分隔的关键词前缀；为空时作为兜底回答。 |
| `Sources` | `IReadOnlyList<AiCommandPaletteSource>?` | `null` | 在回答上方渲染为编号标签的来源列表。 |
| `Text` | `string?` | `null` | 含 `[n]` 引用与可选 `{question}` 占位符的纯文本回答。 |
| `Actions` | `IReadOnlyList<AiCommandPaletteSimulationAction>?` | `null` | 回答下方提供的模拟后续操作列表。 |

### `AiCommandPaletteSource` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 来源标签上显示的标题。 |
| `Section` | `string` | `—` | 次级章节或所属文档标签。 |
| `Id` | `string` | `""` | 可选稳定来源标识符。 |
| `Description` | `string?` | `null` | 用于工具提示与无障碍朗读的详细描述；回退至 `Section` 或 `Title`。 |
| `Mark` | `SvgDocument?` | `null` | 可选 13 px 描边来源图标；默认绘制文档图标。 |
| `Href` | `string?` | `null` | 可选关联链接地址。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整胶囊滑动、行高亮滑动、视图交叉淡化与分批词块淡入。 |
| `Reduced` | `1` | 减弱动效：24 词步进显示且无逐词淡入，滑动效果改为瞬间切换。 |
| `Off` | `2` | 立即切换状态，无动画也无活动计时器。 |

## 相关组件

- [Command palette](/arc/command-palette)：不含 Ask AI 模式的纯工作区命令与导航面板。
- [AI search bar](/arc/ai-search-bar)：行内自然语言搜索与问答输入框。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent status](/arc/agent-status)：运行中智能体的紧凑实时状态胶囊。
- [Dialog](/arc/dialog)：适合承载浮层样式命令面板的模态对话框容器。

## 源码

- `src/AwA.Arc.Special.Ai.Writing/Ai/AiCommandPalette.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
