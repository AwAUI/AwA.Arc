---
title: "模型详情卡 Model card"
summary: "模型详情卡片：切换模型时价格、上限与分数原位滚动到新值，用量滑块实时估算月度费用，基准条展示模型排名，Compare 模式交叉淡化切换到与任意对手的并排对比表。"
---

<Demo name="Interactive model switcher & live cost estimator" />

## 何时使用

`ModelCard` 全面展示单个 AI 模型的能力边界：它支持哪些输入模态、上下文窗口能容纳多少内容、每百万 token 的单价是多少，以及在关键基准测试中相对相近对手的表现。切换模型时，价格、上限、页数与分数都在原位以等宽数字滚动到新值；几何刻度的用量滑块实时计算月度成本；Compare 开关交叉淡化切换到与任一对手的并排对比表。四个面板叠放在同一个网格单元中，因此在模型、视图或状态切换时卡片高度始终保持稳定。

- **模型选择器的详情面板**：在用户把某个模型设为默认之前，展示高亮模型支持的模态、上下文容量与预估开销。
- **模型目录或市场页面**：将吞吐/长度限制、每百万 token 定价以及与竞品的基准对比汇总在一张卡片中。
- **工作区模型设置页**：让团队管理员评估候选模型升级方案，并在同一界面与当前默认模型做并排核对。

## 何时不用

- **从大量模型列表中挑选一个**：渲染紧凑的 [Model picker](/arc/model-picker) 或 [Model menu](/arc/model-menu)，并用单张 `ModelCard` 展示当前高亮项；本组件是详情面板，而不是列表行。
- **查看进行中对话的上下文占用情况**：使用 [Context window](/arc/context-window) 展示系统提示词、历史消息与工具调用的实时 token 预算。
- **对比按席位或套餐计费的订阅方案**：使用 [Plan comparison](/arc/plan-comparison)；`ModelCard` 面向按 token 计费的 API 定价。
- **多模型盲测或完整排行榜**：需要跨多个模型同时投票或排榜时，使用 [Model arena](/arc/model-arena)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题 Token 与 AI 运维控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// 在你的 UIRoot 挂载时：
ArcTheme.Attach(root);
```

为 `ModelCard` 提供主模型 `Model`、对手池 `Rivals` 以及要展示的 `Benchmarks`。所有模型共用同一份 `Rivals` 列表即可——卡片会自动过滤掉主模型本身，因此数值滚动时基准测试行和排名都能保持稳定。当 `AllowEmpty="true"` 且 `Model="null"` 时，卡片保留外框，显示 `"No model selected"`，并将各项指标占位为 `"Not listed"`。

```xml
@using AwA.Arc.Special.Ai

<ModelCard Model="@_selectedModel"
           Rivals="@_catalog"
           Benchmarks="@_benchmarks"
           Currency="USD"
           InputShare="0.75"
           CanSelect="true"
           IsSelected="@(_selectedModel?.Id == _defaultModelId)"
           Note="List prices and vendor-published scores, checked 2026-10-29."
           OnSelect="@(model => SelectDefaultModel(model.Id))" />
```

```csharp
var model = new ModelCardModel
{
    Id = entry.ApiId,
    Name = entry.Name,
    Provider = entry.ProviderName,
    Summary = entry.Summary,
    Modalities = ModelCardModalities.Text | ModelCardModalities.Image | ModelCardModalities.Tools,
    ContextWindow = entry.ContextWindow,
    MaxOutput = entry.MaxOutputTokens,
    KnowledgeCutoff = entry.KnowledgeCutoff,
    Pricing = new ModelCardPricing
    {
        Input = entry.Input,
        Output = entry.Output,
        CachedInput = entry.CachedInput,
    },
    Scores = entry.Scores,
};

