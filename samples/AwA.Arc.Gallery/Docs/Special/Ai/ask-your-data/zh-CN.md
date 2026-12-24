---
title: "Ask your data"
summary: "自然语言转 SQL 与图表分析卡片：在可折叠抽屉中流式展示语法高亮 SQL、实时滚动扫描行数、切换交互式柱状图/折线图/数据表，并在底部流式输出洞察结论。"
---

<Demo name="Interactive Ask-Your-Data analytics card" />

## 何时使用

`AskYourData` 在一张卡片内把自然语言提问转化为可核查的 SQL 查询与交互式图表。用户提交问题后，模型生成的 SQL 会带着内置的浅色/深色 OKLCH 语法高亮流式写入可折叠的 `Generated SQL` 抽屉；查询执行期间扫描行数逐位滚动递增；结果就绪后构建为堆叠或分组柱状图、多系列折线图或结构化数据表，并在下方流式呈现在预留两行高度内的文字洞察。生成过的 SQL 始终只需一次点击即可展开核对或复制。

- **产品内自助数据分析**：将自然语言提问框直接嵌入仪表板、指标页或运营后台。
- **可审计的 Text-to-SQL 体验**：在图表旁保留完整 SQL 与元信息（`PostgreSQL · 48 rows · 214ms`），建立分析结果可信度。
- **AI 助手数据问答结果卡**：当问题答案更适合通过趋势图、构成图或明细表阅读时替代大段纯文本。

## 何时不用

- **无自然语言提问的固定查询图表**：数据源和查询固定、仅通过下拉筛选驱动时，请使用 [Bar chart](/arc/bar-chart) 或 [Line chart](/arc/line-chart)。
- **多步骤智能体对话记录中的数据库查询**：如果 SQL 查询只是长链条智能体执行过程的一环，请使用 [Tool call](/arc/tool-call)。
- **工程师手写与调优复杂 SQL**：需要多标签页与完整代码编辑能力时，请使用 [Code editor](/arc/code-editor)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

在 `.awaui` 标记中配置 `<AskYourData>` 的占位文本、数据源与默认图表类型：

```xml
@using AwA.Arc.Special.Ai

<AskYourData
    Placeholder="Ask a question about your data"
    SourceName="analytics"
    Dialect="PostgreSQL"
    DefaultChart="AskYourDataChartKind.Bar"
    KeepSqlOpen="false" />
```

在 C# 中设置 `Source`，并将 `StreamSql`（或 `GenerateSql`）与 `RunQuery` 接到模型及只读数据库接口，同时遵守 `CancellationToken` 以支持随时停止或重新提问：

```csharp
var card = new AskYourData
{
    Source = new AskYourDataSource { Name = "analytics", Dialect = "PostgreSQL" },
    StreamSql = req => model.StreamSqlAsync(req.Question, req.CancellationToken),
    RunQuery = async req =>
    {
        var rows = await db.QueryAsync(req.Sql, req.CancellationToken);
        return new AskYourDataResult
        {
            Title = "Weekly signups by plan",
            Subtitle = "Aug 3 to Oct 25 · 1,430 signups",
            Categories = WeeksOf(rows),
            Series = SeriesByPlan(rows),
            Sql = req.Sql,
            Insight = "Pro and Team plans drove 68% of new signups over the last four weeks.",
            RowCount = rows.Count,
            DurationMs = rows.Milliseconds,
        };
    },
    OnResultReadyDetail = (result, question, sql) => SaveQueryHistory(question, sql, result.Title),
    OnFailed = (ex, msg, stage) => LogError(stage, msg),
};
```

当 `GenerateSql`、`StreamSql`、`RunQuery` 与 `QueryHandler` 均未设置时，组件播放 `Simulation`（默认分析模拟）；若设置 `Simulation = null` 或 `InitialStage = Idle`，则停留在空提问状态。

### 结构

1. **提问栏**：数据库来源徽章（`Source`）、问题输入框（`Question` / `Placeholder`）与 `Ask` / `Stop` 操作按钮。
2. **Generated SQL 折叠抽屉**：含旋转/成功/错误/停止状态图标、交叉淡化的方言/行数/耗时元信息、`Copy SQL` → `Check`（1.9 秒变形确认）、弹簧旋转箭头以及支持横向滚动的语法高亮 SQL 代码区。
3. **结果舞台（`200 px` 绘图区）**：标题与副标题、`Bar` / `Line` / `Table` 视图切换器、带悬停/键盘聚焦聚光列和虚线十字准星的交互式图表、自动翻转浮动提示卡与图例。
4. **文字洞察区**：在图表下方流式显示总结性洞察，并固定预留两行高度防止页面抖动。

