---
title: "AI 补全列"
summary: "数据表中的 AI 批量补全列卡片：用同一条提示词逐行运行并发任务，单元格在执行时展示微光活动状态，最终落定为带引用来源的结果或可重试的失败项。"
---

<Demo name="AI spreadsheet column enrichment" />

## 何时使用

`EnrichColumn` 是一张包含单列 AI 批量补全的数据表卡片。同一条提示词沿每一行依次运行：单元格先进入 `Queued` 排队状态，在 `Running` 执行期间通过微光动画展示实时进度，随后落定为简洁的结果与可点击的来源引用——或在超时/无结果时显示 `Failed` 与单行重试入口。用户可随时中止运行（自动恢复该行之前的值）、重跑整列或单行、仅重试失败行，也可以通过弹性折叠编辑器原地修改列名与提示词。

- **公司、客户或供应商背景补全**：对账户列表批量检索员工规模、融资轮次、合规状态或技术栈。
- **逐行分类与摘要生成**：对每条记录执行同一提示词，并在答案旁保留可核查的网页来源链接。
- **CRM 与运营审核台**：在同一张表格卡片内提供并发队列调度、中途取消以及失败项单行恢复能力。

## 何时不用

- **多列公式计算与电子表格编辑**：需要多列编辑、冻结列或公式能力时，请使用 [Spreadsheet grid](/arc/spreadsheet-grid) 或 [Table](/arc/table)。
- **针对整个数据集提出单一问题**：请直接执行单次问答并展示一条结论，无需按行拆列。
- **追踪单次智能体的工具调用明细**：请使用 [Tool call](/arc/tool-call) 或 [Agent status](/arc/agent-status)。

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

<EnrichColumn Title="Target accounts"
              ColumnName="Headcount and funding"
              Prompt="Find headcount and latest funding round"
              Concurrency="3"
              Rows="@_rows"
              EnrichAsync="@EnrichRowAsync"
              OnCellStateChanged="@HandleCellStateChanged" />
```

### C# 编程式用法

```csharp
@using AwA.Arc.Special.Ai

