---
title: "搜索结果 (SearchResults)"
summary: "工作区搜索页区块：包含实时搜索框、建议词胶囊、实时计数分面筛选、时间与排序选择、可移除筛选标签、高亮匹配列表与详情检查器。"
---

<Demo name="Search results" />

## 何时使用

`SearchResults` 是集成了实时 `SearchField`、可点击搜索建议、时间窗口与排序下拉框、数量随查询实时更新的分类筛选胶囊、可移除筛选标签、关键词高亮结果列表以及右侧详情检查器（含 `CopyButton`）的完整工作区搜索页面。

- **工作区知识库与文档中心**：跨 `Docs`、`Code`、`API` 与 `Tasks` 统一检索，并在标题与摘要中通过 `AppBlockHelpers.HighlightText` 标出匹配词。
- **工程与安全排查控制台**：按时间范围（`Past 7 days`、`Past 30 days`、`Any time`）与排序方式（`Best match`、`Most recent`、`Title A-Z`）筛选命中项，并在右侧检查器查看路径与相关度得分。
- **多分面筛查视图**：实时显示各分类命中数量，配合 `Type:`、`Date:`、`Query:` 可移除标签让用户一目了然并随时单点清除筛选条件。

## 何时不用

- **全局快捷键唤起的动作执行或路由直达**：请使用 [命令面板](/arc/command-palette)，它聚焦于动词命令与快捷键提示，而非双栏检索。
- **页头或工具栏中的紧凑内联搜索框**：请使用 [展开式搜索](/arc/expanding-search) 或 [搜索框](/arc/search-field)。
- **需要按列对齐对比、排序或编辑的结构化数据表格**：请使用配合 [筛选工具栏](/arc/filter-toolbar) 的 [表格](/arc/table) 或 [数据网格](/arc/data-grid)。
- **在表单中选择单一字段值**：请使用 [选择器](/arc/select) 或 [组合框](/arc/combobox)。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<SearchResults Items="@_hits"
               Suggestions="@_suggestions" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<SearchResults.SearchHit> hits =
[
    new("s1", "Auth 令牌轮换手册",
        "无需停机即可轮换 OAuth 签名密钥与刷新令牌的分步指南。",
        "Docs", "Alex Rivera", DaysAgo: 2, RelevanceScore: 98,
        "docs/security/tokens.md", ArcIcons.BookOpen),
    new("s2", "Webhook 签名请求头规范",
        "每个 Webhook 事件均使用端点令牌在 X-Arc-Signature 中执行 HMAC-SHA256 签名。",
        "API", "Sam Okafor", DaysAgo: 9, RelevanceScore: 84,
        "api/webhooks/signing", ArcIcons.Zap),
];