var card = new ModelCard
{
    Benchmarks = [new ModelCardBenchmark("gpqa-diamond", "GPQA Diamond", "Science")],
    Rivals = catalog,
    Model = model,
    Note = "List prices and vendor-published scores, checked 2026-10-29.",
    OnSelect = chosen => _defaultModelId = chosen.Id,
    OnViewChanged = view => SavePreference("view", view),
};
```

`ContextWindow` 与 `MaxOutput` 均以 token 数为单位（`1_000_000` 显示为 `1M`）。`KnowledgeCutoff` 支持 ISO 月份（例如 `"2026-03"` 格式化为 `Mar 2026`），其他自定义文本按原样显示。价格按 `Currency` 标注每百万 token 费用；缺失字段显示 `"Not listed"`。如果数据仍为占位值，请开启 `IsSample`，基准说明末尾会附加 `"Sample scores"`，Compare 脚注也会提示当前价格与分数为示例数据。

### 结构

1. **头部**：36 × 36 着色圆角方块内放置模型的 `Mark`（未提供时显示首字母徽标）、交叉淡化的模型名称与提供方，以及 `Details` / `Compare` 视图切换器。
2. **简介**：一句话介绍，固定预留两行高度（窄卡片下为三行）并截断超出部分，防止切换时布局跳动。
3. **模态标签**：全部七项能力（`Text`、`Image`、`PDF`、`Audio`、`Video`、`Tools`、`Reasoning`）；不支持的项采用 `[3,3]` 虚线描边与弱化前景色。
4. **规格**：上下文窗口（带 4 px 容量条与滚动页数估算，`1M` token ≈ `1,500` 页）、最大输出与知识截止时间。
5. **价格**：输入、输出与缓存输入每百万 token 价格块（仅当模型池中至少有一个模型定义了缓存价格时显示缓存单元格）。
6. **费用估算**：9 档几何刻度的月度用量滑块（`1M` 到 `1B` token），按 `InputShare`（默认 `0.75` 输入 / `0.25` 输出）实时滚动计算估算月费。
7. **基准测试**：基准切换标签、说明文案、主模型及前两名对手的弹簧进度条，以及带排名与榜首差距的两行读数。
8. **页脚**：等宽字体的 API 模型 ID、1.5 秒 Copy → Check 形变复制按钮，以及在 `CanSelect="true"` 时显示的 `Use model` 选择按钮。

### 并排对比模式

将 `View` 设为 `ModelCardView.Compare` 或点击 Compare，卡片会以 100 ms 淡出 / 160 ms 淡入交叉淡化切换到与对手池中任意模型的并排对比表，胜出指标以绿色对勾和加粗字重标出，并附带格式化领先幅度（`+25%`、`2.5x`、`−20%`、`+2.3`、`+3 mo`）、36 × 4 px 迷你基准条与胜场统计。

<Demo name="Side-by-side Compare mode" />

### 加载骨架屏、错误与空状态

四个面板（`Details`、`Compare`、`Loading`、`Error`）叠放在同一个单元格中，因此卡片在任何状态下尺寸保持一致。`IsLoading` 在完整动效下以 1.6 秒周期在 `0.5` 到 `1.0` 不透明度之间脉动骨架条并禁用视图切换；`ErrorText` 显示 Danger 警示图标与可选的 Retry 按钮（`CanRetry`）；设置 `AllowEmpty="true"` 且 `Model="null"` 时保留卡片框架，显示 `"No model selected"` 与 `"Not listed"` 占位符。

<Demo name="Loading skeleton, Error & Empty states" />

### 事件与本地化

可通过 `OnViewChanged`、`OnCompareWithChanged`、`OnBenchmarkChanged`、`OnMonthlyTokensChanged`、`OnIdCopied`、`OnSelect` 与 `OnRetry` 持久化偏好或上报埋点。替换 `Labels` 为自定义的 `ModelCardLabels` 实例即可本地化所有可见文本与格式化函数（如 `Rank`、`Estimate`、`Pages` 及屏幕阅读器播报）。

### 组合属性与设计 Token

`ModelCard` 支持 AwAUI 通用的 `Class` 与 `Rest` 组合钩子，其保留式绘制层消费以下主题 Token：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-success` 与 `--arc-surface`。

## 动效

`ModelCard` 基于保留式 `DrawingSurface` 图层构建，由单个 `UIClock` 循环驱动，实现零逐帧 DOM 重建，并遵循 `ArcThemeManager.MotionLevel`（或实例级 `MotionLevelOverride`）：

