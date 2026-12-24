---
title: "帮助中心工作台"
summary: "集文章编辑工作室、客户帮助站点预览、搜索洞察分析与读者反馈收件箱于一体的帮助中心屏幕：支持按主题与状态筛选、14 天浏览趋势微图、季度审阅追踪以及拖拽/快捷键排序。"
---

<Demo name="Help center" />

## 何时使用

`HelpCenter` 是一个完整的知识库运营与客户帮助中心工作台（默认内置 Fernway 6 大彩色分类与 21 篇完整帮助文章）。它将 **Articles**（文章工作室）、**Help site**（客户帮助站实时预览）、**Search insights**（搜索分析）与 **Feedback**（读者反馈收件箱）四大视图整合在一起，并配有一块 60fps `DrawingSurface` 画布，以弹簧动画呈现各状态文章占比条与当前选中文章的 14 天浏览趋势折线微图，同时支持内联草稿编写、发布/取消发布撤销以及季度审阅追踪。

- **客户知识库建设与内容运营**：在同一界面完成文章撰写、修改、`Alt+ArrowUp/Down` 或拖拽调整展示顺序、季度审阅标记以及 `Public` / `Customers` 可见性配置，并随时切到帮助站视角预览客户真实阅读体验。
- **搜索效果与内容缺口分析**：追踪高频搜索词点击率与零结果漏搜词（如 `dark mode`、`zapier`、`audit log`），结合 14 天浏览量微图与点赞率定位需要补写或优化的文章。
- **读者反馈闭环处理**：按 `open` / `resolved` / `all` 筛选读者留言，一键定位关联文章并记录回复或标记解决（`OnFeedback`、`OnArticleChange`）。

## 何时不用

- **开发者 SDK 与 REST API 参考门户**：需要版本号切换、HTTP 方法标签与多语言代码标签页时，请改用 [Docs site](/arc/docs-site)。
- **嵌入页面角落的轻量客服浮窗**：无需整页后台时请使用 [Support widget](/arc/support-widget)。
- **仅展示单篇 Markdown 文档**：不需要集合管理与统计面板时，直接使用 [Markdown](/arc/markdown) 即可。

## 用法

安装 `AwAUI.Arc.Blocks.Screens`，并在应用启动时注册 Arc 主题令牌与 Support 屏幕控件样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensSupportControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<HelpCenter Brand="Fernway"
            Heading="How can we help?"
            DefaultPage="articles"
            DefaultArticleId="sso" />
```

### C# 示例

```csharp
using System;
using AwA.Arc.Blocks;