var table = new EnrichColumn
{
    Title = "Target accounts",
    Rows = accounts.Select(a => new EnrichColumnRow(a.Id, a.Name, a.Domain)).ToList(),
    Column = new EnrichColumnDefinition("Headcount and funding", "Find headcount and latest funding round"),
    Concurrency = 2,
    EnrichAsync = async (row, context) =>
    {
        context.SetActivity($"Searching for {row.Primary}");
        var answer = await enrichmentService.EnrichAsync(row.Secondary, context.Prompt, context.CancellationToken);
        if (answer is null)
        {
            throw new InvalidOperationException("No source found");
        }
        return new EnrichColumnResult(answer.Value, answer.Host)
        {
            SourceInfo = new EnrichColumnSource(answer.Host, answer.Url),
        };
    },
    OnCellStateChanged = (row, cell) =>
    {
        if (cell.Status == EnrichColumnCellStatus.Done)
        {
            store.Save(row.Id, cell);
        }
    },
};
```

当 `Rows` 为 `null` 且保持默认 `Simulation` 时，卡片会播放内置模拟补全表并在顶栏注明 `"sample data"`，期间不发出任何网络请求；若同时将 `Simulation` 设为 `null`，则会呈现空白表格框（`"0 rows"`）。传入自定义 `Rows` 但不绑定 `Enrich` / `EnrichAsync` 时，各行以 `Idle` 状态静置；可通过 `InitialCells` 传入已保存结果，在未显式重跑前保持完整呈现。

### 结构组成

1. **顶栏**：表格 `Title`、行数及可选 `Note`、**Reset**、**Retry failed** 与主列操作按钮（**Run column** / **Stop** / **Re-run**）。
2. **列头与行内编辑器**：实体行表头与带闪光图标的 AI 列头（含 `ColumnName`、`Prompt` 与 `IsEditable` 编辑按钮），以及下方临界阻尼展开的编辑器（`BeginEdit()` / `SaveEdit()`）。
3. **进度细线**：任意工作者处于活跃状态时，表头下方显示 `2 px` 强调色进度条。
4. **数据行**：包含 `16 px` 行图标（无 `Logo` 时显示首字母徽标）、主名称与副域名、`16 px` 多形态状态图标、交叉淡化/微光单元格内容、来源引用链接以及单行运行/重试控件。
5. **页脚**：模型 `Mark`、名称与说明（`ModelName`），以及滚动等宽的完成/失败计数。

### 单元格状态

| `EnrichColumnCellStatus` | 图标 | 单元格内容 |
| --- | --- | --- |
| `Idle` | 浅色虚线圆环 | 短横线占位 |
| `Queued` | 时钟图标 | 等待空闲工作者槽位时显示 `"Queued"` |
| `Running` | 旋转加载圈（`800 ms` 一圈） | 通过 `context.SetActivity(...)` 更新的微光活动文案 |
| `Done` | 自绘制对勾（`240 ms`） | 落定结果（单行省略，悬停看全文）与来源引用链接 |
| `Failed` | 红色警示图标 | `"Failed"`、错误原因以及单行重试按钮 |

## 示例

### Series B 合规表（7 行 · 3 个并发工作者）

将 `Concurrency` 设为 `3` 后，工作者每隔 `140 ms` 错峰启动并从实时队列领行，因此中途修改或移除某行绝不会处理过时定义。中途点击停止会取消各个进行中的 `CancellationToken` 并恢复原先单元格内容；点击单行重试仅重跑该行并递增 `Attempt`。

<Demo name="Series B compliance table (7 rows · 3 concurrent workers)" />

### 窄屏密度与减弱动效

`EnrichColumn` 按自身宽度自动切换密度（也可通过 `DensityOverride` 强制指定 `Regular`、`Compact` 或 `Narrow`）：低于 `560 px`（`Compact`）时收起域名副标题、来源文本标签（保留箭头外链图标）与模型详情；低于 `440 px`（`Narrow`）时左右留白收紧至 `16 px`，结果文本在 `60 px` 行高中折成两行，失败原因收拢到 `"Failed"` 标签后（悬停或聚焦可读取）。在 `Reduced` 动效下加载圈半速旋转、对勾立即绘出。

<Demo name="Narrow density & Reduced motion" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnCellChanged`、`OnCellStateChanged`、`OnColumnChanged`、`OnPromptChanged`、`OnReady`、`OnRunCompleted`、`OnRunSettled`、`OnSourceRequested`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

所有保留的 `DrawingSurface` 图层通过单一 `UIClock` 帧循环更新，动画期间零 DOM 重建，落定后零空闲计时器：

| 变化 | `Full`（完整） | `Reduced`（减弱） | `Off`（关闭） |
| --- | --- | --- | --- |
| 单元格状态交叉淡化 | 旧内容 `100 ms` 淡出，新内容 `160 ms` 淡入并上移 `2 px` | `120 ms` 交叉淡化，无位移 | 立即切换 |
| 状态图标与完成对勾 | 图标 `120 ms` 淡入并缩放（`0.6 → 1`）；对勾 `240 ms` 描出 | 仅交叉淡化；对勾直接完整显示 | 立即切换 |
| 运行微光与加载圈 | 微光每 `1.8 s` 扫过一次；加载圈每 `800 ms` 旋转一圈 | 文字静止；加载圈 `1.6 s` 一圈 | 全部静止 |
| 行内列编辑器 | 临界阻尼高度弹簧（`0.25 s`，无回弹） | 立即展开/收起 | 立即展开/收起 |
| 行操作按钮显隐 | 悬停、聚焦或触控时 `160 ms` 淡入 | `120 ms` 淡入 | 立即显示 |

## 无障碍与键盘

- 表格语义将每行的实体名称设为行标题，将 AI 列的名称与提示词设为列标题。
- 每种单元格状态都将独立几何图标与明确文本配对（`Queued`、微光活动文案、结果值或带原因的 `Failed`），绝不单纯依赖颜色区分。
- 礼貌型实时区域（`aria-live="polite"`）播报开始运行、主动停止与最终完成/失败统计，并在运行模拟数据时明确提示。
- 每行操作按钮均带有对应行名的无障碍标签（如 `"Run Linear"`、`"Retry Quarry Labs"`），在键盘聚焦与触屏设备上保持可触达。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在顶栏按钮、列编辑按钮、每行的运行/重试按钮以及来源引用链接之间移动焦点。 |
| `Enter` / `Space` | 运行/停止/重跑整列、运行单行、重试失败单元格或打开来源链接。 |
| `Ctrl+Enter` / `Cmd+Enter` | 在行内编辑器中保存修改后的列名与提示词并立即重跑全部行。 |
| `Escape` | 不保存并关闭行内编辑器，将焦点返回编辑按钮。 |