| 变化 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| Details / Compare / Loading / Error 面板切换 | 旧面板 100 ms 淡出，新面板 160 ms 淡入 | 立即切换 | 立即切换 |
| 价格、上限、月费、页数、分数 | 等宽数字平滑滚动到新值 | 立即切换 | 立即切换 |
| 名称、提供方、简介、截止时间、读数 | 原位交叉淡化（100 ms 淡出 / 160 ms 淡入） | 立即切换 | 立即切换 |
| 基准测试条与上下文容量条 | 0.24 秒临界阻尼弹簧（无回弹），首次展示间隔 40 ms 错峰生长 | 立即切换 | 立即切换 |
| 悬停或聚焦基准测试行 | 当前行着色，其余行淡化至 `0.5` 不透明度，两行读数交叉淡化（160 ms） | 立即切换 | 立即切换 |
| 加载骨架屏 | 1.6 秒余弦脉动（`0.5` 到 `1.0`） | 静止骨架屏 | 静止骨架屏 |

## 无障碍与键盘

- **卡片与单元格命名**：卡片以当前模型名称命名；每个规格与价格单元格都连同标签一起朗读；对比表中较优的指标除了对勾外还会向屏幕阅读器播报 `"better"`，从不只依赖颜色区分。
- **礼貌状态播报**：`aria-live="polite"` 区域会播报视图切换、对手切换、基准切换以及 `"Loading model details"`；Copy 按钮通过 `aria-pressed` 与状态反馈播报 `"Copied"`。
- **模态标签与基准行**：模态标签同时读出 `Supported` 或 `Not supported` 并以实线/虚线区分；基准测试行本身为可聚焦按钮，其无障碍名称包含完整分数、排名与榜首差距读数。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 依次经过 Details/Compare 切换器、用量滑块、基准测试标签、基准测试行（聚焦即更新读数）、Compare 视图中的对手标签、Copy model ID 与 Use model。 |
| `ArrowLeft` / `ArrowRight` | 在 9 个几何刻度档位（`1M`–`1B`）之间调整月度 token 用量，或在基准/对手标签间移动。 |
| `ArrowUp` / `ArrowDown` | 调整月度用量滑块或在可聚焦的基准测试行之间移动。 |
| `Home` / `End` | 将月度用量滑块跳至 `1M` 或 `1B` token。 |
| `Enter` / `Space` | 切换 Details/Compare、选中基准或对手、复制模型 API ID、选定模型或在错误状态下重试。 |

## 响应式与性能说明

- **响应式**：卡片最大填满至 `640 px` 并按自身宽度重排——低于 `480 px` 时规格与价格转为“标签 + 数值”行，估算费用移到滑块下方；低于 `420 px` 时简介预留三行；低于 `360 px` 时基准测试条折行到名称下方；宽度达到 `520 px` 及以上时对比表展示独立标签列、领先幅度与 36 × 4 px 迷你条。
- **性能**：基于保留式 `DrawingSurface` 引擎实现，动画过程零 DOM 重建，弹簧与交叉淡化稳定后零空闲定时器。

## API 参考