var helpCenter = new HelpCenter
{
    Brand = "Fernway",
    Heading = "How can we help?",
    SiteUrl = "https://help.fernway.app/articles",
    DefaultPage = "articles",
    OnArticleOpen = article => Console.WriteLine($"Opened: {article.Title}"),
    OnFeedback = (articleId, helpful, comment) =>
        Console.WriteLine($"Feedback for {articleId}: helpful={helpful} ({comment})"),
};
```

### 结构与状态

1. **工作区侧边栏**：切换 `Articles`、`Help site`、`Search insights`、`Feedback`（含未解决数量徽章）与 6 个分类集合，并在底部展示季度审阅进度与一键进入待审队列的 `StartQuarterlyReview` 入口。
2. **文章工作室与统计 `DrawingSurface`**：支持按状态（`All`、`Published`、`Draft`、`Review`）、`OnlyUnreviewed`、`OnlyMine`、关键字检索和 4 种排序（`Site order`、`Last updated`、`Most viewed`、`Least helpful`）筛选列表；画布实时渲染状态与审阅健康分布条，以及当前文章可悬停查看每日数据的 14 天浏览趋势微图。
3. **内联编辑器与元信息面板**：支持创建与编辑草稿、发布或撤回（附带可撤销 Toast）、修改分类/可见性/审阅日期、复制文章链接以及在 `Site order` 模式下重排文章顺序。
4. **客户帮助站预览（`Help site`）**：内置带权重打分的关键字搜索（`SearchArticles`）、推荐搜索词胶囊、主题集合浏览、面包屑导航、编号操作步骤、相关文章与“是否有帮助”反馈卡片。
5. **搜索洞察与反馈收件箱**：在 `7d`/`30d`/`90d` 维度查看热门搜索与零结果查询，并在反馈列表中直接跳转到对应文章。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 切换文章或筛选状态时，统计画布 `DrawingSurface` 中的状态占比条（`_animFractions`）与 14 天浏览微图曲线（`_animSpark`）在 60fps 弹簧驱动下平滑过渡，收敛后自动停止帧调度。
- 遵循 `ArcThemeManager.MotionLevel`（或组件 `MotionLevel`）：**Full** 播放弹簧动画，**Reduced** 退化为无空间位移的温和过渡，**Off** 立即到位。

## 无障碍与键盘

- **角色与实时播报**：当前导航项使用 `aria-current`，筛选/切换胶囊使用 `aria-pressed`，禁用控件设置 `aria-disabled`；切页、选文章、排序、新建草稿与提交反馈均通过 `role="status"`、`aria-live="polite"` 播报。
- **非纯色标识**：发布状态（`Published`、`Draft`、`Review`）、可见范围（`Public`、`Customers`）与点赞率均配合明确的文字标签或百分比数字，不依赖单一颜色传达语义。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `/` | 自动切回 `Articles` 视图（若不在）并聚焦文章搜索框。 |
| `N` | 创建一篇新的可编辑草稿文章并打开编辑界面。 |
| `ArrowUp` / `ArrowDown` | 在 `Articles` 视图中上下切换选中的文章。 |
| `Alt+ArrowUp` / `Alt+ArrowDown` | 在按 `Site order` 排序时，上下调整选中文章在所属分类中的顺序。 |
| `Escape` | 依次关闭工作区菜单与窄屏抽屉、关闭撤销提示条，或清空当前搜索关键字。 |

## API 参考

`HelpCenter` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Help center"` | 主标题及工作区根标签。 |
| `Brand` | `string` | `"Fernway"` | 显示在侧边栏与帮助站预览页中的品牌名称。 |
| `Heading` | `string` | `"How can we help?"` | 客户帮助站首页的主标题文案。 |
| `SiteUrl` | `string` | `"https://help.fernway.app/articles"` | 复制文章分享链接时使用的基础 URL。 |
| `DefaultPage` | `string` | `"articles"` | 初始视图（`"articles"`、`"site"`、`"insights"`、`"feedback"` 或 `"col:<id>"`）。 |
| `DefaultArticleId` | `string?` | `null` | 初始挂载时选中的文章 ID（为 `null` 时默认 `"sso"`）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的局部动效强度覆盖。 |
| `OnReady` | `Action<HelpCenter>?` | `null` | 组件挂载完成后触发一次，用于编程控制或测试检查。 |
| `OnArticleOpen` | `Action<HelpCenterArticle>?` | `null` | 切换选中文章时触发。 |
| `OnArticleChange` | `Action<HelpCenterArticle>?` | `null` | 编辑正文、状态或元数据导致文章变更时触发。 |
| `OnReorder` | `Action<string, IReadOnlyList<string>>?` | `null` | 文章重排后触发（`(categoryId, orderedArticleIds)`）。 |
| `OnFeedback` | `Action<string, bool, string?>?` | `null` | 读者提交是否有帮助反馈时触发（`(articleId, helpful, comment)`）。 |
| `OnContact` | `Action?` | `null` | 在帮助站预览中提交联系支持表单时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配特性集合。 |
| `ActiveCollectionId` | `string?` | `not extracted` | 只读当前通过 `"col:<id>"` 过滤的集合 ID，未过滤时为 `null`。 |
| `ActivePage` | `string` | `not extracted` | 只读当前激活的工作区页面（`"articles"`、`"site"`、`"insights"` 或 `"feedback"`）。 |
| `ActiveSectionId` | `string?` | `not extracted` | 只读当前选中文章内激活的章节锚点 ID。 |
| `Articles` | `IReadOnlyList<HelpCenterArticle>` | `not extracted` | 只读当前全部帮助文章集合。 |
| `Categories` | `IReadOnlyList<HelpCenterCategory>` | `not extracted` | 只读帮助中心分类集合。 |
| `DraftCount` | `int` | `not extracted` | 只读处于 `Draft` 状态的文章数量。 |
| `FeedbackFilter` | `string` | `not extracted` | 只读反馈收件箱当前筛选状态（`"open"`、`"resolved"` 或 `"all"`）。 |
| `FeedbackItems` | `IReadOnlyList<HelpCenterFeedbackItem>` | `not extracted` | 只读读者反馈条目列表。 |
| `HasUndoToast` | `bool` | `not extracted` | 只读标志，指示当前提示条是否包含可撤销操作。 |
| `InReviewCount` | `int` | `not extracted` | 只读处于 `Review` 状态的文章数量。 |
| `InsightsRange` | `string` | `not extracted` | 只读搜索洞察当前时间范围（`"7d"`、`"30d"` 或 `"90d"`）。 |
| `IsInsightsPanelOpen` | `bool` | `not extracted` | 只读标志，指示右侧文章洞察面板是否展开。 |
| `IsLinkCopied` | `bool` | `not extracted` | 只读标志，指示文章链接是否处于已复制确认态。 |
| `IsNarrowInsightsOpen` | `bool` | `not extracted` | 只读标志，指示窄屏洞察抽屉是否打开。 |
| `IsNarrowListOpen` | `bool` | `not extracted` | 只读标志，指示窄屏文章列表抽屉是否打开。 |
| `IsSupportRequestSent` | `bool` | `not extracted` | 只读标志，指示帮助站联系支持请求是否已发送。 |
| `MissedSearches` | `IReadOnlyList<HelpCenterMissedSearch>` | `not extracted` | 只读零结果搜索查询列表。 |
| `OnlyMine` | `bool` | `not extracted` | 只读标志，指示是否仅显示当前作者的文章。 |
| `OnlyUnreviewed` | `bool` | `not extracted` | 只读标志，指示是否仅显示本季度尚未审阅的已发布文章。 |
| `OpenFeedbackCount` | `int` | `not extracted` | 只读尚未解决的读者反馈数量。 |
| `PublishedCount` | `int` | `not extracted` | 只读处于 `Published` 状态的文章数量。 |
| `ReviewedThisQuarterCount` | `int` | `not extracted` | 只读本季度已完成审阅的已发布文章数量。 |
| `SearchQuery` | `string` | `not extracted` | 只读文章工作室搜索关键字。 |
| `Searches` | `IReadOnlyList<HelpCenterSearchQuery>` | `not extracted` | 只读搜索洞察中的热门搜索记录。 |
| `SelectedArticle` | `HelpCenterArticle` | `not extracted` | 只读当前选中的文章记录对象。 |
| `SelectedArticleId` | `string` | `not extracted` | 只读当前选中文章的 ID。 |
| `SiteSearchQuery` | `string` | `not extracted` | 只读帮助站预览视图中的搜索关键字。 |
| `SiteViewKind` | `string` | `not extracted` | 只读帮助站预览子视图类型（`"home"`、`"category"` 或 `"article"`）。 |
| `SiteViewTargetId` | `string?` | `not extracted` | 只读帮助站预览当前打开的分类或文章 ID。 |
| `SortBy` | `string` | `not extracted` | 只读当前排序模式（`"order"`、`"updated"`、`"views"` 或 `"rating"`）。 |
| `StatusFilter` | `string` | `not extracted` | 只读当前状态筛选（`"all"`、`"published"`、`"draft"` 或 `"review"`）。 |
| `ToastMessage` | `string?` | `not extracted` | 只读当前提示条消息文本，无提示时为 `null`。 |
| `UnreviewedLiveCount` | `int` | `not extracted` | 只读尚待本季度审阅的已发布文章数量。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，取消缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变更立即生效。 |

