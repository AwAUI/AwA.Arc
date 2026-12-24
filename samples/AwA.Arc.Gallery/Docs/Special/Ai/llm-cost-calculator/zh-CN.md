---
title: "LLM 成本估算器"
summary: "交互式 LLM 工作负载月度成本计算器：通过预设、步进滑块与提示缓存开关动态按最低月费弹簧重排模型对比条形，并实时滚动展示月度总额与缓存节省。"
---

<Demo name="Interactive LLM Cost Estimator" />

## 何时使用

`LlmCostCalculator` 在单个面板内透明估算指定 LLM 工作负载的月度 API 开销。顶部以大号 `240 ms` 滚动里程表数字显示所选模型的月度总费用与缓存节省提示；中部提供工作负载预设胶囊（`Presets`）、支持拖拽与步进微调的滑块（输入 token、输出 token、每日请求数、缓存命中率）以及提示词缓存开关；下方按月费从低到高实时排名对比各模型，数值变化时列表行通过 `0.24 s` 临界阻尼弹簧丝滑移位重排而不触发布局重算。

- **定价页与账单设置页**：让潜在或现有客户代入自身业务请求量与缓存命中率，直观对比不同模型档位的月度成本。
- **技术选型与架构评审**：清晰展示提示长度、输出长度、并发请求量和提示缓存如何改变最具性价比的模型排序。
- **FinOps 与模型迁移评估**：在切换服务商或设定月度预算前，于本地实时模拟多厂商价格曲线。

## 何时不用

- **聊天输入框内的模型切换菜单**：不需要工作负载参数建模时，请使用 [Model picker](/arc/model-picker)。
- **单次对话实时上下文预算占比**：请使用 [Context window](/arc/context-window)。
- **已产生的真实计量账单与历史消耗**：本组件仅在本地估算预期费用；真实调用花费请使用图表或 [Agent timeline](/arc/agent-timeline)。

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

<LlmCostCalculator Title="Estimated monthly cost"
                   Description="List API prices per 1M tokens · 30-day month"
                   Models="@_models"
                   Presets="@_presets"
                   Usage="@_usage"
                   CacheHitRate="0.60"
                   SelectedId="claude-sonnet-4"
                   OnUsageChanged="@HandleUsageChanged"
                   OnSelectedModelChanged="@HandleModelSelected" />
```

### C# 编程式用法

```csharp
@using AwA.Arc.Special.Ai

var calculator = new LlmCostCalculator
{
    Models = priceList
        .Select(p => new LlmModelPrice(p.ApiId, p.Name, p.Provider, p.Input, p.Output, p.CachedInput))
        .ToList(),
    Description = $"List prices per 1M tokens, checked {priceList.CheckedOn:yyyy-MM-dd}",
    Note = "An estimate, not a quote. Calculated on this device, nothing was sent.",
    CacheHitRate = 0.60,
    DaysPerMonth = 30.0,
    OnUsageChanged = usage => Log($"Workload: {usage.InputTokens} in / {usage.OutputTokens} out, {usage.RequestsPerDay}/day"),
    OnSelectedModelChanged = (model, cost) => Log($"Selected {model.Name}: ${cost.Total:N2}/mo"),
};

// 服务端可直接复用完全一致的成本计算逻辑：
LlmCost estimate = LlmCostCalculator.ComputeCost(
    calculator.SelectedModel!,
    new LlmUsage(InputTokens: 16_000, OutputTokens: 500, RequestsPerDay: 5_000, Cached: true),
    cacheHitRate: 0.60);
