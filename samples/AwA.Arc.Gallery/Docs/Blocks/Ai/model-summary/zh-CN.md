---
title: "模型摘要"
summary: "紧凑的模型规格摘要卡片，展示所选 AI 模型的输入/输出词元单价、上下文窗口容量、能力描述以及随推理强度缩放的预估首字延迟。"
---

<Demo name="Model summary" />

## 何时使用

`ModelSummary` 用一张紧凑卡片呈现模型选择背后的关键规格数据，将提供方标识、推理强度徽章、模型简介以及包含输入单价、输出单价、上下文容量和预估首字延迟（TTFT）的四格指标面板组合在一起。

- **放在模型选择器旁提供决策依据**：与 [模型菜单](/arc/model-menu) 并排展示（即 [模型选择器](/arc/model-picker) 的内置布局），切换模型或 `AiModelEffort` 时价格与延迟立即联动更新。
- **提升费用与上下文透明度**：在发起长上下文或高开销任务前，清晰展示每百万词元价格（`$X.XX/1M`）与上下文窗口大小（`200K tok`、`1M tok`）。
- **随推理强度动态估算延迟**：传入当前 `Effort`（`Low`、`Medium`、`High`）即可按倍率动态计算预估 TTFT（`Low` 为 `0.72x`、`Medium` 为 `1.0x`、`High` 为 `1.55x`）。
- **独立挂载规格面板**：既可直接传入 `Model` 描述对象，也可传入 `ModelId` 并从自定义 `Models` 或 `AiModelCatalog.DefaultModels` 中自动解析。

## 何时不用

- **需要用户交互切换模型与推理强度**：请使用 [模型选择器](/arc/model-picker) 或 [模型菜单](/arc/model-menu)，`ModelSummary` 本身是只读展示卡片。
- **仅在工具栏展示当前模型名称的紧凑触发器**：请使用 [模型胶囊](/arc/model-pill)。
- **并排盲测两个模型的真实回答质量**：请使用 [模型竞技场](/arc/model-arena)。
- **按月估算多工作负载下的总词元成本**：请使用 [LLM 成本计算器](/arc/llm-cost-calculator)。

## 用法

安装 `AwAUI.Arc.Blocks.Ai`，并在应用启动时注册 Arc 主题令牌与 AI 区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<ModelSummary ModelId="@_modelId.Value"
              Effort="@_effort.Value"
              Class="max-w-lg" />
```

### 命令式 C# 用法

```csharp
var summary = new ModelSummary
{
    Models = customCatalog,
    ModelId = "claude-opus-4.5",
    Effort = AiModelEffort.High,
    Class = "max-w-lg",
};
```

## 结构与状态

### 卡片结构

1. **模型标识行**：展示 `10px`（`size-2.5`）提供方色点（`ProviderDotClass`）、模型全称 `model.Name`（`text-sm font-semibold`）、提供方名称 `model.Provider`（`text-xs text-muted`），以及右侧的推理强度 `Badge`（`BadgeVariant.Default`）。
2. **推理强度徽章**：当 `model.SupportsEffort` 为 `true` 时显示 `"Effort: Low"`、`"Effort: Medium"` 或 `"Effort: High"`；为 `false`（如 `Llama 4 Maverick`）时显示 `"Fixed effort"`。
3. **能力描述段落**：以 `text-xs text-secondary leading-relaxed` 渲染 `model.Description`。
4. **四格指标网格（`grid-cols-2 sm:grid-cols-4`）**：使用等宽数字（`tabular-nums`）与 `AiModelCatalog` 格式化方法展示：
   - `Input`：`AiModelCatalog.FormatPricePerMillion(model.InputPricePerMillion)`（如 `"$3.00/1M"`）。
   - `Output`：`AiModelCatalog.FormatPricePerMillion(model.OutputPricePerMillion)`（如 `"$15.00/1M"`）。
   - `Context`：`AiModelCatalog.FormatTokens(model.ContextTokens) + " tok"`（如 `"200K tok"` 或 `"1M tok"`）。
   - `Est. TTFT`：按 `Effort` 倍率估算的首字延迟（`(int)(model.LatencyMs * factor) + " ms"`）。

### 模型解析逻辑

`ModelSummary` 按 `Model ?? AiModelCatalog.FindOrDefault(Models, ModelId)` 解析模型；若两者均未提供或未命中，则回退到 `Models` 首项或 `AiModelCatalog.DefaultModels[0]`。

### 组合与通用属性

`ModelSummary` 通过 `BlockParts.Style`（`data-slot="arc-block-model-summary"`）应用卡片表面样式（`rounded-panel border border-border bg-surface-raised p-4`）。`Class` 用于合并额外的 Tailwind/Arc 工具类，`Rest` 将未匹配属性透传至根元素。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-background`、`--arc-border`、`--arc-border-subtle`、`--arc-foreground`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- `ModelSummary` 为只读信息卡片，切换 `Effort` 或 `Model` 时就地刷新文本与数值，不产生额外位移或布局抖动。
- 在 Light 与 Dark 主题下保持一致的 `ArcThemeManager.MotionLevel` 与视觉对比度规范。

