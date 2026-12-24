---
title: "模型胶囊"
summary: "紧凑的按钮胶囊，展示当前 AI 模型的提供方色点、简称、可选推理强度徽章以及展开/收起箭头。"
---

<Demo name="Model pill" />

## 何时使用

`ModelPill` 是用于聊天顶部栏、提示词输入工具栏和 [模型选择器](/arc/model-picker) 的紧凑触发胶囊（高度 `32px`）。它用极小的横向空间展示当前激活的模型与推理强度，并通过 `OnClick` 和 `IsOpen` 联动控制配套的 [模型菜单](/arc/model-menu) 或 [弹出层](/arc/popover)。

- **聊天栏与输入器工具栏**：在不挤压输入框与发送按钮的前提下，清晰展示 `"Sonnet 4.5"`、提供方色点及 `"Medium"` 推理强度徽章。
- **配合自定义弹出菜单使用**：将 `ModelPill` 作为 `Popover` 锚点，与 `ModelMenu` 联动并同步 `IsOpen`（`aria-expanded`）。
- **简洁模式或固定强度模型**：在空间紧凑时设置 `ShowEffort="false"`，或选中 `SupportsEffort = false` 的模型时自动隐藏强度徽章。
- **支持按对象或 ID 绑定**：既可直接传入 `Model`（`AiModelDescriptor`），也可仅传 `ModelId`（及可选 `Models`）交由 `AiModelCatalog` 自动解析。

## 何时不用

- **需要自带菜单与费用摘要的一体化选择器**：请使用 [模型选择器](/arc/model-picker)。
- **需要展示展开后的模型列表与强度切换**：请使用 [模型菜单](/arc/model-menu)。
- **普通表单按钮或常规下拉选择**：请使用 [按钮](/arc/button) 或 [选择器](/arc/select)。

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

<ModelPill ModelId="@_modelId.Value"
           Effort="@_effort.Value"
           IsOpen="@_menuOpen.Value"
           OnClick="() => _menuOpen.Value = !_menuOpen.Value" />
```

### 命令式 C# 用法

```csharp
var pill = new ModelPill
{
    Models = myCatalog,
    ModelId = "gpt-5.2",
    Effort = AiModelEffort.High,
    ShowEffort = true,
    IsOpen = isMenuOpen,
    OnClick = () => ToggleModelMenu(),
};
```

## 结构与状态

### 胶囊结构

1. **提供方圆点**：`8px`（`size-2`）圆形色点，颜色取自 `model.ProviderDotClass`（如 `bg-warning`、`bg-success`、`bg-accent`、`bg-series-3`）。
2. **模型简称**：以 `text-xs font-medium text-foreground truncate` 渲染 `model.ShortName`，在窄容器中自动截断省略。
3. **推理强度徽章**：当 `ShowEffort` 为 `true` 且 `model.SupportsEffort` 为 `true` 时，在圆角浅底徽章内显示 `AiModelCatalog.EffortLabel(Effort)`（`"Low"`、`"Medium"` 或 `"High"`）。
4. **状态箭头**：`IsOpen` 为 `true` 时显示 `ArcIcons.ChevronUp`，为 `false` 时显示 `ArcIcons.ChevronDown`。

### 模型解析与状态

- **解析优先级**：按 `Model ?? AiModelCatalog.FindOrDefault(Models, ModelId)` 解析。若 `Model` 与 `ModelId` 均未提供或未命中，则回退到 `Models` 首项（或 `AiModelCatalog.DefaultModels[0]`）。
- **展开 / 收起态（`IsOpen`）**：同步翻转右侧箭头方向，并更新底层 `<button type="button">` 上的 `aria-expanded="true"` / `"false"`。
- **悬停与焦点态**：悬停时加深边框与背景（`hover:border-border-strong hover:bg-surface-muted`），键盘聚焦时显示 `focus-visible:ring-2 focus-visible:ring-focus-ring`。

### 组合与通用属性

`ModelPill` 通过 `BlockParts.Style`（`data-slot="arc-block-model-pill"`）修饰根 `<button>`。`Class` 用于合并额外的 Tailwind/Arc 工具类，`Rest` 会将未匹配属性（如 `aria-label`、`disabled`、`data-*`）透传至根按钮。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-shadow-resting`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`

## 动效

- 使用轻量悬停边框与底色切换，以及即时翻转的 `IsOpen` 箭头状态，保持工具栏触发器的响应利落。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 与 **Off** 模式下不影响 `aria-expanded` 与点击交互。

## 无障碍与键盘

- 渲染为原生 `<button type="button">`，由 `IsOpen` 自动维护 `aria-expanded="true"` / `"false"`。
- 支持 `Tab` 聚焦（带 `focus-visible:ring-2`）以及 `Enter` / `Space` 激活 `OnClick`。
- 装饰性箭头图标通过 `BlockParts.Glyph` 自动标记 `aria-hidden="true"`；如需补充操作上下文（如“切换 AI 模型”），可通过 `Rest` 传入 `aria-label`。

## API 参考

`ModelPill` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Effort` | `AiModelEffort` | `AiModelEffort.Medium` | 当 `ShowEffort` 与 `model.SupportsEffort` 均为 `true` 时在徽章中显示的推理强度档位。 |
| `IsOpen` | `bool` | `false` | 控制展开/收起箭头方向以及 `aria-expanded` 属性值。 |
| `Model` | `AiModelDescriptor?` | `null` | 直接传入的模型描述对象；设置时优先于 `ModelId` 查找。 |
| `ModelId` | `string?` | `null` | 当 `Model` 为 `null` 时用于在 `Models`（或默认目录）中匹配模型的 ID。 |
| `ShowEffort` | `bool` | `true` | 控制是否在胶囊中显示推理强度徽章。 |
| `Models` | `IReadOnlyList<AiModelDescriptor>?` | `null` | 按 `ModelId` 查找时使用的可选自定义模型目录。 |
| `OnClick` | `Action?` | `null` | 用户点击或键盘激活胶囊按钮时触发的回调。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 配套类型

