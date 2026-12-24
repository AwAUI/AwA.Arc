---
title: "开发者文档站点"
summary: "基于屏幕外壳构建的开发者 API 文档门户：包含多级可折叠导航树、HTTP 方法标签、API 版本切换器、⌘K 全站搜索、带行高亮的多语言代码标签页、参数列表、页面反馈与滚动同步大纲。"
---

<Demo name="Docs site" />

## 何时使用

`DocsSite` 是一个完整的开发者文档与 API 参考门户（默认内置 Ferry Payments API 示例数据集），在单一全屏工作台中集成了顶部区域切换（`Docs` / `API reference`）、版本选择器（自动替换代码中的 `{{version}}` 占位符并按 `AddedIn` 过滤页面）、带等宽 HTTP 方法标签的嵌套折叠导航树、`⌘K` / `/` 全站搜索弹窗、全局语言同步的多标签代码块、参数清单、页面是否有帮助反馈，以及可一键复制 Markdown 的滚动同步右侧大纲。

- **产品文档与 REST API 门户**：通过统一的 `Sections` 树同时承载概念指南与接口文档，系统会自动识别包含 `Endpoint` 的章节划分为 `API reference` 与 `Docs` 两大区域。
- **多版本、多语言 SDK 文档**：利用 `DefaultLanguage` / `OnLanguageChange` 让全站代码块保持语言同步（`curl`、`node`、`python` 等），切换 `Versions` 时自动替换端点与示例中的版本字符串。
- **应用内嵌入式文档浏览器**：内置按页面记忆滚动位置、深度优先上/下页分页导航、行高亮代码复制与反馈埋点回调（`OnCopy`、`OnFeedback`、`OnSearch`）。

## 何时不用

- **面向终端客户的帮助中心与内容运营后台**：需要文章发布流、季度审阅追踪、搜索洞察与读者反馈收件箱时，请使用 [Help center](/arc/help-center)。
- **仅需左侧文档目录导航栏**：请使用 [Docs sidebar](/arc/docs-sidebar) 自行搭配外层布局。
- **单篇独立长文档阅读**：可使用 [Markdown](/arc/markdown) 配合 [Toc progress](/arc/toc-progress)。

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

<DocsSite DefaultLanguage="curl"
          DefaultVersion="2026-10-01"
          Product="@(new DocsProduct("Ferry API", "https://api.ferrypay.dev"))" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var docs = new DocsSite
{
    Product = new DocsProduct("Acme Payments", "https://api.acme.dev", Repo: "acme/docs", StatusText: "All systems operational"),
    DefaultLanguage = "curl",
    OnPageChange = (id, page) => Console.WriteLine($"Navigated to {id}: {page.Title}"),
    OnFeedback = fb => Console.WriteLine($"Feedback on {fb.PageId}: helpful={fb.Helpful}, comment={fb.Comment}"),
};
```

### 结构与状态

1. **顶部导航栏**：展示 `EffectiveProduct` 品牌标识与名称、可滑动的 `Docs` / `API reference` 区域标签、API 版本切换胶囊（`SelectVersion`）、`⌘K` 搜索触发器，以及窄屏下的目录抽屉与大纲弹窗按钮。
2. **可折叠左侧导航树**：按 `VisibleSections` 分组渲染层级页面与可折叠子组（`DocsPage.Children`），为接口页标注等宽 HTTP 方法标签（`GET`、`POST`、`DELETE` 等），并自动展开当前页面所在祖先分组。
3. **居中 `720 px` 阅读栏**：包含面包屑、页面标题与描述、可一键复制的端点地址栏（`CopyActiveEndpoint`）、结构化 `DocsBlock` 内容（正文、语义提示框、堆叠式参数说明与语言同步代码块）、“本页是否有帮助”三段式反馈区（`ask` -> `comment` -> `thanks`），以及深度优先的上/下一页翻页卡。
4. **滚动同步右侧大纲**：监听正文滚动偏移（`_articleScroller`），实时高亮 `On this page` 对应标题（`JumpToHeading`），并提供 `"Copy page as Markdown"`（1.8 秒确认态）与 `"Edit on GitHub"` 链接。
5. **全站搜索模态框与窄屏抽屉**：`OpenSearch` 对标题、摘要、端点路径与各级标题进行加权搜索，切换页面时自动保存并恢复各页的阅读滚动位置。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 在 **Full** 动效模式下，顶部区域切换指示条、代码块语言标签滑块以及右侧大纲激活指示条均支持平滑滑动过渡（`_areaGliderUseGlide`、`_codeGliderUseGlide`、`_outlineGliderUseGlide`）。
- 遵循 `ArcThemeManager.MotionLevel`（及通过 `data-arc-motion` 反映的局部 `MotionLevel`）：**Full** 启用滑块与浮层过渡，**Reduced** 改为无位移淡入淡出，**Off** 立即切换所有状态。

## 无障碍与键盘

- **角色与实时播报**：切页、切换版本、切换代码语言、搜索结果计数、复制 Markdown/代码以及提交反馈均通过 `role="status"`、`aria-live="polite"` 实时播报。
- **焦点管理**：跳转到右侧大纲标题会在布局提交后自动滚动并聚焦目标标题；关闭搜索弹窗后焦点会自动归还至搜索触发按钮。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Cmd+K` / `Ctrl+K` | 打开或关闭全站搜索弹窗。 |
| `/` | 当焦点不在文本输入框内时打开全站搜索弹窗。 |
| `ArrowUp` / `ArrowDown` | 在搜索弹窗打开时上下移动高亮结果项。 |
| `Enter` | 跳转至当前高亮的搜索结果并关闭弹窗。 |
| `Escape` | 搜索框非空时先清空输入，随后关闭搜索弹窗、窄屏导航抽屉或大纲弹层。 |