```

将 `Models` 设为空列表 `[]` 会以等高度渲染空状态（`"No models to compare"`）和虚线占位；保持 `Models` 为 `null` 时加载精选 6 模型目录。将 `Presets` 设为 `[]` 可隐藏预设条，拖动任意滑块偏离当前预设时会自动点亮 **Custom** 指示胶囊。

### 结构组成

1. **顶部总额区**：`Title`、`Description`、`SelectedModel` 的 `240 ms` 滚动月度美元总额、交叉淡化的已选模型副标题（`"{name} · {provider}"`）以及月度提示缓存节省金额。
2. **预设与工作负载控件**：可选分段预设胶囊（`Presets` + 自动 **Custom** 指示）、带 `-`/`+` 步进按钮的滑块（`Input tokens`、`Output tokens`、`Requests / day` 以及 `ShowCacheHitRateSlider` 为 `true` 时的 `CacheHitRate`）与 `Cached input` 开关。
3. **按月费排序的模型列表**：从最便宜起依次展示 `16 px` 模型图标（无 `Mark` 时自动绘制首字母方块）、名称、相对费用条（开启缓存时附带绿色缓存节省虚影段）及滚动月费。支持等高 `IsLoading` 骨架脉冲与 `ErrorText` + `AllowsRetry` 错误恢复。
4. **费用明细与脚注**：4 列（紧凑布局折为 `2 × 2`）成本明细（`Input`、`Cached`、`Output`、`Per request`）及底部的 `Note` 声明。

## 示例

### 自定义模型目录与首字母徽标回退

传入任意 `LlmModelPrice` 价格目录（每百万 token 美元单价，支持可选 `CachedInput` 缓存读取价及 `SvgDocument` `Mark`）。未提供 `Mark` 的模型自动生成带色调的服务商首字母方块，开启 `Usage.Cached` 后对比条中自动叠加浅绿色缓存节省片段。

<Demo name="Custom model catalog & monogram fallback" />

### 紧凑响应式布局（< 520 px）

`LlmCostCalculator` 根据自身容器宽度自适应（上限 `720 px`，可通过 `ContainerWidthOverride` 固定测试）：低于 `600 px`（`Narrow`）时工作负载滑块改为纵向堆叠；低于 `520 px`（`Compact`）时总价折至标题下方、每个模型的对比条独占一行（行高由 `44 px` 增至 `58 px`）、明细表折成 `2 × 2` 网格，且列表费用自 `$100,000` 起自动缩写为紧凑数字（`$420K`、`$4.2M`）以防溢出，同时顶部总额始终保留完整精度。

<Demo name="Compact responsive layout (< 520 px)" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnCacheHitRateChanged`、`OnReady`、`OnRetryRequested`、`OnSelectedModelChanged`、`OnUsageChanged`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

所有保留的 `DrawingSurface` 图层通过单一 `UIClock` 帧循环更新，每帧零 DOM 重建，静止后零空闲计时器：

| 变化 | `Full`（完整） | `Reduced`（减弱） | `Off`（关闭） |
| --- | --- | --- | --- |
| 列表排名重排（`translateY`） | 行位置以 `0.24 s` 临界阻尼弹簧平滑滑向新名次，无布局重排 | 立即跳变 | 立即跳变 |
| 相对费用条形 | 随同一 `0.24 s` 弹簧平滑伸缩 | 立即跳变 | 立即跳变 |
| 滚动美元金额 | 等宽数字在 `240 ms` 内按 ease-out 滚动过渡 | 立即跳变 | 立即跳变 |
| 选中项与列表视图切换 | 副标题与状态层交叉淡化（`100 ms` 出 / `160 ms` 入）；行底色 `160 ms` 渐变 | 短淡化 | 立即切换 |
| 加载骨架 | 占位行在固定高度内平稳呼吸闪烁 | 静止 | 静止 |

## 无障碍与键盘

- 面板作为以 `Title` 命名的区域呈现，模型列表按当前排名顺序向无障碍树暴露为单选列表项，每行完整朗读模型名称、服务商、名次与月度费用。
- 滑块播报真实 token 数与请求数而非内部刻度索引，并设置 `450 ms` 防抖礼貌型实时区域（`aria-live="polite"`），仅在拖动稳定后播报所选模型费用与排名。
- 选中状态同时结合浅色底、强调色竖条与无障碍选中状态；`ErrorText` 将警示图标、错误原因与可选 **Try again** 按钮配对展示。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次经过预设胶囊、各个滑块（含 `-`/`+` 步进按钮）、Cached input 开关、当前选中模型行及错误态 **Try again**。 |
| `ArrowLeft` / `ArrowRight` | 在预设间切换工作负载，或在聚焦滑块上增减一个步进刻度。 |
| `PageUp` / `PageDown` | 在聚焦滑块上按更大步幅调节数值。 |
| `ArrowUp` / `ArrowDown` | 在排序模型列表中按名次上下移动并选中模型。 |
| `Home` / `End` | 在滑块上跳至最小/最大值，或在模型列表中选中最便宜/最贵模型。 |
| `Enter` / `Space` | 激活预设、切换 Cached input、选中模型行或触发 **Try again**。 |

