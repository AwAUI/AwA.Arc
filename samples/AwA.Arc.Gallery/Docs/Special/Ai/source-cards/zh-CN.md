---
title: "引用来源卡片 Source cards"
summary: "AI 回答下方的可验证引用来源卡片组：检索期间卡片流式淡入预留骨架槽位，超出数量自动折叠为站点图标叠堆，悬停或聚焦浮出原文片段预览，正文内联 [n] SourceCitation 胶囊联动高亮对应卡片。"
---

<Demo name="Grounded AI answer with inline SourceCitation pills" />

## 何时使用

`SourceCards` 展示 AI 回答所依据的网页与文档来源。检索进行中（`Status = Searching`），顶部显示旋转加载圈与带微光的 `"Searching 3 of 7"` 状态行，卡片随着结果到达淡入预留的脉动骨架槽位中，确保界面绝不跳动；检索完成后（`Done`），状态更新为 `"7 sources · 2.1s"`，位于 `Content` 中的回答文本可嵌入 `SourceCitation` `[n]` 内联引用胶囊（通过组件上下文自动关联），超出 `Max` 的来源收拢为叠放站点图标格（`"+4 more"`）。悬停或键盘聚焦任意卡片都会浮出原文片段预览（含 `Snippet` 与可选 `Relevance` 相关度评分）。

- **AI 搜索或文档助手回答下方**：将正文中的 `[n]` 引用与可核验来源卡片一一打通。
- **实时检索进度展示**：在智能体调用搜索工具或知识库期间展示 `"Searching 3 of 8"` 实时计数。
- **片段溯源核验**：让用户在打开外部网页前先快速预览模型摘录的原文 `Snippet` 与相关度。

## 何时不用

- **带分页和筛选的完整搜索结果页**：请使用 [Search results](/arc/search-results)。
- **检查智能体工具入参与结构化输出**：请使用 [Tool call](/arc/tool-call)。
- **普通文章中的单个链接预览**：请使用 [Hover card](/arc/hover-card) 或 [Tooltip](/arc/tooltip)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题 Token 与写作控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// 在你的 UIRoot 挂载时：
ArcTheme.Attach(root);
```

按从 1 开始的引用顺序提供 `Sources`（`Sources[0]` 对应 `[1]`）。检索期间可使用 `ObservableCollection<SourceCardsSource>`（或任何实现 `INotifyCollectionChanged` 的集合）配合 `Status = Searching` 与 `Total` 预留槽位并流式追加结果；模型开始生成回答时切回 `Done` 并设置 `Duration`。在 `Content` 中放入 `<SourceCitation Number="1" />` 即可自动建立双向联动。

```xml
@using AwA.Arc.Special.Ai

<SourceCards Status="SourceCardsStatus.Done"
             Query="webhook signature verification"
             Duration="TimeSpan.FromSeconds(1.4)"
             Max="3"
             Sources="@_sources"
             OnSourceInvoked="@((src, num) => OpenInReader(src, num))"
             OnHighlightChanged="@(num => LogHighlight(num))">
    <Content>
        <Div Class="text-[14px] leading-[22px] text-foreground">
            <Text>Read the raw request body before parsing JSON </Text>
            <SourceCitation Number="1" />
            <Text> and verify the HMAC header in constant time </Text>
            <SourceCitation Number="2" />
            <Text>.</Text>
        </Div>
    </Content>
</SourceCards>
```

```csharp
var sources = new ObservableCollection<SourceCardsSource>();
var cards = new SourceCards
{
    Sources = sources,
    Query = "webhook signature verification",
    Total = 6,
    Status = SourceCardsStatus.Searching,
    AllowsRetry = true,
    OnSourceInvoked = (source, citationNumber) => OpenReaderPane(source),
    OnRetry = () => RestartSearch(),
};

// 随搜索结果逐条到达追加：
sources.Add(new SourceCardsSource(
    Title: result.Title,
    Url: result.Url,
    Site: result.Site,
    Snippet: result.Passage,
    Relevance: result.Score));

