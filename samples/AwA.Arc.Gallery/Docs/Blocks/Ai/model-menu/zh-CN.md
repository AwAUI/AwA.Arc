---
title: "模型菜单"
summary: "结构化的模型与推理强度选择菜单，包含精选推荐列表、推理强度切换条以及可折叠的按提供方分组模型目录。"
---

<Demo name="Model menu" />

## 何时使用

`ModelMenu` 渲染用于选择 AI 模型及其推理强度的浮动菜单面板。顶部呈现带有简短说明的精选模型；当当前模型支持推理强度调节时展示档位切换条；底部则按提供方折叠其余模型目录。

- **弹窗或下拉式模型选择**：可与 [模型胶囊](/arc/model-pill) 和 `Popover` 搭配，放在对话顶部栏、输入框工具栏或智能体配置面板中。
- **受控或开箱即用的模型目录**：可将 `Models`、`SelectedModelId` 与 `Effort` 绑定到外部应用状态，也可省略 `Models` 直接使用内置的 `AiModelCatalog.DefaultModels`。
- **精选推荐与长尾目录分层**：为常用主力模型设置 `Featured = true` 突出展示，其余模型（如 `GPT-5 Mini`、`Gemini 2.5 Flash`、`Llama 4 Maverick`）在“更多模型”下按 `Provider` 自动分组。
- **随模型能力自动显隐的推理强度**：仅当当前选中模型的 `SupportsEffort == true` 时显示“Reasoning effort”切换条（`Low`、`Medium`、`High`），固定强度模型则自动隐藏。

## 何时不用

- **需要自带胶囊触发器与费用摘要卡片的一体化选择器**：请使用 [模型选择器](/arc/model-picker)，它直接组合了 [模型胶囊](/arc/model-pill)、`ModelMenu` 与 [模型摘要](/arc/model-summary)。
- **仅在工具栏占位并由点击展开菜单的紧凑触发器**：请单独使用 [模型胶囊](/arc/model-pill)。
- **模型数量庞大、需要按关键字实时搜索过滤**：请使用 [组合框](/arc/combobox) 自行筛选列表。
- **普通选项列表或命令菜单**：请使用 [选择器](/arc/select) 或 [下拉菜单](/arc/dropdown-menu)。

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

<ModelMenu SelectedModelId="@_modelId.Value"
           Effort="@_effort.Value"
           OnSelectModel="m => _modelId.Value = m.Id"
           OnEffortChanged="e => _effort.Value = e" />
```

### 命令式 C# 用法

```csharp
var menu = new ModelMenu
{
    Models = AiModelCatalog.DefaultModels,
    SelectedModelId = "claude-sonnet-4.5",
    Effort = AiModelEffort.Medium,
    OnSelectModel = model => UpdateModel(model),
    OnEffortChanged = effort => UpdateEffort(effort),
};
```

## 结构与状态

### 菜单分区

1. **精选模型（Featured models）**：展示所有 `Featured == true` 的模型，标题旁显示精选数量（`"{count} curated"`）。每行包含提供方色点（`ProviderDotClass`）、模型 `Name`、可选 `Tag` 徽章、`Blurb` 简介，以及右侧的选中对勾（`ArcIcons.Check`）或上下文长度（`AiModelCatalog.FormatTokens(m.ContextTokens)`）。
2. **推理强度（Reasoning effort）**：仅在当前模型 `SupportsEffort == true` 时显示，提供 `Low`、`Medium`、`High` 三个等宽切换按钮并设置 `aria-pressed`。
3. **更多模型（More models）**：当目录中存在非精选模型时显示。顶部折叠开关（`"More models (N)"` 配 `ChevronUp` / `ChevronDown`）可展开或收起按 `Provider` 分组的紧凑行，展示圆点、截断名称、`Tag` 或上下文大小以及选中图标。

### 受控与非受控模式

- **受控模式**：传入 `SelectedModelId` 与 `Effort`，并通过 `OnSelectModel` / `OnEffortChanged` 同步更新父级状态（例如在 [模型选择器](/arc/model-picker) 中）。
- **非受控模式**：省略 `SelectedModelId` 与 `Effort` 时，组件内部自动维护 `_selectedId`（默认 `AiModelCatalog.DefaultModels[0].Id`）、`_effort`（默认 `AiModelEffort.Medium`）与 `_showAllProviders`（默认 `true`），同时仍触发相应回调。

### 组合与通用属性

`ModelMenu` 通过 `BlockParts.Style`（`data-slot="arc-block-model-menu"`）应用悬浮面板样式（`max-w-sm rounded-surface border border-border bg-surface-raised p-3.5 shadow-floating`）。`Class` 可覆盖宽度或边距（如在网格中传入 `"max-w-none"`），`Rest` 将未匹配属性透传至根元素。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-shadow-floating`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 精选模型行应用 `.arc-ai-card` 类，在边框与背景切换时以 `160ms`（`--ease-arc-standard`）平滑过渡；强度按钮与分组行使用 `transition-colors` 响应悬停与选中。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 退化为 `120ms` 透明度过渡，**Off** 立即禁用所有过渡。

