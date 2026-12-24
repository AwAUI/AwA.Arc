---
title: "更新日志"
summary: "支持按分类筛选、关键词搜索、就地展开要点并按月份分组浏览的产品发布说明。"
---

<Demo name="Changelog feed" />

## 何时使用

`ChangelogFeed` 按月份分组呈现结构化的产品发布日志。访客可以通过变更类别胶囊（`All`、`Feature`、`Improvement`、`Fix`）筛选条目，使用内置 `SearchField` 搜索版本号、标题或摘要，并就地展开任意版本卡片查看带对勾图标的更新要点。

- **产品发布说明页面**：按月归类版本记录，并用语义徽章清晰区分新功能、性能优化与缺陷修复。
- **开发者平台更新日志**：支持用户直接搜索版本号（如 `v2.7.4`）或特定模块关键词。
- **应用内“最新动态”弹窗或面板**：默认展开重点最新版本，同时保持历史版本列表紧凑易读。

## 何时不用

- **无版本号、无搜索需求的一般时间事件流**：请使用 [Timeline](/arc/timeline)。
- **包含作者、摘要和长篇正文的博客文章列表**：请使用 [Blog grid](/arc/blog-grid)。
- **无时间属性的问答或可折叠条目**：请使用 [FAQ section](/arc/faq-section) 或 [Accordion](/arc/accordion)。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册 Arc 主题令牌与营销区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<ChangelogFeed Class="max-w-4xl" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var feed = new ChangelogFeed
{
    Entries =
    [
        new(
            Id: "v3-1",
            Version: "v3.1.0",
            Month: "November 2026",
            Date: "Nov 08",
            Category: "Feature",
            Title: "Live workspace collaboration & cursor presence",
            Summary: "See teammate selections and inline review comments in real time.",
            Highlights:
            [
                "Sub-50ms presence sync over WebSockets",
                "Keyboard shortcut to jump to active collaborators",
            ]),
        new(
            Id: "v3-0-2",
            Version: "v3.0.2",
            Month: "October 2026",
            Date: "Oct 29",
            Category: "Fix",
            Title: "Preserve scroll offset when collapsing release cards",
            Summary: "Eliminates unexpected layout jumps on long changelog pages.",
            Highlights:
            [
                "Locks container anchor height during detail toggles",
            ]),
    ],
};
```

### 结构与状态

1. **顶部标题栏**：展示闪光图标、`"Changelog"` 标题、副标题以及反映当前匹配总数的描边徽章（`"{count} releases"`）。
2. **筛选与搜索工具栏**：左侧为四个类别胶囊按钮（`All`、`Feature`、`Improvement`、`Fix`），右侧为 `SearchField`（`"Filter releases..."`），支持对 `Title`、`Summary` 和 `Version` 进行不区分大小写的即时过滤。
3. **月份分组轨道**：按条目中的 `Month` 出现顺序生成月份标题（附日历图标），下方以带左侧细边框的时间线容器（`border-l border-border-subtle`）组织当月版本卡片。
4. **版本卡片与展开详情**：每张卡片展示语义分类徽章（`Feature` 用 `Accent`，`Improvement` 用 `Success`，`Fix` 用 `Warning`）、等宽 `Version`、`Date`、`Title`、`Summary` 及 `"Details"` / `"Hide"` 切换按钮；展开后以 `ArcIcons.Check` 列表展示 `Highlights`（默认初始展开 `"v2-8"`）。
5. **空状态提示**：当筛选条件与搜索词无匹配结果时，显示虚线框空状态 `"No release notes matched your filter."`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`

## 动效

- 展开或收起更新要点、切换分类胶囊以及在 `SearchField` 中输入都会触发响应式重建，并继承 `Badge`、`SearchField` 与按钮对 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）的支持。
- 在 **Reduced** 模式下交互过渡简化为短时透明度渐变；在 **Off** 模式下所有变更立即生效。

## 无障碍与键盘

- **显式类别文本与状态标签**：类别不仅通过色彩区分，还附带清晰的文字徽章（`Feature`、`Improvement`、`Fix`）；展开按钮文案在 `"Details"` 与 `"Hide"` 之间随状态同步切换。
- **实时结果计数**：在 `SearchField` 输入过滤词时，顶部 `"N releases"` 徽章会同步更新剩余数量。
- **键盘导航**：使用 `Tab` / `Shift+Tab` 可依次遍历分类筛选胶囊、搜索输入框及每条日志的 `"Details"` / `"Hide"` 按钮，按 `Enter` 或 `Space` 切换筛选或展开详情。

## API 参考

`ChangelogFeed` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Entries` | `IReadOnlyList<ChangelogEntry>?` | `null` | 按 `Month` 分组渲染的发布日志列表；为 `null` 或空时使用内置 5 条示例记录。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `ChangelogEntry`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 条目唯一标识符，用于追踪详情面板的展开状态。 |
| `Version` | `string` | `—` | 等宽字体显示的版本号标签（如 `"v2.8.0"`），支持搜索匹配。 |
| `Month` | `string` | `—` | 月份分组标题（如 `"October 2026"`），用于归类相邻的发布条目。 |
| `Date` | `string` | `—` | 显示在版本号旁的简短发布日期文本（如 `"Oct 19"`）。 |
| `Category` | `string` | `—` | 变更类别（`"Feature"`、`"Improvement"` 或 `"Fix"`），对应顶部分类筛选与徽章配色。 |
| `Title` | `string` | `—` | 卡片主标题，参与关键词搜索匹配。 |
| `Summary` | `string` | `—` | 标题下方的版本概要说明，参与关键词搜索匹配。 |
| `Highlights` | `IReadOnlyList<string>` | `—` | 点击 `"Details"` 展开后以对勾图标逐条展示的更新亮点列表。 |

## 相关组件

- [Timeline](/arc/timeline)：适合无版本号、无搜索栏的轻量事件时间线。
- [Blog grid](/arc/blog-grid)：带精选主推卡片、分类筛选、分页和阅读器的博客索引。
- [FAQ section](/arc/faq-section)：支持多种布局切换和实时搜索高亮的常见问题区块。
- [Accordion](/arc/accordion)：适合无日期属性的可折叠内容列表。
- [Contact section](/arc/contact-section)：带表单校验、支持渠道与全球办公室营业时间的联系区块。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/ChangelogFeed.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