// 检索完成开始作答时：
cards.Duration = elapsed;
cards.Status = SourceCardsStatus.Done;
```

### 结构

1. **状态行**：保留式状态图标（`450°/s` 加载圈、地球、警示圆圈或带叉搜索图标）、微光 `"Searching"` 文案、等宽滚动计数（`"3 of 7"` / `"7 sources"`）、弱化 `Query` 或 `"· 2.1s"` / `ErrorText`，以及 `Retry` / `Search again` 和 `Show all` / `Show less` 按钮。
2. **有据可依的回答区（`Content`）**：位于状态行与卡片网格之间；内联 `SourceCitation` 胶囊在悬停时高亮对应卡片，点击时触发 `2.6 秒` 定时高亮（若卡片位于叠放中会自动展开）。
3. **响应式卡片网格**：宽度 `>= 540 px` 时显示 `Max + 1` 个等宽列（低于 `540 px` 自动切换为 2 列），78 px 高的卡片内含 14 px 站点 `Icon`（或域名首字母圆盘）、域名、`[n]` 引用号角标、两行标题及高亮时的 2 px 强调色边框。
4. **溢出叠堆格**：带环状边框的重合站点图标叠堆（`"+4 more"`），点击切换 `IsExpanded` 原地展开所有来源。
5. **段落预览浮层**：鼠标悬停意图满 320 ms 或键盘聚焦后立即在左右对齐方向浮出，展示站点、标题、`Snippet` 原文片段与可选 `Relevance` 评分。

### 实时 SourceCardsSimulation 回放（Live / Error / Empty）

在 `Sources` 为 `null` 时配置 `SourceCardsSimulation`，即可完整演示 `SourceCardsScenario.Live`（流式追加来源、`"Searching 3 of 6"`、逐词流式引用回答与双引用巡演）、`Error` 或 `Empty` 场景。模拟卡片点击不会打开外部链接，且在用户交互后自动停止循环。

<Demo name="Live SourceCardsSimulation replay (Live / Error / Empty)" />

### 搜索中、部分结果失败、空状态与窄容器（< 540px）

`Searching` 期间预留骨架槽位以 `1.6 秒` 周期脉动直至结果到达；`Error` 状态保留已到达的卡片、清理未到达骨架槽位并在开启 `AllowsRetry` 时提供 `Retry`；`Done` 且 `Sources` 显式为空或 `null` 时显示 `"No sources found"` 与 `Search again`。宽度窄于 `540 px` 时自动折叠为双列布局。

<Demo name="Searching, Error with partial results, Empty & Narrow (< 540px)" />

### 高亮控制、自定义阅读器与设计 Token

直接设置 `Highlighted` 可持久高亮指定编号卡片（或调用 `HighlightSource(n)` 触发 2.6 秒定时高亮）。若需在应用内阅读器打开来源而非拉起浏览器，可处理 `OnSourceInvoked`（或 `OnOpenSource`）并将 `OpensLinks` 设为 `false`。替换 `Labels` 为自定义的 `SourceCardsLabels` 即可本地化全部状态文案、计数与无障碍名称。

`SourceCards` 支持 `Class` 与 `Rest`，其保留式绘制层消费 `--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim` 与 `--arc-surface`。

## 动效

所有状态交叉淡化、滚动数字、卡片入场微升、骨架脉动、网格高度平滑过渡及段落预览浮层均由单一 `UIClock` 循环驱动，零逐帧 DOM 重建：

| 变化 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| 新卡片到达 | `180 ms` 内淡入并上移 `4 px`；占位骨架 `120 ms` 淡出 | 仅淡入，无位移 | 立即切换 |
| 预留骨架槽位 | `1.6 秒` 脉动脉冲条 | 静止占位槽 | 静止占位槽 |
| 叠堆收起与计数滚动 | 离开格 `120 ms` 淡出，网格高度平滑过渡，等宽数字滚动 `5 px` | 淡入淡出，高度与数字立即变化 | 立即切换 |
| 段落预览浮层 | 悬停 `320 ms` 后从 `0.98` 缩放上移 `4 px` 淡入（`160 ms`）；卡片间平滑滑移 | 淡入，无缩放/位移 | 立即切换 |

## 无障碍与键盘

- **忙碌列表与隐藏占位槽**：卡片网格暴露 `role="list"` / `listitem` 语义，`Searching` 期间报告 `aria-busy="true"`，并对辅助技术隐藏尚未填充的骨架槽位（`aria-hidden="true"`）。
- **完备的卡片与引用命名**：每张卡片朗读编号、标题、域名与是否在外打开提示（`Labels.CardName`），每个 `SourceCitation` 按钮朗读 `"Source 2: Title, domain"`；高亮态通过 2 px 边框确保不依赖颜色表达。
- **每阶段单次播报**：`aria-live="polite"` 状态区仅在开始检索、检索完成、空结果或失败时播报一次，避免每到达一张卡片就频繁打断。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 依次经过 `Retry` / `Search again` / `Show all`、正文中的 `SourceCitation` 引用胶囊、每张来源卡片（聚焦即展开段落预览）与溢出叠堆格。 |
| `Enter` / `Space` | 激活 `Retry`、`Show all`、高亮引用对应的卡片、展开叠堆或打开来源卡片。 |
| `Escape` | 关闭当前打开的悬浮段落预览。 |

## API 参考

`SourceCards` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `false` | 检索失败后显示 `Retry`，无结果时显示 `Search again`。 |
| `Duration` | `TimeSpan?` | `null` | 检索完成后显示在数量后的耗时（如 `"7 sources · 2.1s"`）。 |
| `DurationMs` | `int` | `0` | 向后兼容的毫秒级耗时（未设置 `Duration` 时使用）。 |
| `ErrorText` | `string?` | `null` | 显示在 `"Search failed"` 后的具体错误说明。 |
| `Highlighted` | `int?` | `null` | 从 1 开始的当前持久高亮来源编号；`null` 清除持久高亮。 |
| `IsExpanded` | `bool` | `false` | 控制溢出叠堆是否处于展开状态以显示全部卡片。 |
| `IsStatusVisible` | `bool` | `true` | 控制是否显示左侧状态行（需要时仍会保留 `Show all` 与 `Retry`）。 |
| `Labels` | `SourceCardsLabels` | `Default` | 状态词、计数、耗时、按钮与播报的完整本地化配置表。 |
| `Max` | `int` | `3` | 折叠进站点图标叠堆前直接展示的卡片数量（最小钳制为 `1`）。 |
| `MaxCollapsed` | `int` | `3` | `Max` 的向后兼容别名属性。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `OpensLinks` | `bool` | `true` | 未被回调拦截时点击卡片是否自动打开 `Url`（同步反映在无障碍名称中）。 |
| `Query` | `string?` | `null` | 检索中或空结果时显示在状态旁的弱化查询词。 |
| `Simulation` | `SourceCardsSimulation?` | `null` | 当 `Sources` 为 `null` 时播放的内置 `Live` / `Error` / `Empty` 模拟故事。 |
| `Status` | `SourceCardsStatus` | `Done` | 当前检索状态（`Searching`、`Done`/`Ready` 或 `Error`）。 |
| `Total` | `int?` | `null` | 检索中的预期来源总数（驱动 `"Searching 3 of 7"` 与预留骨架槽位数）。 |
| `Sources` | `IReadOnlyList<SourceCardsSource>?` | `Default showcase` | 按从 1 开始引用顺序排列的来源列表（支持 `INotifyCollectionChanged`）；显式设为 `null` 或空列表显示 `"No sources found"`。 |
| `Content` | `Node?` | `null` | 位于状态行与卡片网格之间的可选 AI 回答内容；其中的 `SourceCitation` 会自动通过上下文注册。 |
| `OnExpandedChanged` | `Action<bool>?` | `null` | 溢出叠堆展开或收起时触发。 |
| `OnHighlightChanged` | `Action<int?>?` | `null` | 引用高亮开始或结束时触发。 |
| `OnOpenSource` | `Action<SourceCardsSource, int>?` | `null` | 向后兼容的卡片激活回调（传入 `source` 与从 0 开始的索引）。 |
| `OnReady` | `Action<SourceCards>?` | `null` | 组件挂载后回调，返回当前实例。 |
| `OnRetry` | `Action?` | `null` | 点击 `Retry` 或 `Search again` 时触发。 |
| `OnSourceInvoked` | `Action<SourceCardsSource, int>?` | `null` | 激活来源卡片时触发（传入 `source` 与从 1 开始的引用编号）。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整入场微升、骨架脉动、数字滚动、高度滑移与预览过渡。 |
| `Reduced` | `1` | 减弱动效：短时透明度淡入，禁用上升位移、缩放与数字滚动。 |
| `Off` | `2` | 关闭动效：卡片、叠堆、计数与预览立即切换到位。 |

### `SourceCitation` (component)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Number` | `int` | `1` | 所引用的 `SourceCardsSource` 的从 1 开始编号。 |
| `HoverHighlight` | `bool` | `true` | 鼠标悬停在该引用胶囊上时是否高亮对应的来源卡片。 |
| `OnClick` | `Action<int>?` | `null` | 所属 `SourceCards` 高亮卡片前触发的可选点击回调。 |
| `Class` | `string?` | `null` | 合并到引用胶囊按钮上的额外 CSS 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到引用胶囊按钮的未匹配 HTML/ARIA 特性。 |

