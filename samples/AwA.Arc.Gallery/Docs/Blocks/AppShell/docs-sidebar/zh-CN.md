---
title: "文档侧边栏 (DocsSidebar)"
summary: "面向文档站与帮助中心的侧边栏：内置版本切换器、实时页面过滤搜索、可折叠分组与子页面，以及底部当前页状态栏。"
---

<Demo name="Docs sidebar" />

## 何时使用

`DocsSidebar` 是文档门户或应用内帮助中心的左侧导航栏。顶部区域将标题与 `Select` 版本切换器、实时 `SearchField` 页面搜索框组合在一起；下方按可折叠的 `DocsSection` 分组列出文档页面及可展开的子页面分组，并在底部状态栏实时显示当前正在浏览的页面标题与版本号。

- **产品文档站**：将入门指南、核心概念与 API 参考按清晰分组组织，方便读者在大量页面之间快速切换。
- **多版本文档门户**：让读者直接从侧边栏顶部切换当前版本与长期支持版本（如 `"v2.4"` 与 `"v2.0 LTS"`）。
- **应用内嵌入式帮助中心**：随输入关键字实时过滤页面标题并自动展开匹配的父级分组，同时保持当前活动页面高亮可见。

## 何时不用

- **带工作区切换与图标窄栏的主应用导航**：请使用 [侧边栏](/arc/sidebar)，它可通过按钮或 `[` 键弹簧收起为带工具提示的 `64px` 图标栏。
- **包含“撰写”按钮与彩色标签的邮箱/工单侧边栏**：请使用 [收件箱侧边栏](/arc/inbox-sidebar)。
- **同一页面或卡片内的平行视图切换**：请使用 [选项卡](/arc/tabs)，无需使用纵向分组树。
- **超过两层的深层文件树或树形多选结构**：请使用 [树形视图](/arc/tree-view)。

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

<DocsSidebar Versions="@_versions"
             Sections="@_sections"
             ActivePageChanged="@OnNavigate" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<DocsSidebar.DocsSection> sections =
[
    new("start", "快速入门",
    [
        new("getting-started", "简介", ArcIcons.BookOpen),
        new("installation", "安装", ArcIcons.Download),
        new("theming", "主题与令牌", ArcIcons.Palette, "New"),
    ]),
    new("core", "核心概念",
    [
        new("components-overview", "组件总览", ArcIcons.Layers, Children:
        [
            new("comp-buttons", "按钮与操作"),
            new("comp-forms", "表单与输入"),
        ]),
        new("accessibility", "无障碍", ArcIcons.ShieldCheck),
    ]),
];

var docsSidebar = new DocsSidebar
{
    Versions = ["v2.4", "v2.3", "v2.0 LTS"],
    Sections = sections,
    ActivePageChanged = pageId => NavigateToDoc(pageId),
};
```

## 结构与状态

### 结构组成

1. **顶部控制区**：包含 `"Arc Docs"` 标题、`Select` 版本下拉框（`w-28`、`ControlSize.Small`，版本号包含 `"LTS"` 时自动附加 `"Long-term support"` 说明）以及 `"Filter pages..."` 实时搜索框（`SearchField`）。
2. **可折叠分组**（`DocsSection`）：每个分组渲染一个全大写弱化标题按钮和旋转箭头（`SidebarParts.Chevron`），内部页面列表包裹在 `ArcSpringDisclosure`（`ArcSpring.Quick`）中。
3. **页面行与子页面组**（`BlockNavItem`）：顶级页面支持 `14px` 前导图标、带匹配高亮（`AppBlockHelpers.HighlightText`）的标题、可选尾部 `Badge`（如 `"New"`），以及缩进（`pl-7`）的 `ArcSpringDisclosure` 子页面列表。
4. **空搜索状态**：当所有分组均无匹配页面时，替换列表区域并显示 `"No docs pages match \"...\"."`。
5. **底部状态栏**：左侧展示 `"Viewing: <ActiveLabel>"`，右侧以次要 `Badge` 展示当前选中的版本号。

### 实时搜索与展开逻辑

- **搜索时自动展开**：输入筛选关键字时，会临时忽略分组的折叠状态并自动展开包含匹配子页面的父节点，确保匹配路径一眼可见。
- **分组与父节点切换**：点击分组标题仅切换该分组的折叠状态；点击包含 `Children` 的父级页面会同时切换子页面展开状态、将该父节点设为当前页面并触发 `ActivePageChanged`。

### 组合与通用属性

所有 AwA.Arc 区块共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到 `arc-block-docs-sidebar` 根容器（默认 `w-72`），`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`ActivePageChanged` 采用标准 `Action<string>?` 委托回调。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 分组与子页面的展开收起通过 `ArcSpringDisclosure`（`ArcSpring.Quick`）驱动高度弹簧动画，箭头通过 `.arc-app-chevron` 执行 `200ms` 旋转，行悬停与选中态通过 `.arc-app-row` 执行 `140ms` 过渡。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放弹簧与旋转过渡；**Reduced** 退化为无空间位移的短时交叉淡入淡出；**Off** 立即切换终态。

