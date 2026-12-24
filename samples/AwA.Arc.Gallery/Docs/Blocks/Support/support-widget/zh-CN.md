---
title: "悬浮客服窗口"
summary: "嵌入页面角落的自助服务与客服悬浮窗：支持一键折叠为启动按钮，内部包含问候语与帮助文档搜索、实时在线对话以及历史工单记录三个标签页。"
---

<Demo name="Support widget" />

## 何时使用

`SupportWidget` 是一个独立的悬浮帮助卡片（`w-88 max-w-full shadow-floating`），可在展开的帮助面板与紧凑的 `"Help & support"` 按钮之间一键切换。面板底部提供三个标签页：**Home**（个性化 `Greeting` 问候语、带关键字高亮过滤的 `SearchField` 帮助文章检索，以及点击后可在内联详情视图中阅读分步指南并一键跳转客服对话的热门文章卡片）、**Messages**（客户与 `"Arc Support"` 团队的实时对话流与输入框）以及 **History**（带状态 `Badge` 的历史工单列表）。

- **SaaS 产品与官网角落入口**：让访客无需离开当前页面即可自助检索指南、发起咨询或回看历史工单。
- **自助分流与快速答疑**：在引导用户发起人工聊天前，优先展示自定义域名、API 密钥轮换与 SAML SSO 等高频文档。
- **可折叠浮动窗口**：结合 `Class` 固定定位（如 `fixed bottom-5 right-5 z-50`）即可直接作为页面右下角常驻帮助入口。

## 何时不用

- **完整的多栏目文档中心页面**：需要浏览数十篇分类文章时请使用 [Help center](/arc/help-center) 或 [Knowledge base](/arc/knowledge-base)。
- **客服坐席工作台**：管理多客户工单队列与坐席分派请使用 [Support conversation](/arc/support-conversation) 或 [Ticket router](/arc/ticket-router)。
- **系统级瞬时通知或公告横幅**：请使用 [Toast](/arc/toast) 或 [Announcement bar](/arc/announcement-bar)。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<SupportWidget Greeting="Hi Maya, how can we help?"
               Class="shadow-floating" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var supportWidget = new SupportWidget
{
    Greeting = "Hi Alex, need help with your workspace?",
    Class = "fixed bottom-5 right-5 z-50",
};
```

### 结构与状态

1. **折叠态启动按钮（`_open = false`）**：在 `inline-flex` 容器内渲染单个主色调 `ArcButton`，带有 `ArcIcons.MessageCircle` 图标与 `"Help & support"` 文案。
2. **展开态顶部栏（`_open = true`）**：采用高对比度反转配色（`bg-foreground text-background`），显示 `AvatarGroup`（`"Arc Support"`、`"Priya Nair"`）、`"Typical reply under 3 min"` 响应承诺与 `ArcIcons.X` 折叠按钮（`type="button"`、`aria-label="Close support widget"`）。
3. **三个标签页视图**：
   - **Home**：展示 `Greeting`、`SearchField`（`"Search help articles..."`，支持按标题与摘要实时过滤、通过 `AppBlockHelpers.HighlightText` 高亮匹配关键词，并在按下 `Enter` 提交时直接打开首个匹配指南；无结果时显示 `"No matching guides found."`）以及热门文章卡片。点击任意文章卡片后会进入内联阅读视图，提供 `"Back to guides"` 返回按钮、分步指南正文以及可直达 **Messages** 标签页的 `"Still need help? Ask support"` 按钮。
   - **Messages**：可滚动对话消息区（`min-h-[190px] max-h-[240px]`），用户消息右对齐呈强调色气泡，客服回复左对齐呈柔化表面色气泡，底部配有支持回车提交（`OnSubmit`）的 `Input` 输入框与 `ArcIcons.Send` 发送按钮（`aria-label="Send message"`）。
   - **History**：在 `"Previous conversations"` 标题下列出历史工单标题、更新时间及 `BadgeVariant.Success` 状态徽章。
4. **底部导航栏**：三等分网格标签栏（`Home`、`Messages`、`History`），每个标签均为带图标与文本的标准按钮（`type="button"`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## 动效

- 启动按钮、文章行卡片与底部标签切换均遵循全局 `ArcThemeManager.MotionLevel`（**Full**、**Reduced** 或 **Off**）。

## 无障碍与键盘

- **键盘导航**：文章卡片、指南详情页操作按钮（`Back to guides`、`Still need help? Ask support`）、底部导航标签（`Home`、`Messages`、`History`）、启动/关闭按钮、`SearchField` 与聊天输入框及发送按钮均支持 `Tab` / `Shift+Tab` 顺序聚焦；在 `SearchField` 按 `Enter` 可直接打开首个匹配指南，在聊天输入框按 `Enter` 可直接发送消息。
- **完备的图标按钮标签**：顶部关闭按钮（`aria-label="Close support widget"`、`type="button"`）与发送按钮（`aria-label="Send message"`）均内置明确的无障碍名称。
- **清晰的文本与对比度**：工单状态（`Resolved`）、响应时效提示及对话发送方（`You`、`Arc Support`）均以明确文字呈现，高对比顶部栏保证在浅色与深色主题下同样清晰易读。

## 响应式

- 展开态面板宽度设为 `w-88 max-w-full`（`352px` 宽，在更窄屏幕下自动收缩贴合视口宽度）；聊天消息列表内部独立滚动（`max-h-[240px] overflow-y-auto`），保证顶部标题栏与底部标签栏始终固定可见。

## API 参考

`SupportWidget` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Greeting` | `string` | `"Hi Maya, how can we help?"` | 显示在 `Home` 标签页顶部的个性化欢迎语。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类（可用于固定角落定位）。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [Help center](/arc/help-center)：包含分类文档与搜索的完整帮助中心页面。
- [Support conversation](/arc/support-conversation)：面向客服人员的多栏工单与对话工作台。
- [Chat thread](/arc/chat-thread)：独立的消息流聊天原语组件。
- [Activity feed](/arc/activity-feed)：按天分组并支持暂停队列的工作区动态流。
- [Feature voting](/arc/feature-voting)：带滚动票数与占比条的轻量功能投票卡片。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Support/SupportWidget.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