### `SourceCardsLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `List` | `string` | `—` | 来源卡片列表的无障碍名称。 |
| `Searching` | `string` | `—` | `Status` 为 `Searching` 时的状态词。 |
| `Progress` | `Func<int, int?, string>` | `—` | 检索进行中的数量格式化函数（`"3 of 7"` 或 `"3 found"`）。 |
| `Count` | `Func<int, string>` | `—` | 检索完成后的总数格式化函数（`"1 source"`、`"7 sources"`）。 |
| `Duration` | `Func<TimeSpan, string>` | `—` | 数量后的耗时格式化函数（`"2.1s"`、`"1m 5s"`）。 |
| `Failed` | `string` | `—` | `Status` 为 `Error` 时的状态词。 |
| `Empty` | `string` | `—` | `Done` 且无任何来源时的状态词。 |
| `Retry` | `string` | `—` | 检索失败后重试按钮文案。 |
| `SearchAgain` | `string` | `—` | 未找到来源时重新搜索按钮文案。 |
| `ShowAll` | `string` | `—` | 展开隐藏卡片的切换按钮文案。 |
| `ShowLess` | `string` | `—` | 收起全部卡片回叠堆的切换按钮文案。 |
| `More` | `Func<int, string>` | `—` | 溢出叠堆计数格式化函数（`"+4 more"`）。 |
| `CardName` | `Func<int, string, string, bool, string>` | `—` | 组合编号、标题、域名与外链提示的卡片无障碍名称格式化函数。 |
| `StackName` | `Func<int, string, string>` | `—` | 溢出叠堆格无障碍名称格式化函数（`"4 more sources: WebRef, DevAnswers. Show all"`）。 |
| `CitationName` | `Func<int, string, string, string>` | `—` | `SourceCitation` 胶囊无障碍名称格式化函数（`"Source 2: Title, domain"`）。 |
| `Busy` | `string` | `—` | 检索过程中列表报告的忙碌状态文案。 |
| `AnnounceSearching` | `Func<string, string>` | `—` | 搜索开始时的礼貌播报格式化函数。 |
| `AnnounceFound` | `Func<int, string>` | `—` | 搜索完成时的礼貌播报格式化函数。 |
| `AnnounceFailed` | `Func<string, string>` | `—` | 搜索失败时的礼貌播报格式化函数。 |
| `AnnounceSimulated` | `string` | `—` | 自播放模拟开始时发出的播报提示。 |

