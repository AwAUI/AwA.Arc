---
title: "提示词工作室"
summary: "交互式提示词工程工作台：集成版本与模型选择器、彩色 {{variable}} 变量芯片、已保存测试用例、变量输入框、运行预览与基线版本输出对比。"
---

<Demo name="Prompt studio" />

## 何时使用

`PromptStudio` 将提示词迭代闭环集中到单个结构化工作台中，面向维护 AI 功能的工程师与产品负责人而非终端用户。它把带彩色变量芯片的参数化模板编辑器、已保存测试用例、变量输入字段、版本/模型选择器以及基线对比输出面板整合在一起。

- **AI 功能管理后台与提示词控制台**：在 `v2.4 (Draft)` 与 `v2.3 (Live)` 之间切换版本，维护客服回复、信息抽取或摘要模板。
- **结合真实业务用例试跑模板**：点击预设测试用例胶囊（`Webhook 403`、`Billing credit`、`EU residency`）即可一键填充 `{{customer}}`、`{{issue}}` 与 `{{tone}}`，并点击 **Run** 预览渲染后的词元估算与模型输出。
- **上线前对照基线版本核验**：开启 **Compare v2.3** 开关，在当前草稿输出下方直接并排查看 `v2.3 (Live) baseline` 参照输出。
- **切换模型验证语气与词元开销**：通过顶部模型下拉框切换 `AiModelCatalog.DefaultModels` 中的模型，对比不同模型的输出风格与词元估算（`AiModelCatalog.EstimateTokens`）。

## 何时不用

- **面向终端用户的多轮助手对话**：请使用 [AI 对话](/arc/ai-chat)。
- **两个匿名模型的盲测输出对比**：请使用 [模型竞技场](/arc/model-arena)。
- **面向大批量用例的自动化回归评测**：请使用 [评测套件](/arc/eval-suite)。
- **需要脱离提示词工作流的通用标记文本编辑器**：请使用 [标记文本编辑器](/arc/token-text-editor) 或 [代码编辑器](/arc/code-editor)。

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

<div class="mx-auto w-full max-w-5xl">
    <PromptStudio Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
var studio = new PromptStudio
{
    Class = "mx-auto w-full max-w-5xl",
    Rest = new AttributeDictionary
    {
        ["aria-label"] = "客服回复提示词工作室",
    },
};
```

## 结构与状态

### 工作台布局

`PromptStudio` 通过 `BlockParts.Shell`（`data-slot="arc-block-prompt-studio"`）与 `BlockParts.HeaderBar`（`ArcIcons.SquareCode` 图标徽章、“Prompt studio”标题、副标题及右侧控制区）构建双栏工作台：

1. **顶部控制栏**：依次包含版本 `Select`（`v2.4 (Draft)`、`v2.3 (Live)`）、按 `Provider` 分组的模型 `Select`（数据来自 `AiModelCatalog.DefaultModels`）以及主按钮 **Run**（`ArcIcons.Play`）。
2. **左侧模板与变量编辑区**：
   - **变量芯片行**：从当前模板中实时提取去重后的 `{{variable}}` 占位符（匹配 `[A-Za-z0-9_]+`），默认以 `accent`、`success` 与 `warning` 语义色胶囊展示 `{{customer}}`、`{{issue}}` 与 `{{tone}}`（无变量时显示 `"No variables"`）。
   - **模板 `Textarea`**：4 行可编辑文本框，加载所选版本的模板内容并在编辑时同步更新检测到的变量列表。
   - **已保存测试用例**：通过 `BlockParts.PillButton` 渲染 `Webhook 403`、`Billing credit`、`EU residency`，点击后自动填充 `customer`、`issue` 与 `tone` 变量值。
   - **变量输入网格（`grid-cols-1 sm:grid-cols-3`）**：为模板中检测到的每一个变量动态生成带等宽标签的 `ControlSize.Small` `Input` 输入框。
3. **右侧输出与对比预览区**：
   - **预览头部**：显示“Output preview”、当前选中模型的 `ShortName`，在查看 `v2.4` 时提供默认开启的“Compare v2.3”切换胶囊（`aria-pressed="true|false"`）；切换到 `v2.3` 时则显示 `"Baseline (v2.3)"` 徽章并自动关闭对比。
   - **当前版本输出卡片**：以强调边框（`border-accent/35 bg-surface-raised`）展示 `"{versionId} output"`；点击 **Run** 会将全部检测到的 `{{variable}}` 替换进当前模板文本，并附带 `AiModelCatalog.EstimateTokens` 计算的提示词词元数。
   - **基线对比卡片**：当开启“Compare v2.3”且当前并非 `v2.3` 时，在当前输出下方显示 `v2.3 (Live) baseline` 对照输出。

### 组合与通用属性

`Class` 通过 `BlockParts.Cn` 合并到外层 `BlockParts.Shell`，`Rest` 将未匹配属性透传至根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-subtle`、`--arc-foreground`、`--arc-success`、`--arc-success-subtle`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-text-muted`、`--arc-text-secondary`、`--arc-warning`、`--arc-warning-subtle`

## 动效

- 胶囊按钮、下拉选择与输入控件遵循 Arc 标准交互过渡，切换基线对比卡片显隐时保持清晰稳定的栅格排版。
- 内部所有 `Select`、`Button`、`Input` 与 `Textarea` 均统一遵循 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）。

## 无障碍与键盘

- **礼貌式实时播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在加载测试用例（`"Loaded test case <Name>."`）与运行提示词（`"Executed <VersionId> with <ModelShortName>."`）时播报结果。
- **按压态语义**：测试用例按钮与“Compare v2.3”开关均由 `BlockParts.PillButton` 生成，自带 `type="button"` 与 `aria-pressed="true|false"`。
- **键盘导航**：`Tab` 可按顺序遍历版本 `Select`、模型 `Select`、**Run** 按钮、模板 `Textarea`、测试用例胶囊、变量 `Input` 与对比开关；`Enter` 或 `Space` 可激活按钮与开关。

## API 参考

`PromptStudio` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 相关组件

- [模型竞技场](/arc/model-arena)：同一提示词下的双模型盲测对比与实时 ELO 排行。
- [评测套件](/arc/eval-suite)：包含基线与候选词级差异对比及多用例通过率统计。
- [模型选择器](/arc/model-picker)：选择 AI 模型与推理强度并查看单价和延迟估算。
- [标记文本编辑器](/arc/token-text-editor)：用于自定义变量或提及语法的行内标记文本编辑器。
- [AI 对话](/arc/ai-chat)：面向终端用户的多轮助手对话界面。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/PromptStudio.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
