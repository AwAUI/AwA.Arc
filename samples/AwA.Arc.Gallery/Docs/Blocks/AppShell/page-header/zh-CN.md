---
title: "页头 (PageHeader)"
summary: "包含面包屑、标题状态、紧凑模式切换、快捷操作与带滚动数字计数标签页的项目页头组件。"
---

<Demo name="Page header" />

## 何时使用

`PageHeader` 是项目、代码仓库或工作区详情页的顶部框架组件。它整合了面包屑路径、主标题与状态徽章、可选副标题、快捷操作栏（紧凑/展开切换、星标切换与新建主操作），以及底部带 `AnimatedCounter` 滚动数字计数的分段标签行。

- **项目或仓库概览页**：展示 `"Workspace / Core Platform / Arc Design System"` 面包屑、`"v2.4 Live"` 状态点徽章、星标切换、`"New issue"` 操作与多视图标签页（`Overview`、`Issues`、`Releases`、`Contributors`、`Settings`）。
- **租户或工作区详情控制台**：在页面顶部稳定呈现记录名称与状态，并支持在紧凑与展开密度之间一键切换。
- **计数实时更新的记录标签栏**：通过 `SectionTabs` 结合 `AnimatedCounter`（`UseRollingDigits = true`），在新增问题或任务时平滑滚动更新角标数字。

## 何时不用

- **跨模块的全局应用导航**：请使用 [侧边栏](/arc/sidebar) 或 [文档侧边栏](/arc/docs-sidebar)。
- **卡片或弹窗内无需面包屑与操作栏的纯选项卡切换**：请使用 [选项卡](/arc/tabs)。
- **仅需展示层级路径而无标题、标签与操作**：请单独使用 [面包屑](/arc/breadcrumb)。
- **数据表格上方的筛选工具栏**：请使用配合 [表格](/arc/table) 的 [筛选工具栏](/arc/filter-toolbar)。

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

<PageHeader Title="账单服务"
            Subtitle="发票记录、付款方式与 Webhook 投递监控。"
            Breadcrumbs="@_crumbs"
            SectionTabs="@_tabs"
            TabChanged="@OnTabChanged" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

IReadOnlyList<PageHeader.HeaderTab> tabs =
[
    new("overview", "概览", 0),
    new("issues", "问题", 18),
    new("releases", "发布", 6),
    new("settings", "设置", 0),
];

var header = new PageHeader
{
    Breadcrumbs = ["工作区", "核心平台", "Arc Design System"],
    Title = "Arc Design System",
    Subtitle = "面向 AwAUI 的跨平台 UI 基础组件、设计令牌与应用区块库。",
    SectionTabs = tabs,
    TabChanged = tabId => SwitchTab(tabId),
};
```

## 结构与状态

### 结构组成

1. **面包屑栏**：以 `ChevronRight` 图标分隔渲染 `Breadcrumbs`，末级路径使用 `text-foreground` 强调；切换到紧凑模式时自动隐藏。
2. **标题与状态行**：展示 `Title`（展开态 `text-xl`、紧凑态 `text-base`）、`"v2.4 Live"` 成功状态点徽章（`BadgeVariant.Success`）以及最大宽度 `max-w-xl` 的 `Subtitle`（紧凑态隐藏）。
3. **操作按钮组**：依次排列 `"Compact"` / `"Expand"` 幽灵密度切换按钮、`"Starred"` / `"Star"` 次要切换按钮，以及 `"New issue"` 主操作按钮。
4. **分段标签栏与尾部插槽**：将每个 `HeaderTab` 渲染为带 `border-b-2` 激活底线的 `<button type="button">`，`Count > 0` 时附加 `AnimatedCounter` 计数胶囊；右侧尾部默认展示 `AvatarGroup`（`Max = 3`），执行星标或新建操作时会临时展示操作提示（如 `"Created issue #19"`、`"Starred project"`、`"Removed star"`），`2.4s` 后自动恢复贡献者头像组。

### 紧凑模式与实时计数

- 点击 `"Compact"` / `"Expand"` 会隐藏面包屑与 `Subtitle`，将 `Title` 从 `text-xl` 缩小为 `text-base` 并收紧纵向内边距（由 `py-3.5` 收紧至 `py-3`）。
- 点击 `"New issue"` 会使 `"issues"` 标签计数加 1，自动切换选中 `"issues"` 标签页，并在尾部展示持续 `2400ms` 的临时操作提示（同步通过 `BlockAnnouncer` 播报，组件卸载时自动清理定时器）。

### 组合与通用属性

所有 AwA.Arc 区块共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到 `arc-block-page-header` 卡片根容器，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`TabChanged` 采用标准 `Action<string>?` 委托回调。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 标签页角标通过 `AnimatedCounter`（`UseRollingDigits = true`）实现数字逐位滚动更新，同时标签底部边框通过 `transition-colors` 平滑切换颜色。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放数字滚动与边框过渡动画；**Reduced** 回退为无纵向滚动位移的简洁过渡；**Off** 立即切换至目标状态。

## 无障碍与键盘

- 分段标签与头部操作按钮均渲染为原生 `<button type="button">`，可通过 `Tab` / `Shift+Tab` 顺序聚焦，并用 `Enter` / `Space` 激活。
- 装饰性图标（`ChevronRight`、`Star`、`Plus`、`Maximize2`、`Minimize2`）通过 `BlockParts.Glyph` 自动标记 `aria-hidden="true"`；`BlockAnnouncer` 实时区域（`role="status"`、`aria-live="polite"`）会播报星标与新建问题通知。
- 当同一视图包含多个页头时，建议通过 `Rest` 为根容器补充具有区分度的 `aria-label`。

## API 参考

`PageHeader` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Breadcrumbs` | `IReadOnlyList<string>` | `3 items` | 展开模式下显示在标题上方的有序路径名称列表。 |
| `Title` | `string` | `"Arc Design System"` | 页头主标题文本。 |
| `Subtitle` | `string` | `"Cross-platform UI primitives, tokens, and application blocks for AwAUI."` | 展开模式下显示在标题下方的副标题说明。 |
| `SectionTabs` | `IReadOnlyList<HeaderTab>` | `5 items` | 页头底部带可选滚动计数角标的视图标签列表。 |
| `TabChanged` | `Action<string>?` | `null` | 点击分段标签时触发，传入所选 `HeaderTab.Id`。 |
| `Class` | `string?` | `null` | 合并到组件根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `HeaderTab` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 标签唯一标识符，选中时传递给 `TabChanged`。 |
| `Label` | `string` | `—` | 标签按钮显示的文字名称。 |
| `Count` | `int` | `—` | 大于 `0` 时以 `AnimatedCounter` 胶囊展示的计数数值。 |

## 相关组件

- [侧边栏](/arc/sidebar)：用于跨应用模块跳转的全局工作区导航。
- [选项卡](/arc/tabs)：无需面包屑与操作栏的独立卡片内标签页切换。
- [面包屑](/arc/breadcrumb)：不包含标签页与操作按钮的轻量级路径指示器。
- [头像组](/arc/avatar-group)：用于页头标签栏右侧槽位的贡献者头像堆叠组件。
- [动态计数器](/arc/animated-counter)：标签角标内部使用的数字滚动动画组件。
- [命令面板](/arc/command-palette)：面向键盘的跨页面快速跳转与命令面板。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/PageHeader.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