### `SourceCardsScenario` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Live` | `0` | 依次流出卡片、流式生成带引用回答并循环巡演两个引用直到用户交互。 |
| `Error` | `1` | 模拟搜索失败，保留已到达卡片并提供 `Retry`。 |
| `Empty` | `2` | 模拟未找到任何结果并提供 `Search again`。 |

### `SourceCardsSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Scenario` | `SourceCardsScenario` | `—` | 指定要演示的情景（`Live`、`Error` 或 `Empty`）。 |
| `Sources` | `IReadOnlyList<SourceCardsSource>?` | `—` | 模拟过程中按从 1 开始引用顺序显现的来源列表。 |
| `Query` | `string?` | `—` | `Searching` 期间展示的查询语句。 |
| `EmptyQuery` | `string?` | `—` | `Empty` 情景下展示的查询语句（未设置时回退为 `Query`）。 |
| `Answer` | `string?` | `—` | 逐词流式播放的回答文本；其中的 `[n]` 词元自动渲染为可交互 `SourceCitation`。 |
| `Duration` | `TimeSpan?` | `—` | `Live` 情景结束时显示的检索耗时（如 `"6 sources · 2.1s"`）。 |
| `ErrorText` | `string?` | `—` | `Error` 情景下 `"Search failed"` 后显示的错误详情。 |
| `HasStarted` | `bool` | `—` | 模拟故事已启动播放时为 `true`。 |
| `Time` | `double` | `—` | 当前模拟时间轴进度（单位：秒）。 |
| `Interacted` | `bool` | `—` | 用户在组件内交互后变为 `true`，停止自动巡演与循环。 |

