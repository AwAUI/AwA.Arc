---
title: "AI 搜索栏"
summary: "在传统搜索结果上方展示自然语言综合回答的搜索组件：包含推荐问题胶囊、可联动高亮的编号引用与来源卡片、追问建议以及实时过滤的经典搜索结果列表。"
---

<Demo name="AI search bar" />

## 何时使用

`AiSearchBar` 在传统文档检索之上增加了一层即时 AI 摘要。用户可在 `SearchField` 中输入问题或点击推荐问题胶囊，先阅读带有可点击 `[1]`、`[2]` 引用胶囊的自然语言回答与对应来源卡片，再查看追问推荐或浏览下方同步过滤出的 **Classic results** 列表。

- **帮助中心与内部知识库**：针对常见政策或工程问题直接给出一句话答案，同时把原文文档保留在下方触手可及的位置。
- **工作区与运维手册检索**：根据关键词在顶部高亮展示重试策略、SLA 额度或 AOT 序列化指南，并列出匹配的文档路径与分类徽标。
- **可溯源搜索体验**：点击回答正文中的引用编号或下方任意来源卡片，均可同步聚焦该出处。

## 何时不用

- **连续多轮对话**：需要保留完整上下文线程时，请使用 [AI 对话](/arc/ai-chat)。
- **需要分步推理与代码块的专题解答页**：请使用 [AI 回答](/arc/ai-answer)。
- **无需 AI 摘要的纯关键词筛选或结果列表**：请使用 [搜索框](/arc/search-field)、[展开式搜索](/arc/expanding-search) 或 [搜索结果](/arc/search-results)。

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

<div class="mx-auto max-w-3xl">
    <AiSearchBar Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var searchBar = new AiSearchBar
{
    Class = "max-w-3xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("AiSearchBar");
```

## 结构与状态

### 内置交互流程与状态

- **顶部栏**：显示搜索图标、`"AI search bar"` 标题与副标题。
- **`SearchField` 与推荐问题**：提供带 `"⌘K"` 快捷键提示的搜索框，以及三个高频推荐问题胶囊。
- **AI 概览面板**：根据查询主题（Webhook 重试、签名校验、死信重放、SLA 额度、AOT JSON 封包或基于匹配结果生成的任意自定义查询）动态解析概览首尾句、可点击的 `AiBlockParts.CitationPill` 引用按钮、两列网格来源卡片（与引用高亮同步）以及情境化的追问建议胶囊；点击推荐或追问胶囊时会将高亮引用重置为 `1`。
- **经典结果列表**：按长度不少于 3 的查询词对标题与摘要进行实时过滤（无精确命中时展示全部条目），并通过 `AiBlockParts.HighlightMatches` 在标题与摘要中高亮匹配词。每行均为可点击按钮，展示标题、等宽路径、摘要及分类 `Badge`，选中后会在列表上方展示 `"Viewing: <Title> (<Path>)"` 提示条。

### 组合与外壳属性

`AiSearchBar` 使用 `BlockParts.Shell("arc-block-ai-search-bar", Class, Rest, ...)` 包裹：`Class` 合并工具类至根容器，`Rest` 透传未匹配属性。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## 动效

- 来源卡片使用 `.arc-ai-card`（`160ms` 边框、背景与阴影过渡），引用胶囊使用 `.arc-ai-cite`（`140ms` 颜色与边框过渡），推荐与追问胶囊使用 `.arc-block-pill`（`150ms`）。
- 响应 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 切换为 `120ms` 不透明度过渡，**Off** 立即生效无动画。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在选择推荐问题（`"Searched: ..."`）、追问（`"Asked follow-up: ..."`）及打开经典结果行（`"Opened <Title> (<Path>)."`）时播报通知。
- **按压态与按钮语义**：推荐问题、追问按钮、`AiBlockParts.CitationPill` 以及经典结果行均设置 `type="button"` 与 `aria-pressed="true|false"`；装饰性图标标记 `aria-hidden="true"`。
- **键盘导航**：`Tab` 依次遍历 `SearchField`、推荐胶囊、行内引用编号、来源卡片、追问胶囊与经典结果列表；按 `Enter` 或 `Space` 激活当前聚焦项。

## 响应式

- 来源卡片在低于 `640px` 时单列显示，在 `sm` 及以上断点切换为两列网格（`grid-cols-1 sm:grid-cols-2`）。
- 推荐胶囊、追问胶囊均采用 `flex-wrap` 自动折行，过长来源标题与路径通过 `truncate` 省略。

## API 参考

`AiSearchBar` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [AI 回答](/arc/ai-answer)：包含可折叠推理与代码块的文章式单问题解答页。
- [搜索框](/arc/search-field)：不含 AI 摘要的独立搜索输入原语。
- [展开式搜索](/arc/expanding-search)：工具栏中点击后展开的紧凑型搜索触发器。
- [搜索结果](/arc/search-results)：带筛选栏与结果列表的传统搜索页面区块。
- [AI 对话](/arc/ai-chat)：需要多轮连续追问时的完整聊天面板。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiSearchBar.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