## 无障碍与键盘

- 分组标题按钮与带子页面的父级行均维护 `aria-expanded="true" | "false"`，所有页面按钮均维护 `aria-current="page" | "false"`。
- 切换当前页面时，内置的 `BlockAnnouncer` 实时区域会播报 `"Active docs page: <Label>"`。
- 当同一页面中存在多个导航地标时，请通过 `Rest` 为根容器补充具有区分度的 `aria-label`。

## API 参考

`DocsSidebar` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Versions` | `IReadOnlyList<string>` | `4 items` | 顶部 `Select` 版本切换器的选项列表（默认包含 `"v2.4"`、`"v2.3"`、`"v2.0 LTS"`、`"v1.9"`）。 |
| `Sections` | `IReadOnlyList<DocsSection>` | `3 items` | 文档分组集合，每组包含多个 `BlockNavItem` 页面及其嵌套子页面。 |
| `ActivePageChanged` | `Action<string>?` | `null` | 点击页面或分组行后触发，传入新选中项的 `BlockNavItem.Id`。 |
| `Class` | `string?` | `null` | 合并到组件根容器（默认 `w-72`）的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `DocsSection` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于追踪分组折叠状态的唯一标识符。 |
| `Title` | `string` | `—` | 显示在页面列表上方的分组标题文本。 |
| `Pages` | `IReadOnlyList<BlockNavItem>` | `—` | 该分组下的顶级文档页面及可选子页面树。 |

### `BlockNavItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定页面标识符，选中时传递给 `ActivePageChanged`。 |
| `Label` | `string` | `—` | 行内显示的页面标题，支持搜索匹配高亮并同步显示在底部状态栏。 |
| `Icon` | `SvgDocument?` | `null` | 可选图标，仅在顶级页面（`depth == 0`）行首以 `14px` 尺寸展示。 |
| `Badge` | `string?` | `null` | 可选行尾徽标文案（如 `"New"` 或 `"v2.4"`）。 |
| `Section` | `string?` | `null` | 当导航项脱离 `DocsSection` 使用时的可选分组元信息。 |
| `Children` | `IReadOnlyList<BlockNavItem>?` | `null` | 可选子页面集合，在父行下方通过缩进的 `ArcSpringDisclosure` 展开展示。 |

## 相关组件

- [侧边栏](/arc/sidebar)：带工作区切换器、分组、子页面与 `64px` 图标窄栏的工作区导航。
- [收件箱侧边栏](/arc/inbox-sidebar)：带撰写按钮、未读计数、彩色标签与存储空间条的邮箱侧边栏。
- [页头](/arc/page-header)：带面包屑、紧凑切换及滚动计数标签页的项目页头。
- [面包屑](/arc/breadcrumb)：指示当前文档页面在层级结构中所处位置的路径导航。
- [搜索结果](/arc/search-results)：带分类分面筛选、日期范围与详情检查器的完整搜索页。
- [通知中心](/arc/notification-center)：带已读状态、分组与可展开详情的通知列表。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/DocsSidebar.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