## 无障碍与键盘

- 所有文本均基于高对比度 OKLCH 前景、次要与弱化色令牌渲染，在亮暗主题下均具备良好可读性。
- 四个指标格采用 `tabular-nums` 等宽数字，保证价格、词元数量与毫秒值在多列折叠或数值刷新时保持对齐。
- 组件本身不含交互焦点停靠点；若需键盘选择模型，请与 [模型胶囊](/arc/model-pill) 或 [模型菜单](/arc/model-menu) 组合使用，独立使用时可通过 `Rest` 传入 `aria-label`（如 `aria-label="已选模型规格摘要"`）。

## API 参考

`ModelSummary` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Effort` | `AiModelEffort` | `AiModelEffort.Medium` | 当前推理强度档位，决定强度徽章文案及 TTFT 估算倍率（Low `0.72x`、Medium `1.0x`、High `1.55x`）。 |
| `Model` | `AiModelDescriptor?` | `null` | 直接传入的模型描述对象；设置时优先于 `ModelId` 查找。 |
| `ModelId` | `string?` | `null` | 当 `Model` 为 `null` 时用于在 `Models`（或默认目录）中匹配模型的 ID。 |
| `Models` | `IReadOnlyList<AiModelDescriptor>?` | `null` | 按 `ModelId` 查找时使用的可选自定义模型目录。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 配套类型

### `AiModelDescriptor`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 与 `ModelId` 匹配查找的模型唯一标识符。 |
| `Name` | `string` | `—` | 展示在摘要卡片顶部的模型完整名称。 |
| `ShortName` | `string` | `—` | 供 `ModelPill` 等触发器使用的模型简称。 |
| `Provider` | `string` | `—` | 展示在模型名称旁的提供方名称。 |
| `ProviderDotClass` | `string` | `—` | 左侧 `10px` 提供方色点的 Tailwind 背景色类。 |
| `Blurb` | `string` | `—` | 菜单列表使用的单行简介。 |
| `Description` | `string` | `—` | 展示在指标网格上方的详细能力描述。 |
| `ContextTokens` | `long` | `—` | 展示在 `Context` 指标格中的上下文窗口上限。 |
| `MaxOutputTokens` | `long` | `—` | 模型支持的最大输出词元数。 |
| `InputPricePerMillion` | `decimal` | `—` | 展示在 `Input` 指标格中的每百万输入词元单价。 |
| `OutputPricePerMillion` | `decimal` | `—` | 展示在 `Output` 指标格中的每百万输出词元单价。 |
| `LatencyMs` | `int` | `—` | 基准首字延迟（毫秒），会在 `Est. TTFT` 格中按 `Effort` 倍率缩放。 |
| `Featured` | `bool` | `false` | 是否列入菜单精选区。 |
| `Tag` | `string?` | `null` | 可选简短标签元数据。 |
| `SupportsEffort` | `bool` | `true` | 控制顶部徽章显示 `"Effort: <档位>"` 还是 `"Fixed effort"`。 |
| `DefaultEffort` | `AiModelEffort` | `AiModelEffort.Medium` | 模型的默认推理强度。 |

### `AiModelEffort`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Low` | `0` | 将基准 `LatencyMs` 乘以 `0.72`，对应低延迟快速响应。 |
| `Medium` | `1` | 采用 `1.0x` 基准 `LatencyMs`，对应日常均衡推理。 |
| `High` | `2` | 将基准 `LatencyMs` 乘以 `1.55`，反映深度推理下的首字延迟。 |

## 相关组件

- [模型选择器](/arc/model-picker)：组合 `ModelPill`、`ModelMenu` 与 `ModelSummary` 的完整选择区块。
- [模型菜单](/arc/model-menu)：用于选择模型与推理强度的结构化菜单。
- [模型胶囊](/arc/model-pill)：展示当前激活模型与推理强度的紧凑触发器。
- [LLM 成本计算器](/arc/llm-cost-calculator)：跨模型与业务规模的词元用量和费用估算器。
- [模型竞技场](/arc/model-arena)：带真实 TTFT、速率与费用统计的双模型盲测对比台。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ModelSummary.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
