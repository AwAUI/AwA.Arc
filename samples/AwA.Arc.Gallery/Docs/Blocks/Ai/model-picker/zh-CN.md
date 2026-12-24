---
title: "模型选择器"
summary: "组合模型胶囊、模型菜单与模型摘要的完整选择区块，支持推理强度调节并实时查看单价、上下文窗口与首字延迟估算。"
---

<Demo name="Model picker" />

## 何时使用

`ModelPicker` 让用户决定由哪个模型作答以及采用多高的推理强度，将紧凑的触发胶囊、结构化选择菜单与成本/延迟摘要卡片组合在一个区块中。它适合放在 AI 工作区设置页、智能体配置面板等需要同时权衡效果与成本的位置。

- **AI 功能配置页面**：为客服助手、文档摘要或代码工具设置默认模型，并排查看每百万词元输入/输出价格、上下文容量与预估首字延迟（TTFT）。
- **精选推荐搭配分组目录**：顶部突出展示精选模型（`Claude Sonnet 4.5`、`Claude Opus 4.5`、`GPT-5.2`、`Gemini 2.5 Pro`），其余模型按提供方归类在“更多模型”下。
- **与模型能力联动的推理强度控制**：调节 `AiModelEffort`（`Low`、`Medium`、`High`），并在切换到 `SupportsEffort = false` 的模型（如 `Llama 4 Maverick`）时自动回退至其 `DefaultEffort`。
- **接入自定义模型清单**：通过 `Models` 传入自定义 `IReadOnlyList<AiModelDescriptor>`，并通过 `OnSelectionChanged` 持久化用户的最新选择。

## 何时不用

- **只需在标题栏或输入框旁放置一个不占空间的触发胶囊**：请直接使用 [模型胶囊](/arc/model-pill)，按需搭配 [弹出层](/arc/popover) 与 [模型菜单](/arc/model-menu)。
- **需要盲测对比两个模型的回答质量**：请使用 [模型竞技场](/arc/model-arena)。
- **包含数十上百个条目且需要文本搜索的下拉选择**：请使用 [组合框](/arc/combobox) 或 [选择器](/arc/select)。
- **与 AI 模型无关的简短固定选项**：请使用 [分段控制器](/arc/segmented-control)。
- **配置温度、停止词等采样参数**：建议将这些参数放在旁边的表单控件中，保持模型选择器职责单一。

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

<ModelPicker Models="@_catalog"
             OnSelectionChanged="(model, effort) => SaveChoice(model.Id, effort)" />
```

### 命令式 C# 用法

```csharp
var picker = new ModelPicker
{
    Models = AiModelCatalog.DefaultModels,
    OnSelectionChanged = (model, effort) =>
    {
        Console.WriteLine($"已选择 {model.Name} ({effort})");
    },
    Class = "max-w-4xl",
};
```

## 结构与状态

### 组合结构

`ModelPicker` 通过 `BlockParts.Shell`（`data-slot="arc-block-model-picker"`）与 `BlockParts.HeaderBar` 构建外框，顶部包含 `ArcIcons.Cpu` 图标、“Model picker”标题、副标题以及展示当前模型 `Provider` 的 `BadgeVariant.Secondary` 徽章：

1. **触发行**：左侧放置绑定当前模型、推理强度与 `_menuOpen` 状态的 [模型胶囊](/arc/model-pill)，右侧显示状态提示语（展开时提示“Choose a model and effort tier below”，收起时提示“Click the pill to change model”）。
2. **展开态双栏网格（`grid-cols-1 lg:grid-cols-2`）**：左侧渲染 [模型菜单](/arc/model-menu)（`Class = "max-w-none"`），右侧并排渲染 [模型摘要](/arc/model-summary)，让用户切换模型或档位时即时看到价格与 TTFT 的变化。
3. **收起态视图**：再次点击胶囊收起菜单后，胶囊下方仍保留 [模型摘要](/arc/model-summary) 供随时查看当前模型参数。

### 选择与强度回退行为

- 在 `ModelMenu` 中点击模型时，更新选中模型 ID；若目标模型 `!m.SupportsEffort`，则自动将内部强度重置为 `m.DefaultEffort`，随后更新无障碍播报并触发 `OnSelectionChanged(model, effort)`。
- 点击推理强度按钮（`Low`、`Medium`、`High`）时更新 `_effort`，同步刷新 `ModelSummary` 中的预估 TTFT（`Low` 乘 `0.72`、`Medium` 乘 `1.0`、`High` 乘 `1.55`），并触发 `OnSelectionChanged(selected, effort)`。

### 组合与通用属性

`Class` 通过 `BlockParts.Cn` 合并到外层 `BlockParts.Shell`，`Rest` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其子组件引用以下设计令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 继承内部 `ModelMenu` 行的 `.arc-ai-card`（`160ms` `--ease-arc-standard`）悬停与选中过渡，以及强度按钮的颜色过渡。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 退化为 `120ms` 透明度过渡，**Off** 立即禁用所有过渡。

## 无障碍与键盘

- **礼貌式实时播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在切换模型或调整推理强度时播报 `"Selected <ModelName>"` 与 `"Reasoning effort set to <Effort>"`。
- **展开与按下语义**：`ModelPill` 暴露 `aria-expanded="true|false"` 表明菜单开合状态，`ModelMenu` 内的强度按钮暴露 `aria-pressed="true|false"`。
- **键盘导航**：`Tab` 可依次遍历胶囊触发器、精选模型按钮、强度按钮与“更多模型”开关，`Enter` 或 `Space` 可激活任意按钮并伴随 `focus-visible:ring-2` 焦点环。

## API 参考

`ModelPicker` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Models` | `IReadOnlyList<AiModelDescriptor>?` | `null` | 传递给内部 `ModelMenu` 与 `ModelSummary` 的模型目录；为 `null` 或空集合时回退至 `AiModelCatalog.DefaultModels`。 |
| `OnSelectionChanged` | `Action<AiModelDescriptor, AiModelEffort>?` | `null` | 用户切换模型或调整推理强度时触发。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 配套类型