## API 参考

`DocsSite` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Product` | `DocsProduct?` | `null` | 产品元信息（`Name`、`BaseUrl`、`Repo`、`StatusText`）；默认使用 `DocsSiteDemoData.DefaultProduct`。 |
| `Sections` | `IReadOnlyList<DocsSection>?` | `null` | 文档章节与嵌套页面树；默认使用 `DocsSiteDemoData.DefaultSections`。 |
| `Versions` | `IReadOnlyList<DocsVersion>?` | `null` | 按最新优先排列的 API 版本列表；默认使用 `DocsSiteDemoData.DefaultVersions`。 |
| `DefaultPage` | `string?` | `null` | 初始挂载时打开的页面 ID。 |
| `DefaultVersion` | `string?` | `null` | 初始选中的版本 ID（默认取 `EffectiveVersions` 第一项）。 |
| `DefaultLanguage` | `string` | `"curl"` | 全站所有代码块初始选中的编程语言标签。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的局部动效强度覆盖。 |
| `OnPageChange` | `Action<string, DocsPage>?` | `null` | 切换到不同文档页时触发（`(pageId, page)`）。 |
| `OnVersionChange` | `Action<string>?` | `null` | 切换 API 版本后触发。 |
| `OnLanguageChange` | `Action<string>?` | `null` | 切换代码语言标签后触发。 |
| `OnFeedback` | `Action<DocsFeedback>?` | `null` | 提交页面是否有帮助及可选意见后触发。 |
| `OnSearch` | `Action<string>?` | `null` | 搜索弹窗关键字变更时触发。 |
| `OnCopy` | `Action<string, string>?` | `null` | 复制页面 Markdown、端点或代码片段时触发（`(kind, pageId)`）。 |
| `OnReady` | `Action<DocsSite>?` | `null` | 挂载完成后触发一次，用于编程控制或测试检查。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配特性集合。 |
| `ActiveArea` | `string` | `not extracted` | 只读当前顶部区域标识（`"docs"` 或 `"api"`）。 |
| `ActiveLanguage` | `string` | `not extracted` | 只读当前激活的代码示例语言 ID。 |
| `ActiveOutlineHeadingId` | `string?` | `not extracted` | 只读右侧大纲中当前高亮的标题 ID，无高亮时为 `null`。 |
| `ActivePage` | `DocsPage?` | `not extracted` | 只读当前展示的 `DocsPage` 记录对象。 |
| `ActivePageId` | `string` | `not extracted` | 只读当前页面 ID。 |
| `ActiveVersionId` | `string` | `not extracted` | 只读当前选中的 API 版本 ID。 |
| `ActiveVersionIndex` | `int` | `not extracted` | 只读 `ActiveVersionId` 在 `EffectiveVersions` 中的索引。 |
| `EffectiveProduct` | `DocsProduct` | `not extracted` | 只读解析后的产品元数据（传入值或默认示例）。 |
| `EffectiveSourceSections` | `IReadOnlyList<DocsSection>` | `not extracted` | 只读版本过滤前的原始完整章节列表。 |
| `EffectiveVersions` | `IReadOnlyList<DocsVersion>` | `not extracted` | 只读解析后的可用版本列表。 |
| `HasApiReferenceArea` | `bool` | `not extracted` | 只读标志，指示 `VisibleSections` 中是否包含 API 端点页。 |
| `HasDocsArea` | `bool` | `not extracted` | 只读标志，指示 `VisibleSections` 中是否包含指南文档页。 |
| `IsLatestVersion` | `bool` | `not extracted` | 只读标志，指示当前是否位于最新版本（`ActiveVersionIndex == 0`）。 |
| `IsMobileNavOpen` | `bool` | `not extracted` | 只读标志，指示窄屏导航抽屉是否打开。 |
| `IsOutlineSheetOpen` | `bool` | `not extracted` | 只读标志，指示窄屏大纲弹层是否打开。 |
| `IsPageCopied` | `bool` | `not extracted` | 只读标志，指示“复制整页 Markdown”是否处于已复制提示态。 |
| `IsSearchOpen` | `bool` | `not extracted` | 只读标志，指示 `⌘K` 搜索模态框是否打开。 |
| `LastAnnouncement` | `string` | `not extracted` | 只读最近一条写入礼貌实时播报区的消息。 |
| `SearchQuery` | `string` | `not extracted` | 只读搜索框当前输入文本。 |
| `VisibleSections` | `IReadOnlyList<DocsSection>` | `not extracted` | 只读在当前 `ActiveVersionId` 下可见的章节列表。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，取消缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变更立即生效。 |

### `DocsFeedback`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PageId` | `string` | `—` | 提交反馈的文档页面 ID。 |
| `Helpful` | `bool` | `—` | 读者是否点击了“有帮助”（`true` 为有帮助，`false` 为无帮助）。 |
| `Comment` | `string?` | `null` | 点击“无帮助”后填写的可选补充建议。 |