### 空状态与快捷引导提问

<Demo name="Empty state & starter prompt suggestions" />

设置 `AutoRun = false` 或 `InitialStage` 为 `Idle` 时，卡片渲染带数据源名称的空提示（`"Ask a question about analytics"`）、引导副标题及可点击的 `Suggestions` 建议胶囊，点击即可触发完整的 Writing → Running → Done 流水线。传入空 `Suggestions` 列表可隐藏建议胶囊；宿主也可随时调用 `Ask()`、`Ask(question)`、`Stop()`、`ResetToIdle()`、`SetChart(kind)`、`SetSqlOpen(open)`、`ToggleSql()`、`CopySql()` 与 `SetActiveCategory(index)`。

### 紧凑宽度与保持 SQL 抽屉展开

<Demo name="Compact width & SQL drawer kept open" />

当卡片宽度低于 `520 px`（`IsCompact == true`）时，数据源徽章精简为圆柱图标，`Bar` / `Line` / `Table` 分段切换器自动移入结果区图例上方占满整行，过宽的 SQL 代码与数据表在各自区域内横向滚动。设置 `KeepSqlOpen = true` 可在查询启动后保持语法高亮 SQL 抽屉展开而不自动折叠。

### 组合与外壳属性

`AskYourData` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **流式 SQL 与洞察输出**：SQL 记号与底部洞察按每 34 ms 写入 4 个词块、140 ms 逐块淡入的节奏呈现，在浅/深色 OKLCH 语法高亮下保持布局稳定。
- **SQL 抽屉弹簧与滚动行数**：SQL 抽屉通过 300 ms 无回弹弹簧展开与折叠；`RowsScanned` 在预留宽度内以等宽数字逐位滚动递增。
- **图表绘制动画**：柱形以 320 ms 从基线升起（错峰最多 180 ms），折线以 460 ms 从左向右绘出，视图切换在固定区域内交叉淡化（100 ms 淡出 / 160 ms 淡入）。
- **主题与时钟规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）及 `MotionLevelOverride`，由 AwAUI `UIClock` 驱动。

## 无障碍与键盘

- **SQL 抽屉与非纯色状态**：`Generated SQL` 切换按钮暴露 `aria-expanded`，各阶段状态始终搭配图标（加载圈、对勾、警示、停止方块）与文字说明。
- **键盘可探索图表**：图表画布可接收焦点，并通过 `aria-live="polite"` 随左右方向键逐类目播报实时读数（如 `"Aug 10: Free 61, Pro 26, Team 10, total 99"`）。
- **礼貌型流程播报**：SQL 生成中、查询执行中、图表标题、返回行数、洞察结论、错误与模拟提示均通过 `aria-live="polite"` 播报。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次经过问题输入框、`Ask`/`Stop`、`Generated SQL` 折叠行、`Copy SQL`、SQL 滚动区、图表切换器、图表画布以及引导建议或 `Retry`。 |
| `Enter` | 在输入框中提交问题；在折叠行、切换器或建议胶囊上激活对应操作。 |
| `Escape` | 焦点在输入框时中止运行中的查询；焦点在图表上时清除当前高亮读数。 |
| `ArrowLeft` / `ArrowRight` / `Home` / `End` | 焦点在图表上时切换不同分类的聚光读数；焦点在视图切换器上时切换图表类型。 |

## API 参考

