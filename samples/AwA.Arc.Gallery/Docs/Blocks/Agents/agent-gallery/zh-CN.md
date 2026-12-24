---
title: "智能体商店"
summary: "可浏览的现成智能体目录：分类筛选胶囊、支持命中词高亮的搜索框、排序切换与响应式卡片网格，点击卡片可在右侧详情面板查看能力清单、所需权限、示例提示词并执行安装或卸载。"
---

<Demo name="Agent gallery" />

## 何时使用

`AgentGallery` 为工作区提供开箱即用的智能体目录与实时详情检查器。用户可以按分类（`All`、`Engineering`、`Operations`、`Revenue`、`Support`）筛选，通过搜索框跨名称、简介和分类检索并高亮命中词，按热度（`Popular`）或评分（`Top rated`）排序，点击任意卡片后即可在右侧面板审查能力清单、所需权限和示例提示词，并一键安装或卸载。

- **团队或工作区智能体市场**：集中浏览工程、运维、营收和客服等现成智能体并管理安装状态。
- **安装前权限透明审查**：在管理员点击安装之前，清晰展示仓库读写、告警频道或 CRM 等权限需求。
- **带命中高亮的快速发现**：借助 `AiBlockParts.HighlightMatches` 在标题与摘要中直观标出搜索关键词。

## 何时不用

- **从头搭建或修改自定义智能体**：请使用 [Agent builder](/arc/agent-builder) 编辑系统指令、切换模型、开关工具并在测试沙盒中调试。
- **单纯挑选基础大模型**：请使用 [Model picker](/arc/model-picker) 或 [Model card](/arc/model-card)。
- **检索知识文档片段**：请使用 [Search results](/arc/search-results) 或 [Knowledge base](/arc/knowledge-base)。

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

<AgentGallery Class="max-w-6xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

new AgentGallery
{
    Class = "max-w-6xl",
}
```

### 结构与响应式布局

- **头部栏**：显示网格图标、`"Agent gallery"` 标题、副标题，以及反映已安装数量的实时徽章（`N installed`）。
- **筛选与排序工具栏**：左侧放置分类胶囊（`All`、`Engineering`、`Operations`、`Revenue`、`Support`），右侧放置 `SearchField`（`Placeholder = "Filter agents..."`）与 `Popular` / `Top rated` 排序胶囊。
- **卡片网格（`lg:col-span-2`）**：在宽屏下展示为两列响应式卡片网格，每张卡片显示分类徽章、`Installed` 徽章或紧凑安装量（`BlockParts.FormatCompact`）、高亮后的名称与简介、星级评分和能力数量。
- **详情检查器（`lg:col-span-1`）**：展示所选智能体的分类、名称、简介、`Install agent` / `Uninstall agent` 按钮、`Capabilities` 能力列表、带锁形图标的 `Required permissions` 权限列表与 `Sample prompts` 示例提示词。窄屏下详情面板自动堆叠到网格下方。

### 设计令牌

本区块与 `AwAUI.Arc.Blocks.Ai` 引用的语义令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-warning-subtle`

## 动效

- 智能体卡片通过 `.arc-ai-card` 在 `160ms var(--ease-arc-standard)` 内平滑过渡悬停和选中时的边框与底色。
- 分类与排序胶囊通过 `.arc-block-pill` 在 `150ms` 内过渡切换态。
- 搜索关键词高亮随输入即时更新。
- 遵循 `ArcThemeManager.MotionLevel`：**Reduced** 模式降级为 `120ms` 透明度过渡并关闭位移动效，**Off** 模式立即生效。

## 无障碍与键盘

- 分类和排序胶囊均带 `type="button"` 与 `aria-pressed`，准确传达当前激活状态。
- 每张智能体卡片都是可聚焦的 `button`（`type="button"`），聚焦时显示 `--arc-focus-ring` 轮廓环。
- 安装或卸载智能体时通过 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）播报结果。
- 装饰性图标标记 `aria-hidden="true"`，已安装状态同时使用绿色圆点与 `"Installed"` 文本，不单靠颜色区分。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次在分类胶囊、搜索框、排序胶囊、智能体卡片与详情面板中的 `Install agent` / `Uninstall agent` 按钮间移动焦点。 |
| `Enter` 或 `Space` | 激活当前聚焦的筛选/排序胶囊、选中卡片加载详情，或执行安装/卸载操作。 |

## API 参考

`AgentGallery` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配的 HTML/UI 属性并透传到渲染的根元素。 |

## 相关组件

- [Agent builder](/arc/agent-builder)：在实时测试沙盒旁配置智能体指令、模型、工具与知识库。
- [Model picker](/arc/model-picker)：按上下文窗口、延迟和价格对比并选择 AI 模型。
- [Integrations](/arc/integrations)：浏览并连接第三方工作区应用集成。
- [Search results](/arc/search-results)：带筛选条件与摘要高亮的通用搜索结果列表。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentGallery.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