## API 参考

`EnrichColumn` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoRun` | `bool` | `true` | 未通过 `InitialCells` 预填数据时，挂载后是否自动执行一轮补全。 |
| `Column` | `EnrichColumnDefinition?` | `null` | AI 列名称与提示词定义（优先级高于 `ColumnName` 与 `Prompt`）。 |
| `ColumnName` | `string` | `"Pricing model"` | 未设置 `Column` 时使用的 AI 列标题。 |
| `Concurrency` | `int` | `2` | 最大并发执行行数（最小为 `1`，工作者按 `140 ms` 错峰启动）。 |
| `DensityOverride` | `EnrichColumnDensity?` | `null` | 覆盖自动响应式密度（`Regular`、`Compact`、`Narrow`）。 |
| `IsEditable` | `bool` | `true` | 是否显示列头上的行内编辑铅笔按钮。 |
| `Labels` | `EnrichColumnLabels` | `Default` | 本地化文案与读屏播报格式化配置。 |
| `Model` | `EnrichColumnModel?` | `null` | 页脚显示的模型名称、工具说明与 SVG 徽标。 |
| `ModelName` | `string` | `"Claude Sonnet 4"` | 未设置 `Model` 时显示的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例覆盖主题动效等级（`Full`、`Reduced`、`Off`）。 |
| `Note` | `string?` | `null` | 顶栏行数旁显示的简短附注（模拟状态下默认为 `"sample data"`）。 |
| `Prompt` | `string` | `"Find starting price and whether a free tier exists"` | 未设置 `Column` 时对每行执行的提示词。 |
| `Simulation` | `EnrichColumnSimulation?` | `CreateDefault()` | `Rows` 为 `null` 时播放的内置模拟；显式设为 `null` 可展示空框架。 |
| `Title` | `string` | `"Prospects"` | 顶栏表格标题（未显式设置时回退到 `Simulation.Title`）。 |
| `InitialCells` | `IReadOnlyDictionary<string, EnrichColumnCell>?` | `null` | 按行 ID 预填的已有单元格结果字典。 |
| `Rows` | `IReadOnlyList<EnrichColumnRow>?` | `null` | 待补全的数据行列表；为 `null` 时播放 `Simulation.Rows`。 |
| `Enrich` | `Func<EnrichColumnRow, string, int, EnrichColumnResult>?` | `null` | 同步单行补全委托（参数为行、提示词、尝试次数）。 |
| `EnrichAsync` | `Func<EnrichColumnRow, EnrichColumnContext, Task<EnrichColumnResult>>?` | `null` | 异步单行补全委托，提供 `SetActivity` 与 `CancellationToken`。 |
| `OnCellChanged` | `Action<EnrichColumnRow, EnrichColumnCellStatus, string?>?` | `null` | 任意单元格状态变化时触发的兼容回调。 |
| `OnCellStateChanged` | `Action<EnrichColumnRow, EnrichColumnCell>?` | `null` | 单元格状态变化时触发，传入完整不可变 `EnrichColumnCell`。 |
| `OnColumnChanged` | `Action<EnrichColumnDefinition>?` | `null` | 编辑并保存列名或提示词时触发。 |
| `OnPromptChanged` | `Action<string>?` | `null` | 编辑并保存提示词时触发的兼容回调。 |
| `OnReady` | `Action<EnrichColumn>?` | `null` | 组件挂载完成时触发，传入组件实例。 |
| `OnRunCompleted` | `Action<int, int>?` | `null` | 整轮运行结束时触发，传入 `(doneCount, failedCount)`。 |
| `OnRunSettled` | `Action<IReadOnlyDictionary<string, EnrichColumnCell>, bool>?` | `null` | 运行完成或停止后触发，传入 `(cellsSnapshot, wasStopped)`。 |
| `OnSourceRequested` | `Action<EnrichColumnRow, EnrichColumnSource>?` | `null` | 用户点击来源引用链接时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |
| `Cells` | `IReadOnlyDictionary<string, EnrichColumnCell>` | `只读` | 按行 ID 索引的当前所有单元格状态快照。 |
| `IsEditing` | `bool` | `只读` | 行内列编辑器当前是否处于打开状态。 |
| `IsRunning` | `bool` | `只读` | 当前是否有任意单元格正在排队或执行中。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整交叉淡化、微光扫描、自绘制对勾与高度弹簧。 |
| `Reduced` | `1` | 减弱动效：短交叉淡化、半速加载圈，无微光与位移。 |
| `Off` | `2` | 关闭动效：静态图标与即时状态更新。 |

### `EnrichColumnCell` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Status` | `EnrichColumnCellStatus` | `—` | 当前单元格所处补全状态。 |
| `Value` | `string?` | `—` | `Done` 状态下的结果文本。 |
| `Source` | `EnrichColumnSource?` | `—` | 关联该结果的来源引用对象。 |
| `Error` | `string?` | `—` | `Failed` 状态下显示的错误原因。 |
| `Activity` | `string?` | `—` | `Running` 状态下微光显示的当前动作文案。 |
| `Attempt` | `int` | `—` | 该单元格已执行的尝试次数（首次为 `1`）。 |
| `HasValue` | `bool` | `—` | 单元格是否已持有有效结果 `Value`。 |

