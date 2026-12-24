---
title: "知识库"
summary: "管理助手可检索的知识文档：支持示例上传、查看 Uploading→Parsing→Embedding→Indexed 分阶段索引进度与分块数、推进阶段/重新索引/删除文档，并在右侧实时检索预览中按查询词高亮匹配段落。"
---

<Demo name="Knowledge base" />

## 何时使用

`KnowledgeBase` 将文档索引管理与检索效果验证集中在一处。头部实时统计已索引文档数与可检索向量分块总数，并提供 `Upload sample doc` 上传按钮。左侧文档列表展示每个文件的摄入阶段（`Uploading`、`Parsing`、`Embedding`、`Indexed`）、进度条、大小、分块数、更新时间，以及 `Advance`、`Re-index` 和删除按钮；右侧 `Retrieval preview` 面板支持实时输入问题过滤已索引段落，显示相关度评分并通过 `AiBlockParts.HighlightMatches` 高亮命中关键词。

- **助手与客服机器人语料管理**：上传手册、SLA 政策与排障文档，跟踪每份文件推进至 `Indexed` 状态。
- **检索命中排查**：在 `Retrieval preview` 搜索框输入真实问题，核验哪些文档片段被召回及其排序分数。
- **文档重新向量化与清理**：对更新的文档触发 `Re-index` 重新解析分块，或移除过期文件。

## 何时不用

- **无需向量分块检索的普通文件上传**：请使用 [File upload](/arc/file-upload) 或 [File dropzone](/arc/file-dropzone)。
- **对话消息中的单次附件**：请使用 [AI composer](/arc/ai-composer) 或 [Attachment panel](/arc/attachment-panel)。
- **面向终端用户的全页搜索体验**：请使用 [Search results](/arc/search-results) 或 [Vector search](/arc/vector-search)。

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

### 声明式 `.awaui`

```xml
@using AwA.Arc.Blocks

<KnowledgeBase Class="max-w-6xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new KnowledgeBase
{
    Class = "max-w-6xl",
}
```

### 结构与索引阶段

- **头部栏**：显示数据库图标、`"Knowledge base"` 标题、实时汇总（`"{readyCount} of {total} documents indexed · {totalChunks} searchable vector chunks"`）以及 `Upload sample doc` 按钮。
- **左侧文档列表（`lg:col-span-3`）**：每张文档卡片显示文件图标、文件名、元信息（大小、分块数、更新时间）、状态徽章（`Uploading` 28%、`Parsing` 56%、`Embedding` 82%、`Indexed` 100%）、对应操作按钮（未完成项显示 `Advance`，已就绪项显示 `Re-index`，以及删除图标按钮），并在索引进行中展示 `ProgressBar`。
- **右侧检索预览（`lg:col-span-2`）**：包含 `SearchField`（`Placeholder = "Test a retrieval query..."`）、命中段落数以及按相关度排序的片段卡片（显示文档名、`Score` 分数徽章与高亮后的摘要内容；无匹配时显示空提示）。

### 设计令牌

本区块与 `AwAUI.Arc.Blocks.Ai` 引用的语义令牌：

`--arc-accent`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-warning`、`--arc-warning-subtle`

## 动效

- 文档在 `Uploading`、`Parsing` 与 `Embedding` 间推进时，进度条通过 `.arc-block-bar` 在 `320ms var(--ease-arc-smooth)` 内平滑过渡宽度。
- 在 `Retrieval preview` 中输入查询词时，匹配高亮与排序列表实时刷新。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 模式降级为 `120ms` 透明度渐变，**Off** 模式立即生效。

## 无障碍与键盘

- 索引阶段不单靠颜色表达：每个徽章均结合语义底色、圆点与明确阶段文本（`Uploading`、`Parsing`、`Embedding`、`Indexed`）。
- 所有按钮（`Upload sample doc`、`Advance`、`Re-index`、删除）与 `SearchField` 均可键盘聚焦，装饰性图标均标记 `aria-hidden="true"`。
- 内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）在新增上传、推进阶段、重新索引和删除文档时播报状态。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `Upload sample doc`、各文档的 `Advance` / `Re-index` 与删除按钮以及 `Retrieval preview` 搜索框之间移动焦点。 |
| `Enter` 或 `Space` | 触发聚焦的上传、阶段推进、重新索引或删除操作。 |

## API 参考

`KnowledgeBase` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配的 HTML/UI 属性并透传到渲染的根元素。 |

## 相关组件

- [Agent builder](/arc/agent-builder)：在智能体配置与测试沙盒旁管理关联知识来源。
- [Vector search](/arc/vector-search)：专注向量检索结果展示的组件。
- [Source cards](/arc/source-cards)：在回答旁呈现引用来源卡片与文档摘录。
- [File upload](/arc/file-upload)：不需要 RAG 分块与检索预览的通用文件上传组件。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/KnowledgeBase.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