`AskYourData` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoRun` | `bool?` | `null` | 挂载后是否自动执行初始 `Question`（`Simulation` 模式下默认 `true`）。 |
| `Chart` | `AskYourDataChartKind?` | `null` | 受控图表视图覆盖（`Bar`、`Line` 或 `Table`）；为 `null` 时使用结果或 `DefaultChart`。 |
| `DefaultChart` | `AskYourDataChartKind` | `Bar` | 结果未指定视图时使用的默认图表类型。 |
| `Dialect` | `string` | `"PostgreSQL"` | 显示在 SQL 元信息中的数据库方言简写。 |
| `InitialResult` | `AskYourDataResult?` | `null` | 可选挂载时立即呈现的预设分析结果。 |
| `InitialStage` | `AskYourDataStage?` | `null` | 可选初始阶段覆盖（如设为 `Idle` 以停留在空提问状态）。 |
| `KeepSqlOpen` | `bool` | `false` | 查询开始执行后是否保持 `Generated SQL` 抽屉展开而不自动折叠。 |
| `Labels` | `AskYourDataLabels` | `Default` | 提示语、阶段标题、计数单位与无障碍播报的本地化配置表。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | 单实例动效级别覆盖（`Full` / `Reduced` / `Off`）。 |
| `Placeholder` | `string` | `"Ask a question about your data"` | 空问题输入框的占位文本。 |
| `Question` | `string?` | `null` | 输入框中显示的自然语言问题（回退至 `Simulation.Question`）。 |
| `Simulation` | `AskYourDataSimulation?` | `Default` | 内置或自定义分析模拟，按关键词匹配 SQL、扫描行数与图表结果。 |
| `Source` | `AskYourDataSource?` | `analytics · PostgreSQL` | 数据库元信息（`Name`、`Dialect` 与可选 SVG `Mark`）。 |
| `SourceName` | `string` | `"analytics"` | 输入框来源徽章与空提示中显示的数据库名称简写。 |
| `Suggestions` | `IReadOnlyList<string>?` | `null` | 引导提问建议胶囊；为 `null` 时采用模拟建议，空列表则隐藏。 |
| `GenerateSql` | `Func<AskYourDataSqlRequest, Task<string>>?` | `null` | 异步返回完整 SQL 字符串的生成委托（按每 34 ms 4 记号逐步揭示）。 |
| `OnChartChanged` | `Action<AskYourDataChartKind>?` | `null` | 用户在 `Bar`、`Line` 与 `Table` 视图间切换时触发。 |
| `OnCopySql` | `Action<string>?` | `null` | 用户点击 `Copy SQL` 时触发，传入完整 SQL 文本。 |
| `OnFailed` | `Action<Exception, string, AskYourDataErrorStage>?` | `null` | SQL 生成或查询执行抛出异常时触发（用户主动 `Stop` 不触发）。 |
| `OnQuestionChanged` | `Action<string>?` | `null` | 问题输入框文本变化时触发。 |
| `OnReady` | `Action<AskYourData>?` | `null` | 组件挂载完成后触发一次，传入实例引用。 |
| `OnResultReady` | `Action<AskYourDataResult>?` | `null` | 查询结果就绪时触发的简写回调。 |
| `OnResultReadyDetail` | `Action<AskYourDataResult, string, string>?` | `null` | 查询结果就绪时触发的详细回调，接收 `(result, question, sql)`。 |
| `OnStageChanged` | `Action<AskYourDataStage>?` | `null` | 流水线阶段发生变化时触发。 |
| `QueryHandler` | `Func<string, AskYourDataResult>?` | `null` | 同步查询处理委托简写，接收问题字符串并返回结果。 |
| `RunQuery` | `Func<AskYourDataQueryRequest, Task<AskYourDataResult>>?` | `null` | 异步执行只读 SQL 并返回可绘图 `AskYourDataResult`。 |
| `StreamSql` | `Func<AskYourDataSqlRequest, IAsyncEnumerable<string>>?` | `null` | 异步流式 SQL 生成委托（优先级高于 `GenerateSql`）。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `Announcement` | `string` | `""` | 最近一条礼貌型实时区域播报文本的只读属性。 |
| `DisplayedChart` | `AskYourDataChartKind` | `Bar` | 当前屏幕上激活的图表视图（`Bar`、`Line` 或 `Table`）。 |
| `IsCompact` | `bool` | `false` | 卡片宽度低于 520 px 时的只读紧凑标志。 |
| `IsSqlOpen` | `bool` | `false` | `Generated SQL` 抽屉当前是否展开的只读标志。 |
| `Result` | `AskYourDataResult?` | `null` | 当前展示的只读 `AskYourDataResult` 对象。 |
| `RowsScanned` | `long` | `0` | 查询执行期间实时滚动的已扫描行数。 |
| `Sql` | `string` | `""` | 抽屉中当前累计显示的只读 SQL 文本。 |
| `Stage` | `AskYourDataStage` | `Idle` | 当前流水线生命周期阶段。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧抽屉、流式词块淡入、升起柱形与折线绘制动画。 |
| `Reduced` | `1` | 减弱动效：图表与抽屉立即落位并配合短交叉淡化。 |
| `Off` | `2` | 立即切换状态，无动画也无活动计时器。 |

### `AskYourDataChartKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Bar` | `0` | 柱状图（`Stacked == true` 时堆叠展示，为 `false` 时并排分组展示）。 |
| `Line` | `1` | 多系列折线图，悬停或键盘定位时显示环形高亮点。 |
| `Table` | `2` | 按分类行与系列列排列的数据表格视图。 |

### `AskYourDataErrorStage` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Sql` | `0` | 在 SQL 生成阶段（`GenerateSql` 或 `StreamSql`）发生异常。 |
| `Query` | `1` | 在只读查询执行阶段（`RunQuery` 或 `QueryHandler`）发生异常。 |