### `EnrichColumnCellStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 尚未运行，显示短横线占位。 |
| `Running` | `1` | 正在补全中，显示旋转加载圈与微光活动文本。 |
| `Done` | `2` | 已完成，展示结果文本与可选来源链接。 |
| `Failed` | `3` | 执行失败，显示警示图标、原因与单行重试按钮。 |
| `Queued` | `4` | 排队等待空闲工作者，显示时钟图标与 `"Queued"`。 |

### `EnrichColumnContext` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Row` | `EnrichColumnRow` | `—` | 当前正在处理的数据行。 |
| `Column` | `EnrichColumnDefinition` | `—` | 本单元格启动时快照的列定义。 |
| `Prompt` | `string` | `—` | 当前行执行所用的提示词文本。 |
| `Attempt` | `int` | `—` | 当前尝试次数（首次为 `1`，重试递增）。 |
| `CancellationToken` | `CancellationToken` | `—` | 当用户停止、重置或覆盖列时触发取消。 |

### `EnrichColumnDefinition` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | AI 列标题文本。 |
| `Prompt` | `string` | `—` | 整列逐行执行的提示词内容。 |

### `EnrichColumnDensity` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Regular` | `0` | `560 px` 及以上宽度：展示域名、来源文案与模型详情。 |
| `Compact` | `1` | 低于 `560 px`：隐藏域名、来源文本与模型详情。 |
| `Narrow` | `2` | 低于 `440 px`：边距收窄为 `16 px`，结果在 `60 px` 行高内折成两行并收起失败原因。 |

### `EnrichColumnLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `RowHeader` | `string` | `—` | 实体名称列的表头文案。 |
| `Rows` | `Func<int, string>` | `—` | 格式化顶栏行数显示（如 `"5 rows"`）。 |
| `SampleNote` | `string` | `—` | 播放内置模拟时行数旁显示的附注文案。 |
| `RunColumn` | `string` | `—` | 尚未运行任何行时的主按钮文案。 |
| `Stop` | `string` | `—` | 运行中主按钮的停止文案。 |
| `Rerun` | `string` | `—` | 已有结果后主按钮的重跑文案。 |
| `Reset` | `string` | `—` | 顶栏 Reset 重置按钮文案。 |
| `RetryFailed` | `string` | `—` | 顶栏 Retry failed 批量重试失败项按钮文案。 |
| `EditColumn` | `string` | `—` | 列头编辑铅笔按钮的无障碍名称。 |
| `ColumnName` | `string` | `—` | 行内编辑器中列名输入框的标签。 |
| `Prompt` | `string` | `—` | 行内编辑器中提示词输入框的标签。 |
| `SaveHint` | `string` | `—` | 编辑器输入框下方的快捷键提示（如 `"⌘ + Enter"`）。 |
| `SaveAndRun` | `string` | `—` | 编辑器内保存并重新运行的按钮文案。 |
| `Cancel` | `string` | `—` | 编辑器内取消按钮文案。 |
| `NotRun` | `string` | `—` | 读屏器为未运行短横线朗读的语义文本。 |
| `Queued` | `string` | `—` | 排队中单元格显示文本。 |
| `Working` | `Func<EnrichColumnRow, string>` | `—` | 调用 `SetActivity` 前显示的默认微光活动文案。 |
| `Failed` | `string` | `—` | 失败单元格标签文案。 |
| `UnknownError` | `string` | `—` | 异常无消息时使用的默认错误说明。 |
| `RunRow` | `Func<string, string>` | `—` | 单行运行按钮的无障碍名称格式化回调（如 `"Run Linear"`）。 |