### `HelpCenterArticle`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 文章稳定唯一标识符。 |
| `Title` | `string` | `—` | 显示在列表、阅读器与帮助站中的文章标题。 |
| `CategoryId` | `string` | `—` | 所属 `HelpCenterCategory` 的 ID。 |
| `Summary` | `string` | `—` | 展示在标题下方及搜索结果中的简短摘要。 |
| `Updated` | `string` | `—` | 最近更新日期标签（例如 `"Nov 12, 2026"`）。 |
| `Minutes` | `int` | `—` | 预估阅读时长（分钟）。 |
| `Status` | `HelpCenterArticleStatus` | `—` | 发布流状态（`Published`、`Draft` 或 `Review`）。 |
| `Views` | `int` | `—` | 月度阅读量，用于趋势微图与按热度排序。 |
| `Votes` | `HelpCenterVotes` | `—` | 点赞与点踩票数统计。 |
| `Author` | `HelpCenterAuthor` | `—` | 作者信息（`Name`、`Initials`、`Tone`、`Email`）。 |
| `Sections` | `IReadOnlyList<HelpCenterArticleSection>` | `—` | 包含段落与可选编号步骤的结构化章节列表。 |
| `Popular` | `bool` | `false` | 为 `true` 时将文章推荐展示在帮助站首页。 |
| `Reviewed` | `string?` | `null` | 可选的最近季度审阅日期标签。 |
| `Brand` | `string?` | `null` | 可选的集成品牌标志键（如 Slack、GitHub、Google、Microsoft）。 |
| `Visibility` | `HelpCenterVisibility` | `HelpCenterVisibility.Public` | 读者可见范围（`Public` 或 `Customers`）。 |
| `Editable` | `bool` | `false` | 是否允许在文章工作室中内联编辑标题与正文。 |
| `Body` | `string?` | `null` | 可编辑草稿的原始文本/Markdown 正文。 |

