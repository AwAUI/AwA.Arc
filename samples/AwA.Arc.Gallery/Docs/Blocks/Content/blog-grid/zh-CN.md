---
title: "博客网格"
summary: "包含精选头图文章、分类筛选、双栏文章卡片、分页控制以及就地阅读器的博客索引区块。"
---

<Demo name="Blog grid" />

## 何时使用

`BlogGrid` 为产品博客、工程技术专栏和内容中心提供完整的文章索引体验。选择 `"All"` 分类时，组件会将精选文章提升为顶部主推卡片并展示在双栏网格上方；分类筛选胶囊会根据 `Posts` 数据自动提取生成；超过单页容量时自动显示 `Pagination` 分页；点击任意卡片即可在当前区块内直接展开带 `"Back to articles"` 返回按钮的正文阅读器。

- **产品与工程团队博客**：按 `Design`、`Engineering`、`Accessibility`、`Product` 等主题组织文章并突出展示置顶长文。
- **新闻与资源中心**：支持按分类过滤、翻页浏览并就地阅读全文，无需额外页面跳转。
- **文档站或官网的嵌入式内容流**：作为独立区块直接放入营销落地页或开发者门户。

## 何时不用

- **按月份与版本号组织的更新日志**：请使用 [Changelog feed](/arc/changelog-feed)，提供关键词搜索与更新要点折叠列表。
- **需要多列排序或批量管理的内容列表**：请使用 [Table](/arc/table) 或 [Data grid](/arc/data-grid)。
- **需要渲染标题层级、表格与代码块的单篇长文档**：请直接使用 [Markdown](/arc/markdown)。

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

<BlogGrid PageSize="4" Class="max-w-5xl" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var blog = new BlogGrid
{
    PageSize = 4,
    Posts =
    [
        new(
            Id: "v3-launch",
            Title: "Introducing our NativeAOT desktop runtime",
            Excerpt: "Sub-40ms startup and zero-reflection Tailwind sheets across macOS, Windows, and Linux.",
            Category: "Engineering",
            Author: "Devon Brooks",
            Date: "Oct 22, 2026",
            ReadTime: "6 min read",
            Body: "First paragraph of the launch essay.\n\nSecond paragraph explaining the architecture.",
            Featured: true),
        new(
            Id: "token-audit",
            Title: "Designing semantic surface tokens",
            Excerpt: "Mapping background, surface-raised, and border-subtle tokens for effortless dark mode.",
            Category: "Design",
            Author: "Maya Lin",
            Date: "Oct 15, 2026",
            ReadTime: "5 min read",
            Body: "Why elevation tokens outperform fixed gray scales."),
    ],
};
```

### 结构与状态

1. **顶部标题栏**：索引视图下显示书本图标、`"Journal & Engineering Blog"` 标题与副标题；进入阅读器后自动切换为 `"Article reader"`、分类与阅读时长副标题，以及 `"Back to articles"` 返回按钮。
2. **分类筛选与计数栏**：按 `Posts` 中的分类出现顺序生成 `"All"` 及各分类 `PillButton` 胶囊，并实时显示筛选后的文章总数；切换分类会自动将页码重置为 `1`。
3. **精选文章卡片（仅在 `"All"` 下显示）**：优先挑选第一条 `Featured = true` 的文章（否则回退至首篇文章），搭配 `BadgeVariant.Accent` 精选标签、分类徽章、作者 `Avatar` 与 `"Read article"` 提示。
4. **双栏文章网格与分页**：其余文章按 `grid-cols-1 md:grid-cols-2` 排布并依 `PageSize` 切片，当总页数大于 `1` 时在底部居中渲染 `Pagination`。
5. **就地文章阅读器**：点击任意卡片进入 `max-w-3xl` 舒适阅读栏，正文按 `"\n\n"` 自动拆分为多段 `leading-7` 段落文本。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## 动效

- 文章卡片与精选卡片应用 `.arc-mkt-card`，在 `180ms` 内过渡边框与阴影，并通过 `220ms var(--ease-arc-snappy)` 响应状态变化。
- 分类胶囊与 `Pagination` 遵循 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）；在 **Reduced** 模式下 `.arc-mkt-card` 仅保留 `120ms` 透明度过渡，**Off** 模式下完全禁用过渡。

## 无障碍与键盘

- **语义对比度与焦点环**：基于 OKLCH 语义表面令牌在浅色与深色模式下保持高对比度，并在所有筛选胶囊、分页按钮与 `"Back to articles"` 返回按钮上展示清晰的 `:focus-visible` 焦点环。
- **键盘导航**：使用 `Tab` / `Shift+Tab` 可在分类筛选胶囊、分页控件以及阅读器返回按钮间移动焦点，按 `Enter` 或 `Space` 激活当前控件。
- **作者信息呈现**：作者姓名与 `Avatar` 首字母头像并列展示，不单纯依赖图形识别。

## API 参考

`BlogGrid` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Posts` | `IReadOnlyList<BlogPostItem>?` | `null` | 展示在索引中的文章列表；为 `null` 或空时展示内置 7 篇示例文章。 |
| `PageSize` | `int` | `4` | 非精选文章网格每页显示的最大条数（最小限制为 `1`）。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `BlogPostItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 文章唯一标识符，用于追踪就地阅读器当前打开的文章。 |
| `Title` | `string` | `—` | 显示在索引卡片和阅读器顶部的文章标题。 |
| `Excerpt` | `string` | `—` | 显示在索引卡片标题下方的摘要文案。 |
| `Category` | `string` | `—` | 文章分类名称，同时用于卡片徽章和顶部分类筛选胶囊。 |
| `Author` | `string` | `—` | 作者姓名，搭配自动生成的 `Avatar` 展示。 |
| `Date` | `string` | `—` | 格式化的发布日期文本。 |
| `ReadTime` | `string` | `—` | 预计阅读耗时标签（如 `"6 min read"`）。 |
| `Body` | `string` | `—` | 完整文章正文，在阅读器中按双换行符（`"\n\n"`）切分为自然段落。 |
| `Featured` | `bool` | `false` | 为 `true` 且当前处于 `"All"` 筛选时，作为顶部精选主推文章展示。 |

## 相关组件

- [Changelog feed](/arc/changelog-feed)：按月份分组、支持关键词搜索与高亮要点的版本更新日志。
- [Pagination](/arc/pagination)：用于博客网格底部的独立分页导航组件。
- [Markdown](/arc/markdown)：适合渲染含多级标题、表格与代码块的长篇技术文档。
- [FAQ section](/arc/faq-section)：支持手风琴、主题导航与实时搜索的常见问题区块。
- [Team showcase](/arc/team-showcase)：带部门筛选和可展开成员简介的团队展示墙。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/BlogGrid.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