var searchResults = new SearchResults
{
    Items = hits,
    Suggestions = ["token", "webhook", "release", "billing"],
};
```

## 结构与状态

### 结构组成

1. **搜索与条件顶栏**：左侧为自适应宽度的 `SearchField`（`"Search docs, code, APIs, and tasks..."`），右侧并排两个小尺寸 `Select`（时间范围 `7d` / `30d` / `all` 与排序 `relevance` / `newest` / `title`），下方附带 `"Try:"` 建议词胶囊行。
2. **分面筛选与活动标签栏**：左侧展示带实时计数的 `BlockParts.PillButton` 分类按钮（`All`、`Docs`、`Code`、`API`、`Tasks`），右侧展示带 `X` 关闭按钮的活动筛选标签（`Type: ...`、`Date: ...`、`Query: ...`）。
3. **结果列表列**（`lg:col-span-3`）：渲染匹配的 `SearchHit` 卡片，包含图标、关键词高亮的 `Title`、`Category` 徽章、关键词高亮的 `Snippet`、`Author`、相对天数（如 `"2d ago"`）及等宽 `Location`；无匹配时展示带 `"Reset filters"` 按钮的 `EmptyState`。
4. **右侧详情检查器**（`lg:col-span-2`）：展示选中条目的 `Category` 徽章、`<RelevanceScore>% match`、完整 `Title` 与 `Snippet`、属性明细（`Author`、`Path`、`Updated`）以及 `"Copy path"` 一键复制按钮（`CopyButton`）。

### 匹配、排序与筛选逻辑

- **子串不区分大小写匹配**：去除查询首尾空白后，按 `StringComparison.OrdinalIgnoreCase` 检查 `Title`、`Snippet`、`Category` 与 `Author`。
- **分面计数**：各分类计数基于“当前查询 + 时间范围”过滤后的结果集计算，因此切换不同分类标签时，其余分类仍保持真实可选计数。
- **排序规则**：支持按 `RelevanceScore` 降序（`"relevance"`）、`DaysAgo` 升序（`"newest"`）以及 `Title` 字母序（`"title"`）排序。

### 组合与通用属性

所有 AwA.Arc 区块共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到 `arc-block-search-results` 卡片根容器，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 搜索结果卡片通过 `.arc-app-row` 在 `140ms`（`--ease-arc-standard`）内平滑过渡边框与背景颜色，响应悬停与选中状态变化。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放标准过渡；**Reduced** 退化为 `120ms` 透明度渐隐；**Off** 设置 `transition: none` 立即切换。

## 无障碍与键盘

- 分类分面胶囊暴露 `aria-pressed="true" | "false"`，结果卡片、建议胶囊及可移除筛选标签均渲染为原生 `<button type="button">` 元素，按标准 `Tab` 顺序聚焦。
- 为纯图标触发器（如可移除筛选标签中的关闭按钮）自定义模板时，请补充描述性 `aria-label`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `SearchField`、时间/排序 `Select`、建议词胶囊、分类胶囊、筛选标签、结果卡片与检查器 `CopyButton` 间移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦的建议词、分类筛选、结果条目或复制 `Location` 路径。 |

## API 参考

`SearchResults` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<SearchHit>` | `6 items` | 参与查询、分类筛选与时间窗口过滤的 `SearchHit` 搜索数据源。 |
| `Suggestions` | `IReadOnlyList<string>` | `5 items` | 显示在搜索框下方 `"Try:"` 区域的可点击推荐词列表（默认包含 `["token", "webhook", "release", "billing", "onboarding"]`）。 |
| `Class` | `string?` | `null` | 合并到组件根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `SearchHit` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 结果唯一标识符，用于追踪右侧检查器当前选中的条目。 |
| `Title` | `string` | `—` | 结果标题，参与检索匹配、高亮渲染与 `A-Z` 排序。 |
| `Snippet` | `string` | `—` | 内容摘录，参与检索匹配、高亮渲染并在列表及详情面板展示。 |
| `Category` | `string` | `—` | 分类名称，与筛选胶囊（如 `"Docs"`、`"Code"`、`"API"`、`"Tasks"`）匹配。 |
| `Author` | `string` | `—` | 作者或维护人姓名，参与检索匹配并显示在检查器明细中。 |
| `DaysAgo` | `int` | `—` | 距今天数，用于 `7d` / `30d` / `all` 时间筛选与 `Most recent` 排序。 |
| `RelevanceScore` | `int` | `—` | 相关度评分（`0–100`），用于 `Best match` 排序及详情页匹配度展示。 |
| `Location` | `string` | `—` | 代码路径、文档路由或资源地址，以等宽字体展示并支持 `CopyButton` 一键复制。 |
| `Icon` | `SvgDocument` | `—` | 显示在结果标题左侧的 `16px` 图标。 |

## 相关组件

- [命令面板](/arc/command-palette)：面向键盘的全局动作执行与快捷跳转面板。
- [搜索框](/arc/search-field)：带清除按钮与快捷键提示的基础搜索输入控件。
- [展开式搜索](/arc/expanding-search)：在页头中按需展开的紧凑搜索按钮。
- [筛选工具栏](/arc/filter-toolbar)：搭配数据表格或列表使用的结构化筛选工具栏。
- [空状态](/arc/empty-state)：无匹配结果时展示的独立空状态组件。
- [复制按钮](/arc/copy-button)：详情面板中用于一键复制 `Location` 路径的按钮组件。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/SearchResults.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
