---
title: "侧边栏 (Sidebar)"
summary: "带工作区切换、分组导航、按高度展开的子页面与未读计数的工作区侧边栏；点击折叠按钮或按 [ 键可弹簧收起为带工具提示的 64px 图标栏。"
---

<Demo name="Sidebar" />

## 何时使用

`Sidebar` 是多模块工作台或 SaaS 管理后台的常驻左侧导航栏。顶部将 `Select` 工作区切换器与折叠开关并排放置，中间按 `SidebarSection` 列出带徽标计数的 `BlockNavItem` 行以及通过高度弹簧展开的一级子页面，底部展示在线头像与账号信息。点击折叠按钮或按 `[` 键时，面板会在 `256px` 展开态与 `64px` 图标窄栏之间平滑弹簧切换，计数收敛为图标圆点，每行自动获得右侧工具提示。

- **SaaS 控制台与多工作区工具**：用户可在顶部切换所属工作区（`Acme Studio`、`Northstar Labs`、`Personal Sandbox`），同时在核心业务区（`Home`、`Inbox`、`Projects`、`Analytics`）与组织设置区（`Team members`、`Billing`、`Developer`、`Settings`）间高效切换。
- **包含一级子页面的项目分组**：点击父级 `BlockNavItem`（如 `Projects`）展开子路由（`Arc UI v2.4`、`Edge API`、`Mobile Sync`）；若子页面处于激活态时父级被折叠或整个侧边栏收起，父行会自动继承高亮指示。
- **需要按需释放主内容区宽度的分栏界面**：按 `[` 或点击折叠按钮即可收起为 `64px` 图标栏，全程不重建列表行，也不丢失当前键盘焦点。

## 何时不用

- **需要版本切换器与实时页面过滤的产品文档站**：请使用 [文档侧边栏](/arc/docs-sidebar)。
- **需要撰写按钮、彩色标签与存储空间条的邮箱客户端**：请使用 [收件箱侧边栏](/arc/inbox-sidebar)。
- **同一对象下的 2 至 5 个平行视图切换**：请使用 [选项卡](/arc/tabs) 或 [页头](/arc/page-header)。
- **超过两层的深层文件夹与文件树**：请使用支持任意深度展开的 [树形视图](/arc/tree-view)。
- **面向键盘的全局命令与页面检索**：请使用 [命令面板](/arc/command-palette)。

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

<Sidebar Workspaces="@_workspaces"
         Sections="@_sections"
         ItemSelected="@OnNavigate" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<SelectOption> workspaces =
[
    new("acme", "Acme Studio", "Pro · 14 seats"),
    new("northstar", "Northstar Labs", "Enterprise · 48 seats"),
];

IReadOnlyList<Sidebar.SidebarSection> sections =
[
    new("工作区",
    [
        new("dashboard", "首页", ArcIcons.House),
        new("inbox", "收件箱", ArcIcons.Inbox, "7"),
        new("projects", "项目", ArcIcons.Folder, Children:
        [
            new("proj-arc", "Arc UI v2.4"),
            new("proj-api", "Edge API"),
        ]),
    ]),
    new("组织管理",
    [
        new("team", "团队成员", ArcIcons.Users, "14"),
        new("settings", "设置", ArcIcons.Settings),
    ]),
];