### `AskYourDataLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Question` | `string` | `"Question"` | 自然语言问题输入框的无障碍名称。 |
| `Ask` | `string` | `"Ask"` | 主提交按钮文案。 |
| `Stop` | `string` | `"Stop"` | 运行进行中按钮切换显示的停止文案。 |
| `EmptyTitle` | `Func<string, string>` | `—` | 空状态主标题格式化函数，接收数据源名称（如 `"Ask a question about analytics"`）。 |
| `EmptyHint` | `string` | `—` | 空状态主标题下方的辅助引导提示。 |
| `Suggestions` | `string` | `"Try asking"` | 引导建议胶囊列表上方标题。 |
| `GeneratedSql` | `string` | `"Generated SQL"` | 可折叠 SQL 抽屉切换行标题。 |
| `WritingMeta` | `string` | `"Generating"` | SQL 流式生成期间抽屉右侧元信息标签。 |
| `RunningMeta` | `string` | `"Running"` | 查询执行期间抽屉右侧元信息标签。 |
| `CopySql` | `string` | `"Copy SQL"` | 复制 SQL 按钮无障碍标签。 |
| `SqlCode` | `string` | `"SQL query"` | 可滚动 SQL 代码区无障碍名称。 |
| `WritingSql` | `string` | `"Writing SQL"` | 模型编写 SQL 阶段的标题文案。 |
| `RunningQuery` | `string` | `"Running query"` | 数据库执行查询阶段的标题文案。 |
| `RowsScanned` | `string` | `"rows scanned"` | 滚动扫描行数计数器后的单位文本。 |
| `NoData` | `string` | `"No rows matched"` | 查询未返回任何分类或系列时的提示标题。 |
| `NoDataHint` | `string` | `—` | `NoData` 标题下方的辅助提示语。 |
| `SqlFailed` | `string` | `"Couldn't write SQL"` | SQL 生成异常时的阶段标题。 |
| `QueryFailed` | `string` | `"Query failed"` | 查询执行异常时的阶段标题。 |
| `Stopped` | `string` | `"Stopped"` | 用户主动取消运行后的阶段标题。 |
| `StoppedHint` | `string` | `—` | `Stopped` 标题下方的辅助说明。 |

### `AskYourDataLegendValue` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Sum` | `0` | 图例旁显示各分类之和（适合注册数等流量指标）。 |
| `Last` | `1` | 图例旁显示最后一个分类的值（适合 MRR 等存量指标）。 |
| `None` | `2` | 图例仅显示系列名称，不附带汇总数字。 |

### `AskYourDataQueryRequest` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Sql` | `string` | `—` | 生成后待执行的只读 SQL 查询语句。 |
| `Question` | `string` | `—` | 用户提交的原始自然语言问题。 |
| `CancellationToken` | `CancellationToken` | `—` | 用户点击 `Stop` 或发起新提问时触发取消的令牌。 |