## 无障碍与键盘

- 所有模型行、推理强度按钮与“更多模型”折叠按钮均渲染为语义化的 `<button type="button">`，具备 `focus-visible:ring-2 focus-visible:ring-focus-ring` 键盘焦点环。
- 推理强度按钮设置 `aria-pressed="true"` / `"false"`，向屏幕阅读器准确传达当前激活的推理档位。
- 选中状态同时通过边框对比度与显式的 `ArcIcons.Check` 图标（`aria-hidden="true"`）标识，不依赖纯色区分。

## API 参考

`ModelMenu` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Effort` | `AiModelEffort?` | `null` | 受控推理强度档位；为 `null` 时回退到组件内部状态（`AiModelEffort.Medium`）。 |
| `SelectedModelId` | `string?` | `null` | 受控选中模型 ID；为 `null` 时回退到内部选中状态（默认目录首项）。 |
| `Models` | `IReadOnlyList<AiModelDescriptor>?` | `null` | 要渲染的模型目录；为 `null` 或空列表时回退到 `AiModelCatalog.DefaultModels`。 |
| `OnEffortChanged` | `Action<AiModelEffort>?` | `null` | 用户点击推理强度按钮（`Low`、`Medium` 或 `High`）时触发。 |
| `OnSelectModel` | `Action<AiModelDescriptor>?` | `null` | 用户点击精选列表或分组列表中的任意模型行时触发。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 配套类型

### `AiModelDescriptor`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于匹配 `SelectedModelId` 的稳定唯一标识符。 |
| `Name` | `string` | `—` | 在精选行与分组列表中展示的完整模型名称。 |
| `ShortName` | `string` | `—` | 在 `ModelPill` 等紧凑触发器中展示的简称。 |
| `Provider` | `string` | `—` | 提供方名称，用于在“更多模型”下进行分组。 |
| `ProviderDotClass` | `string` | `—` | 应用于提供方指示圆点的 Tailwind 背景色类（如 `"bg-warning"`）。 |
| `Blurb` | `string` | `—` | 展示在精选模型名称下方的单行能力简介。 |
| `Description` | `string` | `—` | 展示在 `ModelSummary` 中的详细模型说明。 |
| `ContextTokens` | `long` | `—` | 最大上下文窗口词元数（通过 `AiModelCatalog.FormatTokens` 格式化）。 |
| `MaxOutputTokens` | `long` | `—` | 模型支持的最大输出词元上限。 |
| `InputPricePerMillion` | `decimal` | `—` | 每百万输入词元的美元单价。 |
| `OutputPricePerMillion` | `decimal` | `—` | 每百万输出词元的美元单价。 |
| `LatencyMs` | `int` | `—` | 在 `Medium` 推理强度下的基准首字延迟估算（毫秒）。 |
| `Featured` | `bool` | `false` | 为 `true` 时将模型置于顶部“精选模型”分组中。 |
| `Tag` | `string?` | `null` | 可选的简短标签（如 `"Recommended"`、`"Fast"`、`"1M ctx"`），以徽章或尾注显示。 |
| `SupportsEffort` | `bool` | `true` | 控制该模型激活时是否展示“推理强度”调节行。 |
| `DefaultEffort` | `AiModelEffort` | `AiModelEffort.Medium` | 切换到不支持调节强度的模型时回退采用的默认档位。 |

### `AiModelEffort`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Low` | `0` | 低推理强度：响应最快、成本最低，适合分流与轻量任务。 |
| `Medium` | `1` | 中等推理强度：兼顾速度与质量的默认档位，适合日常编码与工具调用。 |
| `High` | `2` | 高推理强度：深度思考档位，适合复杂架构、重构与长链路研究。 |

## 相关组件

- [模型选择器](/arc/model-picker)：组合 `ModelPill`、`ModelMenu` 与 `ModelSummary` 的完整选择区块。
- [模型胶囊](/arc/model-pill)：展示当前模型与推理强度的紧凑触发胶囊。
- [模型摘要](/arc/model-summary)：展示所选模型单价、上下文窗口与首字延迟估算的摘要卡片。
- [AI 输入框](/arc/ai-composer)：集成模型切换、工具开关与附件上传的提示词输入区。
- [AI 对话](/arc/ai-chat)：顶部带模型切换按钮的流式多轮对话界面。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ModelMenu.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