### `HelpCenterArticleSection`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 章节锚点唯一 ID。 |
| `Heading` | `string` | `—` | 章节标题。 |
| `Paragraphs` | `IReadOnlyList<string>` | `—` | 该章节下的正文段落列表。 |
| `Steps` | `IReadOnlyList<string>?` | `null` | 可选的编号操作步骤列表。 |

### `HelpCenterArticleStatus`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Published` | `0` | 已发布，在面向客户的帮助站中公开或按权限可见。 |
| `Draft` | `1` | 草稿状态，仅在工作室中编辑，不对客户展示。 |
| `Review` | `2` | 待审阅状态，等待团队评审通过后发布。 |

### `HelpCenterAuthor`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 作者完整姓名。 |
| `Initials` | `string` | `—` | 显示在头像徽章中的双字母缩写。 |
| `Tone` | `string` | `—` | 作者头像使用的语义色调键。 |
| `Email` | `string?` | `null` | 可选的作者联系邮箱。 |

### `HelpCenterCategory`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 分类集合稳定 ID。 |
| `Name` | `string` | `—` | 分类展示名称。 |
| `Description` | `string` | `—` | 展示在帮助站首页主题卡片中的分类简介。 |
| `Icon` | `string` | `—` | 映射至侧边栏与卡片图标的图标键。 |
| `Tone` | `string` | `—` | 分类徽章使用的语义色调键。 |

### `HelpCenterFeedbackItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 反馈记录稳定唯一 ID。 |
| `ArticleId` | `string` | `—` | 所评价 `HelpCenterArticle` 的 ID。 |
| `Helpful` | `bool` | `—` | 读者是否认为文章有帮助（`true` 为有帮助，`false` 为无帮助）。 |
| `Comment` | `string` | `—` | 读者提交的具体反馈正文。 |
| `Name` | `string` | `—` | 读者显示姓名。 |
| `Company` | `string` | `—` | 读者所属公司或团队名称。 |
| `Initials` | `string` | `—` | 读者头像缩写。 |
| `Tone` | `string` | `—` | 读者头像语义色调。 |
| `Date` | `string` | `—` | 相对或格式化的提交时间。 |
| `Resolved` | `bool` | `false` | 该反馈是否已在收件箱中标记为已解决。 |

### `HelpCenterMissedSearch`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Query` | `string` | `—` | 未命中任何文章的搜索关键字。 |
| `Count` | `int` | `—` | 该零结果搜索累计发生的次数。 |
| `Last` | `string` | `—` | 最近一次搜索的相对时间。 |

### `HelpCenterSearchQuery`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Query` | `string` | `—` | 访客在帮助站输入的搜索词。 |
| `Count` | `int` | `—` | 所选洞察周期内的搜索总次数。 |
| `ClickRate` | `double` | `—` | 搜索后点击进入文章的转化率（`0.0`–`1.0`）。 |
| `ArticleId` | `string?` | `null` | 该搜索词最常点击关联的 `HelpCenterArticle` ID，无关联时为 `null`。 |

### `HelpCenterVisibility`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Public` | `0` | 对所有访问公开帮助站的访客可见。 |
| `Customers` | `1` | 仅对已登录的工作区客户可见。 |

### `HelpCenterVotes`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Up` | `int` | `—` | 收到“有帮助”的正向投票数。 |
| `Down` | `int` | `—` | 收到“无帮助”的负向投票数。 |

## 相关组件

- [Docs site](/arc/docs-site)：面向开发者的 API 参考与指南文档门户。
- [Inbox triage](/arc/inbox-triage)：面向高频客服工单分拣的快捷收件箱。
- [Support conversation](/arc/support-conversation)：单条客户对话详情与团队内部协作视图。
- [Support widget](/arc/support-widget)：嵌入页面角落的轻量级自助帮助浮窗。

## 源码

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/HelpCenter.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