### `DocsPage`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于路由、滚动位置记忆与反馈归属的唯一页面 ID。 |
| `Title` | `string` | `—` | 显示在面包屑、正文页头与搜索结果中的标题。 |
| `Description` | `string` | `—` | 位于页头标题下方的导语摘要。 |
| `Updated` | `string` | `—` | 页面元信息中的最后更新日期字符串。 |
| `Blocks` | `IReadOnlyList<DocsBlock>` | `—` | 正文栏内按顺序渲染的结构化内容块（段落、提示框、参数列表、代码块）。 |
| `NavLabel` | `string?` | `null` | 可选的左侧导航树简短显示名。 |
| `UpdatedBy` | `string?` | `null` | 可选的维护者或作者署名。 |
| `Endpoint` | `DocsEndpoint?` | `null` | 可选的 HTTP 方法与路径信息，设置后自动归入 `API reference` 区域。 |
| `AddedIn` | `string?` | `null` | 可选的引入版本 ID，用于在浏览旧版本时自动隐藏新增页面。 |
| `Source` | `string?` | `null` | 可选的仓库源文件路径，用于生成 `"Edit on GitHub"` 链接。 |
| `Children` | `IReadOnlyList<DocsPage>?` | `null` | 可选的子页面列表，在导航树中渲染为可折叠分组。 |

### `DocsProduct`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 顶部栏与导出 Markdown Front Matter 中显示的产品名称。 |
| `BaseUrl` | `string` | `—` | 复制端点 URL 时拼接在 `DocsEndpoint.Path` 前的基础域名。 |
| `Repo` | `string?` | `null` | 可选的 `owner/repo` 仓库标识，用于开启 `"Edit on GitHub"` 跳转。 |
| `StatusText` | `string?` | `null` | 可选的服务运行状态文案。 |

### `DocsSection`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 章节分组稳定唯一 ID。 |
| `Label` | `string` | `—` | 显示在左侧导航栏中的分组标题。 |
| `Pages` | `IReadOnlyList<DocsPage>` | `—` | 属于该分组的顶层 `DocsPage` 列表。 |

### `DocsVersion`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 版本唯一标识符，用于 `{{version}}` 替换与 `AddedIn` 过滤。 |
| `Label` | `string` | `—` | 顶部版本切换胶囊上显示的标签文本。 |
| `Detail` | `string?` | `null` | 可选的版本说明或状态附注。 |

## 相关组件

- [Help center](/arc/help-center)：面向客户知识库管理、搜索分析与读者反馈处理的帮助中心工作台。
- [Docs sidebar](/arc/docs-sidebar)：可独立使用的折叠式文档目录侧边栏。
- [Markdown](/arc/markdown)：独立的 Markdown 文档渲染组件。
- [Toc progress](/arc/toc-progress)：带阅读进度指示的目录导航组件。

## 源码

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/DocsSite.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`