### `AskYourDataResult` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 展示在可视化区域上方的图表主标题。 |
| `Subtitle` | `string?` | `null` | 可选次级上下文说明（如 `"Aug 3 to Oct 25 · 1,430 signups"`）。 |
| `Categories` | `IReadOnlyList<string>` | `—` | 有序 X 轴分类标签 / 表格行标签。 |
| `Series` | `IReadOnlyList<AskYourDataSeries>` | `—` | 沿 `Categories` 分布的有序数据系列集合。 |
| `Sql` | `string` | `—` | 显示在 SQL 抽屉中的实际执行查询语句。 |
| `Insight` | `string` | `—` | 在图表下方流式展示的一两句结论洞察。 |
| `Stacked` | `bool` | `true` | 为 `true` 时堆叠柱形并汇总图例与读数；为 `false` 时并排分组展示。 |
| `LegendValue` | `AskYourDataLegendValue?` | `null` | 图例数值展示模式（`Sum`、`Last` 或 `None`）；`null` 时随 `Stacked` 默认取 `Sum` 或 `None`。 |
| `Chart` | `AskYourDataChartKind?` | `null` | 该结果优先打开的图表类型；为 `null` 时回退到 `DefaultChart`。 |
| `CategoryLabel` | `string?` | `null` | `Table` 视图首列表头名称（默认 `"Category"`）。 |
| `FormatValue` | `Func<double, string>?` | `null` | 刻度、图例值、读数与表格单元格自定义格式化函数（如 `"$258k"`）。 |
| `RowCount` | `long?` | `null` | 查询返回行数，显示在 SQL 元信息中（如 `"48 rows"`）。 |
| `DurationMs` | `double?` | `null` | 查询执行毫秒耗时，显示在 SQL 元信息中（如 `"214ms"` 或 `"1.2s"`）。 |
| `HasData` | `bool` | `computed` | 当 `Categories` 与 `Series` 均非空时为 `true`。 |

### `AskYourDataSeries` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定的系列标识符。 |
| `Label` | `string` | `—` | 显示在图例、悬停读数与表格列头中的系列名称。 |
| `Values` | `IReadOnlyList<double>` | `—` | 与 `AskYourDataResult.Categories` 一一对应的数值序列。 |
| `Color` | `Color?` | `null` | 可选自定义系列色；默认取 Arc 图表调色板。 |

### `AskYourDataSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Question` | `string?` | `null` | 挂载后预填并自动运行的默认提问文本。 |
| `Suggestions` | `IReadOnlyList<string>?` | `null` | 空状态下提供的模拟推荐问题胶囊。 |
| `Source` | `AskYourDataSource?` | `null` | 模拟查询的数据库源元信息。 |
| `Answers` | `IList<AskYourDataSimulationAnswer>?` | `null` | 按顺序与提问进行关键词匹配的模拟回答列表。 |
| `Fallback` | `AskYourDataSimulationAnswer?` | `null` | 未命中任何关键词时使用的兜底回答；为 `null` 时进入无数据状态。 |

### `AskYourDataSimulationAnswer` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Keywords` | `IList<string>` | `—` | 不区分大小写匹配提问文本的关键词列表。 |
| `Sql` | `string` | `—` | 在抽屉中逐步揭示的模拟 SQL（兜底回答支持 `{keyword}` 占位替换）。 |
| `RowsScanned` | `long` | `—` | 运行态滚动计数器的目标扫描行数。 |
| `Result` | `AskYourDataResult?` | `null` | 供图表渲染的模拟结果；为 `null` 时进入 `NoData` 状态。 |

### `AskYourDataSource` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在提问框与空提示中的数据库或 Schema 名称。 |
| `Dialect` | `string?` | `null` | 显示在 SQL 元信息开头的方言标签（如 `"PostgreSQL · 48 rows"`）。 |
| `Mark` | `SvgDocument?` | `null` | 可选 24×24 描边 SVG 图标；默认绘制数据库圆柱图标。 |

### `AskYourDataSqlRequest` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Question` | `string` | `—` | 需要翻译为 SQL 的自然语言问题。 |
| `Source` | `AskYourDataSource` | `—` | 当前数据源元信息（`Name` 与 `Dialect`）。 |
| `CancellationToken` | `CancellationToken` | `—` | 用户点击 `Stop` 或提交新问题时触发取消的令牌。 |

## 相关组件

- [Bar chart](/arc/bar-chart)：用于固定查询的独立堆叠或分组柱状图。
- [Line chart](/arc/line-chart)：不涉及自然语言 SQL 生成的多系列折线图。
- [Tool call](/arc/tool-call)：嵌入智能体对话记录中的结构化工具调用与结果行。
- [Reasoning block](/arc/reasoning-block)：可折叠的模型思维链推理展示块。
- [Code editor](/arc/code-editor)：适合手写与调优 SQL 的全功能语法高亮编辑器。

## 源码

- `src/AwA.Arc.Special.Ai.Ops/Ai/AskYourData.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
