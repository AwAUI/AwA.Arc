---
title: "文档抽取"
summary: "左右对照的文档结构化抽取审阅工作台：左侧原文片段与右侧可编辑表单双向联动高亮，支持置信度标注、待复核筛选、逐项确认以及实时更新的 JsonViewer 输出页签。"
---

<Demo name="Document extraction" />

## 何时使用

`DocumentExtraction` 将非结构化文档抽取转化为透明可审阅的人机协同界面。左侧展示原文关键片段（如 `invoice-0418.pdf`），右侧提供 `Typed form` 与 `JSON output` 双页签检查器；点击任意片段或字段即可双向联动高亮，对低于 `85%` 置信度的字段以警告态标记复核，并实时同步输出到 `JsonViewer`。

- **发票、收据与合同入库**：对照原文行片段核对供应商名称、发票号、到期日、小计、税额与应付总额。
- **按置信度聚焦人工复核**：开启 **Needs review** 胶囊仅筛出低于 `85%` 且未确认的字段，支持逐个 **Verify** 或顶部一键 **Accept all**。
- **所见即所得的类型化 JSON 校验**：在 `Typed form` 中修改任意输入框的值后，切换至 `JSON output` 即可在 `JsonViewer` 中看到转义后的最新 JSON 结果。

## 何时不用

- **针对文档进行自由问答或润色改写**：请使用 [AI 侧边面板](/arc/ai-side-panel) 或 [AI 对话](/arc/ai-chat)。
- **在段落内直接逐词修改文案**：请使用 [AI 内联编辑](/arc/ai-inline-edit)。
- **仅需展示只读 JSON 数据而无需原文对照**：请直接使用 [JSON 查看器](/arc/json-viewer)。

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

<div class="mx-auto max-w-5xl">
    <DocumentExtraction Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var extraction = new DocumentExtraction
{
    Class = "max-w-5xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("DocumentExtraction");
```

## 结构与状态

### 内置交互流程与状态

- **顶部栏**：显示文档扫描图标、`"Document extraction"` 标题、副标题以及主按钮 **Accept all (`N`)**；全部低置信度字段验证完毕后禁用并显示 **"All verified"**。
- **源文档面板（左侧 `lg:col-span-2`）**：展示 `invoice-0418.pdf` 抽取出的原文片段列表，当前激活字段以强调边框高亮，未确认的低置信度片段保持警告高亮。
- **审阅与输出面板（右侧 `lg:col-span-2`）**：顶部包含 `Typed form` / `JSON output` 切换页签与 **Needs review** 计数筛选胶囊：
  - **`Typed form`**：逐项展示字段标签、置信度徽标（`Verified · 99%` 或 `Review · 71%`）、**Verify** 确认按钮以及可实时编辑的 `Input`。
  - **`JSON output`**：内嵌 `JsonViewer`（`InitialExpandDepth = 2`），实时渲染各字段最新值构成的 JSON 文本。

### 组合与外壳属性

`DocumentExtraction` 使用 `BlockParts.Shell("arc-block-document-extraction", Class, Rest, ...)` 包裹：`Class` 合并工具类至根容器，`Rest` 透传未匹配属性。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-subtle`, `--arc-foreground`, `--arc-shadow-resting`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning-subtle`

## 动效

- 原文片段按钮与右侧字段卡片通过 `transition-colors` 平滑切换选中高亮；**Needs review** 胶囊应用 `.arc-block-pill`（`150ms`）。
- 响应 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 退化为短淡入淡出并取消位移，**Off** 立即更新无动画。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），播报单个字段确认（`"Verified Due date."`）与全部确认（`"Verified all extracted fields."`）。
- **非纯色置信度标示**：每个字段均通过明确文字（`Verified · 99%`、`Review · 71%`）与带状态圆点的 `Badge` 传达复核需求。
- **键盘导航**：`Tab` 依次流经 **Accept all**、原文片段 `<button type="button">`、页签触发器、**Needs review** 开关（`aria-pressed`）以及各字段的 **Verify** 按钮与 `Input`。

## 响应式

- 主体使用 `grid-cols-1 lg:grid-cols-2` 布局：在 `1024px`（`lg`）以下自动变为上下堆叠（源文档在上、表单与 JSON 在下），桌面宽屏下恢复左右分栏。
- 顶部栏与右侧页签工具栏均采用 `flex-wrap`，在窄宽度下自动换行。

## API 参考

`DocumentExtraction` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [AI 侧边面板](/arc/ai-side-panel)：适合针对多段文档进行问答与文本改写的双栏界面。
- [JSON 查看器](/arc/json-viewer)：`JSON output` 页签内嵌的可展开结构化 JSON 检查组件。
- [AI 回答](/arc/ai-answer)：当输出为带引用的文章而非结构化字段时使用。
- [表单](/arc/form)：无需左侧原文对照的常规结构化表单布局。
- [文件上传](/arc/file-upload)：用于抽取流程前置步骤的文档上传组件。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/DocumentExtraction.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
