---
title: "AI 侧边面板"
summary: "分栏式文档阅读与 AI 助手侧边栏：左侧点击段落切换上下文，右侧支持切换改写建议与页面问答标签页，并以词级差异展示建议修改，支持应用、放弃与一键撤销。"
---

<Demo name="AI side panel" />

## 何时使用

`AiSidePanel` 将左侧的多段落文档阅读区与右侧的标签页式 AI 助手（`Proposed edits` 与 `Ask page`）并排呈现。阅读者点击任意段落即可切换提问上下文，查看由 `AiBlockParts.RenderWordDiffInline` 渲染的词级差异改写建议，并在显式点击 **Apply**、**Discard** 或 **Undo** 后实时同步更新文档正文。

- **技术规格与安全政策审阅**：在阅读文档的同时审查 AI 提出的措辞优化建议，先核对逐词增删对比再决定是否应用。
- **基于段落选区的上下文问答**：点击 `Paragraph 1`–`Paragraph 3` 切换当前聚焦段落，在 `Ask page` 标签页中针对该段落提问。
- **可撤销的人机协同编辑**：应用修改后在文档下方与建议卡片内均保留 **Undo** 撤销入口，确保每次改动都可轻松回退。

## 何时不用

- **无需对照文档的独立聊天**：请使用 [AI 对话](/arc/ai-chat)。
- **在单段文本内部逐块审阅改写**：请使用 [AI 内联编辑](/arc/ai-inline-edit)。
- **提示词模板编写与版本对比评测**：请使用 [提示词工作室](/arc/prompt-studio)。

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
    <AiSidePanel Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var sidePanel = new AiSidePanel
{
    Class = "max-w-5xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("AiSidePanel");
```

## 结构与状态

### 内置交互流程与状态

- **顶部栏**：显示右侧面板图标、`"AI side panel"` 标题与副标题。
- **文档阅读区（`lg:col-span-3`）**：展示文章标题（`"Security & Data Residency Overview"`）与三个可点击段落按钮，选中段落显示 `Selected` 徽标，已应用改写的第 2 段显示绿色 `Updated` 徽标并在下方显示带 **Undo** 的提示胶囊。
- **助手侧边栏（`lg:col-span-2`）**：包含两个 `Tabs` 标签页：
  - **`Proposed edits`**：展示 `"Clarify region migration (P2)"` 建议卡片、词级差异对比以及 **Discard** / **Apply** 按钮；应用后切换为 **Undo**，放弃后提供 **Restore suggestion** 恢复入口。
  - **`Ask page`**：展示助手针对所选段落的回答卡片以及支持回车提交的 `Input`（`Placeholder="Ask about Paragraph <N>..."`）与 **Ask** 按钮。

### 组合与外壳属性

`AiSidePanel` 使用 `BlockParts.Shell("arc-block-ai-side-panel", Class, Rest, ...)` 包裹：`Class` 合并工具类至根容器，`Rest` 透传未匹配属性。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-foreground`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## 动效

- 段落卡片应用 `.arc-ai-card` 的 `160ms` 边框、背景与阴影过渡；差异对比同时使用删除线与字重变化标示修改。
- 响应 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 切换为 `120ms` 不透明度淡入淡出并取消位移，**Off** 立即更新无动画。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），播报应用修改、撤销、放弃建议与文档问答结果。
- **语义化控件**：每个段落选择器均为 `<button type="button">`；`Tabs` 遵循标签页无障碍状态属性；装饰性图标均标记 `aria-hidden="true"`。
- **键盘导航**：`Tab` 依次遍历文档段落、撤销胶囊、标签页切换头、**Discard** / **Apply** 按钮及问答输入框；在输入框内按 `Enter` 提交提问。

## 响应式

- 采用 `grid-cols-1 lg:grid-cols-5` 响应式分栏：在 `1024px`（`lg`）以下自动变为上下堆叠（文档在上、侧栏在下），在桌面宽屏下恢复 `3:2` 左右并排布局。

## API 参考

`AiSidePanel` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [AI 内联编辑](/arc/ai-inline-edit)：在单段正文内部直接逐块审阅词级改写差异。
- [AI 对话](/arc/ai-chat)：无需侧边文档对照的纯对话界面。
- [AI 输入框](/arc/ai-composer)：带斜杠令牌、提及与附件管理的独立提示框。
- [提示词工作室](/arc/prompt-studio)：针对提示词模板进行变量测试与版本差异对比。
- [文档抽取](/arc/document-extraction)：左侧原文片段与右侧结构化表单对照的抽取审阅工作台。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiSidePanel.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