### `EnrichColumnModel` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 页脚展示的模型名称。 |
| `Detail` | `string?` | `—` | 名称后的次要说明（如 `"web search"`），低于 `560 px` 时隐藏。 |
| `Mark` | `SvgDocument?` | `—` | 可选的 24 × 24 描边 SVG 模型徽标；为 `null` 时绘制闪光图标。 |
| `MarkColor` | `Color?` | `—` | `Mark` 的可选着色；为 `null` 时使用主题 `Accent`。 |

### `EnrichColumnResult` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 补全落定的结果值文本。 |
| `Source` | `string?` | `—` | 未设置 `SourceInfo` 时使用的来源文本标签。 |
| `Error` | `string?` | `—` | 可选错误说明（无需抛异常即可标记失败）。 |
| `Activity` | `string?` | `—` | 可选的最终活动说明文本。 |
| `SourceInfo` | `EnrichColumnSource?` | `—` | 结构化来源引用（包含 `Label` 与 `Href`），优先于 `Source`。 |

### `EnrichColumnRow` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 行的稳定唯一标识，用于索引 `Cells` 与 `InitialCells`。 |
| `Primary` | `string` | `—` | 行标题主文本（即 `Name`）。 |
| `Secondary` | `string` | `—` | 副文本（如域名 `Domain`），低于 `560 px` 时折叠。 |
| `Name` | `string` | `—` | `Primary` 的兼容别名。 |
| `Domain` | `string?` | `—` | `Secondary` 的兼容别名。 |
| `Logo` | `SvgDocument?` | `—` | 可选的 24 × 24 SVG 徽标（绘制为 `16 px`）；为 `null` 时显示首字母方块。 |
| `LogoColor` | `Color?` | `—` | `Logo` 的可选着色。 |

### `EnrichColumnSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string?` | `—` | 未显式设置 `Title` 时使用的模拟表名。 |
| `Column` | `EnrichColumnDefinition?` | `—` | 未显式设置 `Column` 时使用的模拟列定义。 |
| `Model` | `EnrichColumnModel?` | `—` | 未显式设置 `Model` 时使用的模拟页脚模型。 |
| `Rows` | `IList<EnrichColumnRow>?` | `—` | 按序排列的模拟数据行。 |
| `Answers` | `IList<EnrichColumnSimulationAnswer>?` | `—` | 按 `RowId` 匹配的模拟步骤、答案、来源及首次失败配置。 |

### `EnrichColumnSimulationAnswer` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `RowId` | `string` | `—` | 对应的 `EnrichColumnRow.Id`。 |
| `Value` | `string` | `—` | 模拟完成时填入的答案文本。 |
| `Source` | `EnrichColumnSource?` | `—` | 完成后附带的来源引用。 |
| `Steps` | `IList<EnrichColumnSimulationStep>` | `—` | 落定前依次播放的活动文案与耗时列表。 |
| `Error` | `string?` | `—` | 首次尝试时触发的可选错误消息，用于演示重试恢复。 |

## 相关组件

- [Table](/arc/table)：不带 AI 补全列的通用可排序、虚拟化数据表格。
- [Spreadsheet grid](/arc/spreadsheet-grid)：支持公式、冻结列与多列编辑的完整电子表格。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent status](/arc/agent-status)：紧凑的实时智能体活动状态胶囊。

## 源码

- `src/AwA.Arc.Special.Ai.Ops/Ai/EnrichColumn.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