### `SourceCardsSource` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 网页或文档标题（最多显示两行）。 |
| `Url` | `string` | `—` | 未被拦截且 `OpensLinks` 为 `true` 时点击打开的规范 URL。 |
| `Site` | `string?` | `—` | 简短站点/发布者名称（如 `"WebRef"`）；为空时从 `Url` 提取域名。 |
| `Snippet` | `string?` | `—` | 悬浮或聚焦预览浮层中展示的引用原文片段。 |
| `Published` | `string?` | `—` | 预览浮层中展示的可选发布日期文本。 |
| `Id` | `string?` | `—` | 可选稳定主键（省略时使用 `Url`）。 |
| `Icon` | `SvgDocument?` | `—` | 可选 24 × 24 描边站点图标（卡片 14 px、预览 16 px）；为 `null` 时绘制首字母圆盘。 |
| `Relevance` | `double?` | `—` | 可选相关度评分（`0..1`），在预览浮层中显示为低调徽章。 |

### `SourceCardsStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Searching` | `0` | 检索中：旋转加载圈、微光 `"Searching"`、滚动计数与脉动占位槽。 |
| `Done` | `1` | 检索完成：显示 `"7 sources · 2.1s"`，无来源时显示 `"No sources found"`。 |
| `Ready` | `1` | `Done` 的向后兼容别名。 |
| `Error` | `2` | 检索失败：保留已到达卡片、清空占位槽并显示 `"Search failed"` 与可选 `Retry`。 |

## 相关组件

- [Search results](/arc/search-results)：带筛选与排序的完整分页搜索结果列表。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与输出卡片。
- [Hover card](/arc/hover-card)：悬停或聚焦触发的独立浮动预览卡片。
- [Agent plan](/arc/agent-plan)：多源调研中展示智能体执行步骤的计划清单。
- [Agent status](/arc/agent-status)：紧凑的实时智能体运行状态胶囊。

## 源码

- `src/AwA.Arc.Special.Ai.Writing/Ai/SourceCards.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