var sidebar = new Sidebar
{
    Workspaces = workspaces,
    Sections = sections,
    ItemSelected = id => NavigateToRoute(id),
};
```

### 禁用 `[` 快捷键

`IsShortcutEnabled` 默认为 `true`，按 `[` 键即可折叠或展开图标窄栏。当页面中同时嵌入多个侧边栏，或宿主应用已有自定义 `[` 快捷键绑定时，可将其设为 `false`：

```xml
<Sidebar IsShortcutEnabled="false"
         Workspaces="@_workspaces"
         Sections="@_sections" />
```

## 结构与状态

### 结构组成

1. **工作区顶栏**：将 `ControlSize.Small` 规格的 `Select` 工作区下拉框与 `PanelLeft` 折叠按钮组合在同一行；折叠至 `64px` 窄栏时，下拉框淡出（`opacity-0`）、设为禁用并标记 `aria-hidden="true"`，使折叠按钮居中留在窄栏上。
2. **可折叠分组标题**：`SidebarParts.Heading` 将每个 `SidebarSection.Title` 渲染为全大写弱化标题（高 `31px`），折叠为窄栏时平滑收起为 `1px` 分隔线（首个分组收起为 `0px` 高度）。
3. **导航行与子页面组**：顶级 `BlockNavItem` 渲染 `16px` 图标、截断标签、可选徽标计数以及带 `Children` 时的旋转箭头；子页面包裹在 `ArcSpringDisclosure`（`ArcSpring.Quick`）中，通过 `pl-[41px]` 缩进对齐。
4. **窄栏圆点与工具提示**：折叠至 `64px` 后，标签与数字胶囊淡出，带有 `Badge` 的导航图标右上角会显现 `6px` 强调色圆点，且每行自动在右侧弹出 `Tooltip`（显示 `"<Label>"` 或 `"<Label> · <Badge>"`）。
5. **用户页脚**：展示在线 `Avatar`（`PresenceStatus.Online`），姓名与邮箱在折叠时平滑淡出，头像保持在 `64px` 窄栏居中位置。

### 子级选中继承与折叠状态

- **父级高亮继承**：当 `Projects` 内的子路由处于选中状态而父节点折叠（或整个侧边栏收起为窄栏）时，父行会自动呈现高亮底色并设置 `aria-current="true"`，让用户明确知道当前路由所在分组。
- **根节点状态属性（`data-state`）**：根容器同步维护 `data-state="expanded"` 或 `"collapsed"`，并在收起静止态内联锁定 `width: 64px;`。

### 组合与通用属性

所有 AwA.Arc 区块共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到 `arc-block-sidebar` 根容器（展开态默认 `w-64`），`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`ItemSelected` 为标准 `Action<string>?` 委托回调。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **宽度弹簧与无损折叠**：`SidebarFold` 通过 `MotionValue` 与 `ArcSpring.Quick` 在测量展开宽度（默认 `256px`）与 `64px` 图标栏之间驱动根容器宽度，全程不重建导航行。
- **子页面与元素协同过渡**：子页面通过 `ArcSpringDisclosure`（`ArcSpring.Quick`）按高度展开收起，箭头通过 `.arc-app-chevron` 执行 `200ms` 旋转，标签与分组标题通过 `.arc-app-fold-fade` 执行 `120ms` 淡出，分组标题高度通过 `.arc-app-fold-size` 执行 `471ms` 过渡，窄栏提示圆点通过 `.arc-app-fold-dot` 执行 `200ms` 缩放。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放全部弹簧与过渡动画；**Reduced** 仅保留 `120ms` 透明度渐隐而移除尺寸与旋转动画；**Off** 立即切换至目标状态。

## 无障碍与键盘

- 折叠按钮暴露 `aria-label`（`"Collapse sidebar"` / `"Expand sidebar"`）、`aria-expanded` 与 `aria-keyshortcuts="["`。
- 所有导航行均渲染为原生 `<button type="button">`，设置 `aria-current`（当前页为 `"page"`、收起后持有活跃子页的父行为 `"true"`、其余为 `"false"`），展开态下的父级行维护 `aria-expanded`，并带有 `focus-visible:ring-2` 键盘焦点环。
- 折叠态下工作区 `Select` 自动设置 `aria-hidden="true"` 与 `Disabled = true`，避免隐藏控件滞留在 `Tab` 顺序中；`BlockAnnouncer` 实时区域会在选中变化时播报 `"Selected navigation item: <Id>"`。

| 按键 | 操作 |
| --- | --- |
| `[` | 在 `IsShortcutEnabled` 为 `true`（默认）时，于非输入框、`contenteditable`、对话框、菜单或列表框的任意焦点位置切换 `256px` 展开态与 `64px` 图标窄栏；设为 `false` 后不再响应 `[`。 |
| `Tab` / `Shift+Tab` | 在工作区 `Select`、折叠开关、顶级导航行与展开的子页面之间移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦的导航项（存在子页面时同步切换展开状态）并触发 `ItemSelected`。 |

## API 参考

`Sidebar` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Workspaces` | `IReadOnlyList<SelectOption>` | `3 items` | 填充顶部 `Select` 工作区切换器的选项列表。 |
| `Sections` | `IReadOnlyList<SidebarSection>` | `2 items` | 导航分组集合，每组包含多个 `BlockNavItem` 行及可选嵌套子页面。 |
| `IsShortcutEnabled` | `bool` | `true` | 是否响应 `[` 键盘快捷键来折叠或展开侧边栏；设为 `false` 可停用 `[` 监听，适用于多侧边栏共存或宿主应用自定义 `[` 快捷键的场景。 |
| `ItemSelected` | `Action<string>?` | `null` | 点击任意顶级导航项或子页面时触发，传入选中的 `BlockNavItem.Id`。 |
| `Class` | `string?` | `null` | 合并到组件根容器（展开态默认 `w-64`）的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `SidebarSection` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 显示在分组条目上方的标题文本（收起为窄栏时折叠为细分隔线）。 |
| `Items` | `IReadOnlyList<BlockNavItem>` | `—` | 该分组下渲染的导航条目集合。 |

### `BlockNavItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 导航项唯一标识符，选中时传递给 `ItemSelected`。 |
| `Label` | `string` | `—` | 展开态行内显示的标题及窄栏 `Tooltip` 文案。 |
| `Icon` | `SvgDocument?` | `null` | 可选 `16px` 行首图标，折叠至 `64px` 窄栏时保持居中显示。 |
| `Badge` | `string?` | `null` | 可选行尾计数徽标（收起为窄栏时转换为图标右上角的 `6px` 强调圆点）。 |
| `Section` | `string?` | `null` | 脱离 `SidebarSection` 使用时的可选分组名称元信息。 |
| `Children` | `IReadOnlyList<BlockNavItem>?` | `null` | 可选子页面集合，展开态下点击父行可切换显示。 |

### `SelectOption` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 绑定到顶部工作区 `Select` 值的唯一标识。 |
| `Label` | `string` | `—` | 工作区显示名称，呈现在选择器按钮与下拉菜单中。 |
| `Description` | `string?` | `null` | 显示在下拉选项标题下方的辅助说明（如 `"Pro · 14 seats"`）。 |
| `Icon` | `SvgDocument?` | `null` | 显示在下拉选项名称旁的可选图标。 |
| `IsEnabled` | `bool` | `true` | 控制该工作区选项是否可选（为 `false` 时置灰禁用）。 |

## 相关组件

- [文档侧边栏](/arc/docs-sidebar)：带版本切换、实时过滤与可折叠章节的产品文档侧边栏。
- [收件箱侧边栏](/arc/inbox-sidebar)：带撰写按钮、未读数、彩色标签与存储条的邮件侧边栏。
- [页头](/arc/page-header)：包含面包屑、快捷操作与滚动计数标签页的项目页头。
- [命令面板](/arc/command-palette)：面向键盘的全局动作与页面搜索面板。
- [抽屉](/arc/drawer)：在窄屏视口中承载滑动导航的抽屉容器。
- [树形视图](/arc/tree-view)：支持多层深度嵌套文件夹或文件结构的树控件。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/Sidebar.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