### `AiModelDescriptor`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 与 `ModelId` 匹配查找的唯一标识符。 |
| `Name` | `string` | `—` | 完整模型名称。 |
| `ShortName` | `string` | `—` | 直接渲染在 `ModelPill` 内的简洁名称。 |
| `Provider` | `string` | `—` | 模型所属提供方名称。 |
| `ProviderDotClass` | `string` | `—` | 左侧 `8px` 提供方色点的 Tailwind 背景色类。 |
| `Blurb` | `string` | `—` | 用于菜单展示的简短能力介绍。 |
| `Description` | `string` | `—` | 用于 `ModelSummary` 的详细描述。 |
| `ContextTokens` | `long` | `—` | 最大上下文窗口词元数。 |
| `MaxOutputTokens` | `long` | `—` | 最大输出词元限制。 |
| `InputPricePerMillion` | `decimal` | `—` | 每百万输入词元的美元单价。 |
| `OutputPricePerMillion` | `decimal` | `—` | 每百万输出词元的美元单价。 |
| `LatencyMs` | `int` | `—` | 基准首字延迟估算（毫秒）。 |
| `Featured` | `bool` | `false` | 是否出现在菜单精选列表中。 |
| `Tag` | `string?` | `null` | 可选的简短标签。 |
| `SupportsEffort` | `bool` | `true` | 控制该模型在 `ModelPill` 中是否显示推理强度徽章。 |
| `DefaultEffort` | `AiModelEffort` | `AiModelEffort.Medium` | 模型的默认推理强度。 |

### `AiModelEffort`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Low` | `0` | 在胶囊内显示 `"Low"` 强度徽章。 |
| `Medium` | `1` | 在胶囊内显示 `"Medium"` 强度徽章。 |
| `High` | `2` | 在胶囊内显示 `"High"` 强度徽章。 |

## 相关组件

- [模型选择器](/arc/model-picker)：组合 `ModelPill`、`ModelMenu` 与 `ModelSummary` 的完整选择区块。
- [模型菜单](/arc/model-menu)：由胶囊触发器展开的精选及分组模型菜单。
- [模型摘要](/arc/model-summary)：展示词元单价、上下文窗口与首字延迟估算的卡片。
- [AI 输入框](/arc/ai-composer)：在输入工具栏中集成模型选择器的提示词输入区。
- [AI 对话](/arc/ai-chat)：在头部提供模型切换触发器的助手对话面板。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ModelPill.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