`ModelCard` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowEmpty` | `bool` | `false` | 为 `true` 且 `Model` 为 `null` 时渲染 `"No model selected"` 空状态卡片，而非默认示例模型。 |
| `Benchmark` | `string?` | `first scored` | 当前在 Details 柱状图中展示的基准测试 ID。 |
| `CanRetry` | `bool` | `false` | 在错误状态中显示 Retry 重试按钮。 |
| `CanSelect` | `bool` | `true` | 在页脚显示选择模型操作按钮（默认 `true`）。 |
| `CompareWith` | `string?` | `first rival` | Compare 视图中当前选中的对手模型 ID。 |
| `Currency` | `string` | `"USD"` | 用于格式化价格与月度费用估算的 ISO 4217 货币代码。 |
| `ErrorText` | `string?` | `null` | 非空时用错误消息替换卡片主体。 |
| `InputShare` | `double` | `0.75` | 月度用量中按输入单价计费的比例（其余按输出单价计费）。 |
| `IsLoading` | `bool` | `false` | 显示脉动加载骨架屏并禁用视图切换。 |
| `IsSample` | `bool` | `false` | 在基准说明与对比脚注中标记当前价格和分数为示例数据。 |
| `IsSelected` | `bool` | `false` | 页脚选择按钮的已选中状态。 |
| `Labels` | `ModelCardLabels` | `Default` | 包含所有可见文案与格式化函数的本地化配置表。 |
| `Model` | `ModelCardModel?` | `ClaudeSonnet4 (sample)` | 卡片展示的主模型规格；`null` 且 `AllowEmpty=true` 时显示空状态。 |
| `MonthlyTokens` | `long` | `100_000_000` | 费用估算器的月度 token 用量，自动吸附到 9 个几何刻度档位（`1M`..`1B`）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `Note` | `string?` | `null` | 对比表下方的可选脚注；`null` 且 `IsSample=true` 时显示示例数据脚注。 |
| `SelectLabel` | `string?` | `null` | 自定义选择按钮文案；`null` 时使用 `Labels.UseModel`。 |
| `View` | `ModelCardView` | `Details` | 当前激活面板视图：`Details` 或 `Compare`。 |
| `Benchmarks` | `IReadOnlyList<ModelCardBenchmark>?` | `DefaultBenchmarks` | 在切换器与 Compare 表中提供的有序基准测试列表。 |
| `Rivals` | `IReadOnlyList<ModelCardModel>?` | `DefaultRivals` | 用于基准测试行和 Compare 模式的对手模型池；主模型会自动被过滤。 |
| `OnBenchmarkChanged` | `Action<string>?` | `null` | 切换当前基准测试时触发。 |
| `OnCompareWithChanged` | `Action<string>?` | `null` | 切换当前对比对手模型时触发。 |
| `OnIdCopied` | `Action<string>?` | `null` | 复制模型 API ID 时触发。 |
| `OnMonthlyTokensChanged` | `Action<long>?` | `null` | 通过滑块改变月度 token 用量时触发。 |
| `OnReady` | `Action<ModelCard>?` | `null` | 组件挂载后回调，返回当前实例以便命令式控制或测试。 |
| `OnRetry` | `Action?` | `null` | 用户在错误状态下点击 Retry 时触发。 |
| `OnSelect` | `Action<ModelCardModel>?` | `null` | 用户点击选择模型按钮时触发。 |
| `OnViewChanged` | `Action<ModelCardView>?` | `null` | 在 `Details` 与 `Compare` 之间切换时触发。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整物理弹簧、数字滚动与交叉淡化过渡。 |
| `Reduced` | `1` | 减弱动效：短时淡入淡出，禁用位移弹簧与骨架屏脉动。 |
| `Off` | `2` | 关闭动效：所有状态、视图与数值切换立即到位。 |

### `ModelCardBenchmark` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 基准测试标识符，对应 `ModelCardModel.Scores` 的键。 |
| `Name` | `string` | `—` | 显示在说明与对比表行中的完整基准名称。 |
| `ShortName` | `string?` | `—` | 用于 Details 基准切换标签的简短名称。 |
| `Description` | `string?` | `—` | 解释该基准测试评估内容的说明文字。 |
| `Max` | `double` | `—` | 基准分数的满刻度上限（例如 `100`）。 |
| `Unit` | `string` | `—` | 分数后拼接的单位后缀（例如 `"%"`）。 |

### `ModelCardLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `NoModel` | `string` | `—` | `AllowEmpty` 为 `true` 且 `Model` 为 `null` 时头部显示的标题。 |
| `Details` | `string` | `—` | Details 视图标签页文案。 |
| `Compare` | `string` | `—` | 头部 Compare 开关/标签文案。 |
| `Text` | `string` | `—` | Text 模态标签文案。 |
| `Image` | `string` | `—` | Image 模态标签文案。 |
| `Pdf` | `string` | `—` | PDF 模态标签文案。 |
| `Audio` | `string` | `—` | Audio 模态标签文案。 |
| `Video` | `string` | `—` | Video 模态标签文案。 |
| `Tools` | `string` | `—` | Tools 模态标签文案。 |
| `Reasoning` | `string` | `—` | Reasoning 模态标签文案。 |
| `Supported` | `string` | `—` | 屏幕阅读器为已支持模态追加的后缀。 |
| `NotSupported` | `string` | `—` | 屏幕阅读器为不支持模态追加的后缀。 |
| `ContextWindow` | `string` | `—` | 上下文窗口规格卡片标题。 |
| `MaxOutput` | `string` | `—` | 最大输出规格卡片标题。 |
| `KnowledgeCutoff` | `string` | `—` | 知识截止时间规格卡片标题。 |
| `Pages` | `string` | `—` | 上下文窗口下方页数估算的单位后缀（`"≈ 1,500 pages"`）。 |
| `PricesHeading` | `string` | `—` | 每百万 token 价格区的标题。 |
| `Input` | `string` | `—` | 输入 token 价格格子的标签。 |
| `Output` | `string` | `—` | 输出 token 价格格子的标签。 |
| `CachedInput` | `string` | `—` | 缓存输入 token 价格格子的标签。 |