### `AiModelDescriptor`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定的模型唯一标识符。 |
| `Name` | `string` | `—` | 展示在 `ModelMenu` 与 `ModelSummary` 中的完整名称。 |
| `ShortName` | `string` | `—` | 展示在 `ModelPill` 中的紧凑简称。 |
| `Provider` | `string` | `—` | 提供方名称，展示于顶部徽章并用于目录分组。 |
| `ProviderDotClass` | `string` | `—` | 提供方指示圆点的 Tailwind 背景色类。 |
| `Blurb` | `string` | `—` | 精选列表中的单行能力简介。 |
| `Description` | `string` | `—` | 摘要卡片中的模型详细描述。 |
| `ContextTokens` | `long` | `—` | 最大上下文窗口大小（单位：词元）。 |
| `MaxOutputTokens` | `long` | `—` | 单次响应支持的最大输出词元数。 |
| `InputPricePerMillion` | `decimal` | `—` | 每百万输入词元的美元单价。 |
| `OutputPricePerMillion` | `decimal` | `—` | 每百万输出词元的美元单价。 |
| `LatencyMs` | `int` | `—` | `Medium` 强度下的基准首字延迟估算（毫秒）。 |
| `Featured` | `bool` | `false` | 设为 `true` 时置于顶部精选区，否则归入“更多模型”。 |
| `Tag` | `string?` | `null` | 可选的简短标签（如 `"Recommended"`、`"Deep"`、`"Fast"`、`"1M ctx"`）。 |
| `SupportsEffort` | `bool` | `true` | 控制该模型是否启用“推理强度”调节行。 |
| `DefaultEffort` | `AiModelEffort` | `AiModelEffort.Medium` | 切换到固定强度模型（`SupportsEffort = false`）时应用的默认档位。 |

### `AiModelEffort`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Low` | `0` | 低推理强度：快速、低开销（估算 TTFT 乘以 `0.72`）。 |
| `Medium` | `1` | 中等推理强度：日常均衡默认档位（估算 TTFT 为 `1.0x` 基准）。 |
| `High` | `2` | 高推理强度：深度思考档位（估算 TTFT 乘以 `1.55`）。 |

## 相关组件

- [模型胶囊](/arc/model-pill)：展示当前模型与推理强度的紧凑独立触发胶囊。
- [模型菜单](/arc/model-menu)：可独立挂载或放入弹出层的精选与分组模型菜单。
- [模型摘要](/arc/model-summary)：展示所选模型价格、上下文窗口与首字延迟的独立摘要卡片。
- [模型竞技场](/arc/model-arena)：面向双模型盲测对比与实时 ELO 排行的竞技场区块。
- [提示词工作室](/arc/prompt-studio)：支持模型选择、变量输入与版本对比的提示词模板编辑器。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ModelPicker.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
