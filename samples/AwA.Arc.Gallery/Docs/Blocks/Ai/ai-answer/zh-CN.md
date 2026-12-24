---
title: "AI 回答"
summary: "像参考文章一样回答单个问题的页面：包含可折叠推理步骤、可交互来源卡片、与来源双向高亮的编号引用、代码块、有帮助反馈、相关问题与追问框。"
---

<Demo name="AI answer" />

## 何时使用

`AiAnswer` 将单次提问的回答组织成结构化、可核验的文章视图，而非狭小的聊天气泡。它以问题标题和可折叠推理摘要开头，展示编号来源卡片，呈现带行内引用胶囊的分段论点（点击引用可与对应来源卡片双向高亮），内嵌可复制的 `CodeBlock`，并在底部提供点赞/点踩反馈、相关问题推荐与追问输入框。

- **研究与文档问答**：把复杂技术问题转化为有理有据的结构化结论，并列展示可供核对的来源卡片。
- **帮助中心与知识库页面**：为问题提供清晰的标题、分点论据和代码示例，阅读体验贴近权威参考文档。
- **需要核验依据的工程答疑**：点击任意行内引用 `[1]` 或来源卡片，即可同步点亮该来源及其所支持的论断。
- **引导式延伸探索**：通过可点击的相关问题芯片或底部的自定义追问框，直接在当前页面切换下一个问题。

## 何时不用

- **多轮来回对话**：需要保留会话列表、分支和连续上下文时，请使用 [AI 对话](/arc/ai-chat)。
- **仅需提示词输入框**：请使用 [AI 输入框](/arc/ai-composer)。
- **无需来源卡片与引用联动的纯文本渲染**：请使用 [Markdown](/arc/markdown) 或 [富文本查看器](/arc/rich-text-viewer)。
- **在传统搜索结果上方展示摘要**：请使用 [AI 搜索栏](/arc/ai-search-bar)。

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

<div class="mx-auto max-w-4xl">
    <AiAnswer Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var answer = new AiAnswer
{
    Class = "max-w-4xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("AiAnswer");
```

## 结构与状态

### 内置交互流程与状态

- **顶部栏**：显示书本图标、`"AI answer"` 标题、副标题以及动态引用数量徽标（预置专题为 `"3 citations"`，自定义追问为 `"2 citations"`）。
- **问题标题与推理折叠**：大号展示当前问题，其下是整行折叠按钮（带 `aria-expanded="true|false"`，例如 `"Reasoned for 2.4s across 3 verified sources"`），点击展开或收起对应专题的分步推理说明。
- **来源卡片网格**：以 `grid-cols-1 md:grid-cols-3` 响应式网格展示编号来源卡片（编号徽标、标题、域名与摘要），点击卡片切换高亮状态。组件为 Tailwind 编译时构建（`AwAUIJsonContext.cs`）、AOT 自定义主题（`CustomTheme.csproj`）、Minimal API 裁剪（`EnvelopeFilter.cs`）与 `.NET 10`/`.NET 11` 启动延迟（`BenchmarkSummary.txt`）内置了专属来源与代码示例，任意自定义追问则动态生成 2 条来源（`FollowUpNote.cs`）。
- **论点与引用胶囊**：每条论断下方附带 `AiBlockParts.CitationPill` 编号按钮（`[1]`、`[2]`、`[3]`）；激活某引用时，对应的论断容器和来源卡片同步高亮。
- **代码块与操作栏**：内嵌对应专题的 `CodeBlock`、`CopyButton`（`"Copy answer"`）、互斥切换的 **Helpful** / 点踩按钮，以及动态模型署名（`"Sonnet 4.5 · Grounded in N sources"`）。
- **相关问题与追问栏**：提供可点击的相关问题芯片与底部支持回车提交的 `Input` / **Ask** 按钮；切换或提交问题时会自动刷新回答、将引用焦点重置为 `[1]` 并清空既有评价。

### 组合与外壳属性

`AiAnswer` 使用 `BlockParts.Shell("arc-block-ai-answer", Class, Rest, ...)` 包裹：`Class` 合并自定义样式类至根容器，`Rest` 透传未匹配属性。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-shadow-resting`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## 动效

- 来源卡片应用 `.arc-ai-card`（`160ms` 边框、背景与阴影过渡），引用胶囊应用 `.arc-ai-cite`（`140ms` 背景、文字与边框色过渡）。
- 论断行使用 `transition-colors`，在切换引用高亮时平滑过渡边框与底色。
- 遵循 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**），在减弱或关闭动效模式下自动降级或取消过渡。

## 无障碍与键盘

- **实时状态播报**：通过 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）播报反馈状态（`"Marked answer helpful."`、`"Marked answer needs work."`）和问题切换结果。
- **展开与按压状态**：推理折叠按钮标记 `type="button"` 与 `aria-expanded="true|false"`，每个引用胶囊标记 `type="button"` 与 `aria-pressed="true|false"`，辅助技术可清晰识别展开状态与当前高亮的引用来源。
- **键盘导航**：`Tab` 依次移动至推理折叠按钮、来源卡片、引用胶囊、复制与反馈按钮、相关问题芯片及底部追问输入框；在追问框中按 `Enter` 提交提问。

## 响应式

- 来源卡片在窄屏下垂直单列堆叠，达到中等宽度（`md`）后自动切换为三列网格（`grid-cols-1 md:grid-cols-3`）。
- 操作栏启用 `flex-wrap`，确保小屏下复制/评价按钮与模型署名自动换行不重叠。

## API 参考

`AiAnswer` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [AI 对话](/arc/ai-chat)：具备会话切换、模型选择、工具标签与消息操作的多轮对话区块。
- [AI 搜索栏](/arc/ai-search-bar)：在传统搜索结果之上展示带引用的自然语言概览。
- [AI 输入框](/arc/ai-composer)：支持命令令牌、提及、附件、工具开关和模型推理强度选择的提示输入器。
- [研究运行](/arc/research-run)：展示从研究计划、来源采集到带引用报告的多阶段深度研究视图。
- [Markdown](/arc/markdown)：仅需渲染纯 Markdown 而不需要来源卡片和引用联动时使用。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiAnswer.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