### `ModelCardModalities` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 未声明任何能力或输入模态。 |
| `Text` | `1` | 支持文本输入与输出。 |
| `Image` | `2` | 支持图像输入理解。 |
| `Pdf` | `4` | 支持 PDF 文档输入理解。 |
| `Audio` | `8` | 支持音频输入理解。 |
| `Video` | `16` | 支持视频输入理解。 |
| `Tools` | `32` | 支持工具（函数）调用。 |
| `Reasoning` | `64` | 支持扩展推理能力。 |

### `ModelCardModel` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | API 模型标识符，显示在页脚并由 Copy model ID 复制。 |
| `Name` | `string` | `—` | 人类可读的模型显示名称。 |
| `Provider` | `string?` | `—` | 模型提供方或厂商名称。 |
| `Mark` | `SvgDocument?` | `—` | 可选的 24 × 24 描边 SVG 标志；为 `null` 时在着色方块内显示名称首字母。 |
| `MarkColor` | `Color?` | `—` | 可选标志颜色与方块底色；为 `null` 时使用主题强调色。 |
| `Summary` | `string?` | `—` | 一句话简介（预留两行；窄卡片下为三行）。 |
| `Modalities` | `ModelCardModalities` | `—` | 模型支持的能力与输入模态位标志。 |
| `ContextWindow` | `long?` | `—` | 以 token 计的上下文窗口大小（`1_000_000` 显示为 `1M`）。 |
| `MaxOutput` | `long?` | `—` | 单次响应可生成的最大 token 数。 |
| `KnowledgeCutoff` | `string?` | `—` | 训练数据截止月份（`"2026-03"` 格式化为 `"Mar 2026"`）或按原样显示的文本。 |
| `Pricing` | `ModelCardPricing?` | `—` | 每百万 token 的价格配置。 |
| `Scores` | `IReadOnlyDictionary<string, double>?` | `—` | 以 `ModelCardBenchmark.Id` 为键的基准测试分数字典。 |

### `ModelCardPricing` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Input` | `double` | `—` | 按 `Currency` 计的每百万输入 token 价格。 |
| `Output` | `double` | `—` | 按 `Currency` 计的每百万输出 token 价格。 |
| `CachedInput` | `double?` | `—` | 可选的每百万缓存输入 token 价格；为 `null` 时省略缓存价格。 |

### `ModelCardView` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Details` | `0` | 展示简介、模态、规格、价格、月度费用估算与基准测试。 |
| `Compare` | `1` | 展示与单个选定对手模型的并排对比表。 |

## 相关组件

- [Context window](/arc/context-window)：可视化当前会话系统提示、输入与历史 token 占用预算。
- [Model picker](/arc/model-picker)：用于在多个候选模型之间快速选择的紧凑选择器。
- [Model arena](/arc/model-arena)：并排对比多个竞争模型输出质量与评分的竞技场。
- [Agent status](/arc/agent-status)：紧凑的实时智能体运行状态胶囊。
- [Copy button](/arc/copy-button)：带成功确认反馈的一键复制按钮。

## 源码

- `src/AwA.Arc.Special.Ai.Ops/Ai/ModelCard.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