## API 参考

`LlmCostCalculator` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `false` | 错误状态下是否显示 **Try again** 按钮并触发 `OnRetryRequested`。 |
| `CacheHitRate` | `double` | `0.60` | 开启缓存时按 `CachedInput` 单价计费的输入占比（`0..1`）。 |
| `ContainerWidthOverride` | `double?` | `null` | 覆盖响应式宽度，用于测试 Narrow（`< 600 px`）与 Compact（`< 520 px`）布局。 |
| `DaysPerMonth` | `double` | `30.0` | 月度费用计算所使用的每月计费天数。 |
| `Description` | `string` | `"List API prices per 1M tokens · 30-day month"` | 标题下方副标题及价格来源说明。 |
| `ErrorText` | `string?` | `null` | 设置非空文本时在列表区域展示错误状态与可选重试按钮。 |
| `IsLoading` | `bool` | `false` | 在保持列表精确几何尺寸的前提下展示脉冲骨架占位并禁用控件。 |
| `Labels` | `LlmCostCalculatorLabels` | `Default` | 本地化文案与格式化委托配置。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例覆盖 `Full` / `Reduced` / `Off` 动效等级。 |
| `Note` | `string` | `"An estimate, not a quote. Calculated on this device, nothing was sent."` | 面板底部的说明小字。 |
| `SelectedId` | `string?` | `"claude-sonnet-4"` | 顶部总额与明细所选模型 id；未知 id 自动回退至最便宜模型。 |
| `ShowCacheHitRateSlider` | `bool` | `true` | 是否显示可交互的提示缓存命中率百分比滑块。 |
| `Title` | `string` | `"Estimated monthly cost"` | 卡片主标题文本。 |
| `Usage` | `LlmUsage?` | `(4000, 800, 2500, true)` | 工作负载输入/输出 token 数、每日请求量与是否启用缓存。 |
| `Models` | `IReadOnlyList<LlmModelPrice>?` | `Curated 6 models` | 待比较的模型价格列表（每 `1M` token 美元价）；空列表显示空状态。 |
| `Presets` | `IReadOnlyList<LlmUsagePreset>?` | `4 presets` | 工作负载预设胶囊列表；空列表隐藏预设行。 |
| `OnCacheHitRateChanged` | `Action<double>?` | `null` | 缓存命中率滑块数值变化时触发。 |
| `OnReady` | `Action<LlmCostCalculator>?` | `null` | 组件挂载完成时触发，传入组件实例。 |
| `OnRetryRequested` | `Action?` | `null` | 用户在错误状态点击 **Try again** 时触发。 |
| `OnSelectedModelChanged` | `Action<LlmModelPrice, LlmCost>?` | `null` | 用户选择其他模型行时触发，传入模型与计算结果。 |
| `OnUsageChanged` | `Action<LlmUsage>?` | `null` | 任意滑块、预设或缓存开关改变工作负载时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |
| `SelectedCacheSavings` | `double` | `只读` | 当前所选模型每月因提示缓存节省的美元金额。 |
| `SelectedCost` | `LlmCost` | `只读` | 当前所选模型的详细 `LlmCost` 成本拆分。 |
| `SelectedModel` | `LlmModelPrice?` | `只读` | 当前实际选中的 `LlmModelPrice` 实例。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧排名滑动、条形弹簧、滚动里程表数字与交叉淡化。 |
| `Reduced` | `1` | 减弱动效：短交叉淡化，省略排名滑动、数字滚动与骨架脉冲。 |
| `Off` | `2` | 关闭动效：排名、条形、金额与状态切换立即完成。 |

### `LlmCost` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Input` | `double` | `—` | 每月未缓存输入部分的费用（美元）。 |
| `Cached` | `double` | `—` | 每月缓存读取输入部分的费用（美元）。 |
| `Output` | `double` | `—` | 每月输出部分的费用（美元）。 |
| `Total` | `double` | `—` | 每月总费用（`Input + Cached + Output`）。 |
| `PerRequest` | `double` | `—` | 单次请求平均费用（美元）。 |
| `CachedInput` | `double` | `—` | `Cached` 的兼容别名。 |

### `LlmCostCalculatorLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 未显式设置 `Title` 时使用的默认标题。 |
| `Description` | `string` | `—` | 未显式设置 `Description` 时使用的默认副标题。 |
| `Note` | `string` | `—` | 未显式设置 `Note` 时使用的默认底部小字。 |
| `PerMonth` | `string` | `—` | 顶部总金额后的周期单位（`"/mo"`）。 |
| `Workload` | `string` | `—` | 工作负载预设条的无障碍名称。 |
| `Custom` | `string` | `—` | 滑块值与任何预设均不匹配时点亮的指示胶囊文案。 |
| `InputTokens` | `string` | `—` | 每次请求输入 token 滑块标签。 |
| `OutputTokens` | `string` | `—` | 每次请求输出 token 滑块标签。 |
| `RequestsPerDay` | `string` | `—` | 每日请求数滑块标签。 |
| `CacheHitRate` | `string` | `—` | 提示缓存命中率百分比滑块标签。 |
| `Count` | `Func<int, string>` | `—` | 格式化滑块 token 数或请求数显示（如 `"16,000"`）。 |
| `CachedInput` | `string` | `—` | 提示缓存开关标签。 |
| `CacheShare` | `Func<double, string>` | `—` | 开关旁命中率说明格式化回调（如 `"60% at the cache rate"`）。 |
| `CacheSavings` | `Func<string, string>` | `—` | 格式化每月缓存节省金额提示（如 `"Saves $420/mo"`）。 |
| `ModelList` | `string` | `—` | 排序模型对比列表的无障碍名称。 |
| `Row` | `Func<string, string, int, int, string, string>` | `—` | 按模型、服务商、名次、总数与月费生成行无障碍名称。 |
| `Selected` | `Func<string, string, string>` | `—` | 格式化已选模型副标题（`"{name} · {provider}"`）。 |
| `Input` | `string` | `—` | 明细栏未缓存输入费用标签。 |
| `Cached` | `string` | `—` | 明细栏缓存输入费用标签。 |
| `Output` | `string` | `—` | 明细栏输出费用标签。 |

### `LlmModelPrice` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于匹配 `SelectedId` 的稳定模型标识。 |
| `Name` | `string` | `—` | 显示在排行列表与头部副标题中的模型名称。 |
| `Provider` | `string` | `—` | 服务商名称，用于副标题展示与首字母徽标回退。 |
| `Input` | `double` | `—` | 每百万未缓存输入 token 的美元单价。 |
| `Output` | `double` | `—` | 每百万输出 token 的美元单价。 |
| `CachedInput` | `double?` | `—` | 可选每百万缓存读取 token 单价；为 `null` 时按 `Input` 计费。 |
| `Mark` | `SvgDocument?` | `—` | 可选 `16 px` 矢量徽标；为 `null` 时绘制带色调的服务商首字母方块。 |
| `MarkColor` | `Color?` | `—` | `Mark` 的可选着色。 |

### `LlmUsage` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `InputTokens` | `int` | `—` | 平均每次请求的输入 token 数。 |
| `OutputTokens` | `int` | `—` | 平均每次请求的输出 token 数。 |
| `RequestsPerDay` | `int` | `—` | 每日请求总次数。 |
| `Cached` | `bool` | `—` | 是否对该工作负载启用提示词缓存。 |

### `LlmUsagePreset` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 工作负载预设胶囊的稳定标识。 |
| `Label` | `string` | `—` | 分段预设条中展示的简短名称。 |
| `Usage` | `LlmUsage` | `—` | 选中该预设时应用的工作负载参数。 |

## 相关组件

- [Context window](/arc/context-window)：以 200 格矩阵实时展示单次对话的上下文预算。
- [Agent timeline](/arc/agent-timeline)：展示单次智能体运行的耗时、token 与花费轨迹。
- [Slider](/arc/slider)：面板内部用于调节工作负载的步进滑块。
- [Segmented control](/arc/segmented-control)：用于切换工作负载预设的分段控制器。
- [Model picker](/arc/model-picker)：无需费用建模的对话模型选择器。

## 源码

- `src/AwA.Arc.Special.Ai.Ops/Ai/LlmCostCalculator.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
