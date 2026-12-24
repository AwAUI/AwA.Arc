---
title: "选择工具栏 (SelectionToolbar)"
summary: "当列表中有项目被勾选时出现的高对比度浮动批量操作栏，提供选中计数、全选/反选、打标、归档、删除与清除选择。"
---

<Demo name="Selection toolbar" />

## 何时使用

`SelectionToolbar` 将可勾选的任务列表（`SelectableRow`）与高对比度浮动批量操作栏结合在一起。只要有至少一行处于选中状态，底部便会出现带 `AnimatedCounter` 计数徽章的黑色浮条，提供 `"Select all"` / `"Deselect all"`、批量打标（`Tag`）、归档（`Archive`）、删除（`Delete`）与清除选择（`Clear`），并在底部即时显示操作结果与 `"Reset list"` 恢复入口。

- **迭代待办、问题追踪与文件清单**：让用户一次勾选多行任务或文件，批量设置优先级标签、归档已完成项或清理废弃条目。
- **收件箱与审核队列**：将安全的批量更新操作（`Secondary`）与不可逆的批量删除（`ButtonVariant.Danger`）在工具栏上清晰分隔。
- **管理后台批量作业**：通过动态滚动计数让操作人员在点击批量动作前明确知晓当前影响的条目数量。

## 何时不用

- **仅针对单条记录的快捷操作**：请直接在行内放置按钮或使用 [下拉菜单](/arc/dropdown-menu) / [右键菜单](/arc/context-menu)，无需先勾选再点工具栏。
- **不依赖选中状态的常驻页面工具栏**：请将全局动作放进 [页头](/arc/page-header) 或 [浮动按钮组](/arc/floating-button-group)。
- **需要多列对齐、排序与自定义选择栏的大型表格**：请使用 [数据网格](/arc/data-grid) 或 [表格](/arc/table)。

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

<SelectionToolbar Class="max-w-3xl w-full" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var toolbar = new SelectionToolbar
{
    Class = "max-w-3xl w-full",
};
```

## 结构与状态

### 结构组成

1. **顶部标题栏**：通过 `BlockParts.HeaderBar` 展示 `ListChecks` 图标、`"Sprint backlog"` 标题、当前活跃条目数副标题，以及用于恢复默认 5 条示例数据与初始选中项（`"r1"`、`"r3"`）的 `"Reset list"` 幽灵按钮。
2. **可多选任务列表**：每个未归档的 `SelectableRow` 渲染一个 `Checkbox`、任务 `Title`、`Owner` 负责人及行尾 `Tag` 徽章；被勾选的行会呈现浅强调底色（`bg-accent-subtle/25`）。
3. **空列表状态**：当所有行均被归档或删除时，居中显示 `EmptyState`（`Archive` 图标与 `"All items cleared"`）。
4. **浮动批量操作栏**：仅在 `selectedCount > 0` 时出现，采用高对比度反色容器（`bg-foreground text-background shadow-floating`），包含 `AnimatedCounter` 选中数徽章（`"2 selected"`）、`"Select all"` / `"Deselect all"` 切换按钮、`"Tag"`、`"Archive"`、危险态 `"Delete"` 与 `"Clear"` 按钮。
5. **底部状态反馈条**：在执行批量操作或重置后显示简短提示（如 `"Archived 2 item(s)"`），并同步写入 `BlockAnnouncer`。

### 批量操作行为

- **Tag**：将所有当前选中行的 `Tag` 更新为 `"Priority"`，同时保持勾选状态不变。
- **Archive**：将选中行标记为 `Archived = true` 并从活跃列表中隐藏，随后清空当前选择。
- **Delete**：从内部行集合中移除选中行，并清空当前选择。

### 组合与通用属性

所有 AwA.Arc 区块共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到 `arc-block-selection-toolbar` 卡片根容器，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 勾选状态变化时，列表行背景色通过 `.arc-app-row` 在 `140ms`（`--ease-arc-standard`）内平滑过渡，浮动栏中的选中数量徽章通过 `AnimatedCounter` 平滑滚动更新。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放行底色过渡与计数动画；**Reduced** 退化为 `120ms` 透明度渐隐；**Off** 立即切换至目标状态。

## 无障碍与键盘

- 每行的 `Checkbox` 与浮动工具栏中的 `Button` 均纳入标准 `Tab` / `Shift+Tab` 焦点顺序，可通过 `Space` 或 `Enter` 激活。
- 内置 `BlockAnnouncer` 实时区域（`role="status"`、`aria-live="polite"`）会在批量动作完成后播报反馈文案（如 `"Tagged 2 item(s) as Priority"`、`"Archived 2 item(s)"`、`"Deleted 2 item(s)"`、`"Restored sample items"`）。
- 当同一页面包含多个可选择列表时，请通过 `Rest` 为根容器补充具有区分度的 `aria-label`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `"Reset list"`、各行 `Checkbox` 以及浮动操作栏按钮（`Select all`、`Tag`、`Archive`、`Delete`、`Clear`）间移动焦点。 |
| `Space` | 勾选/取消勾选当前聚焦的 `Checkbox`，或触发当前聚焦的工具栏按钮。 |
| `Enter` | 激活当前聚焦的工具栏操作按钮。 |

## API 参考

`SelectionToolbar` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `SelectableRow` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 行唯一标识符，用于追踪选中集合。 |
| `Title` | `string` | `—` | 显示在复选框旁边的任务或记录标题。 |
| `Owner` | `string` | `—` | 显示在标题下方的负责人姓名。 |
| `Tag` | `string` | `—` | 显示在行尾的分类徽章文本（点击 `"Tag"` 后更新为 `"Priority"`）。 |
| `Archived` | `bool` | `false` | 为 `true` 时从活跃列表隐藏，直到点击 `"Reset list"` 恢复示例数据。 |

## 相关组件

- [浮动按钮组](/arc/floating-button-group)：不依赖行选中状态的悬浮工具胶囊组。
- [复选框](/arc/checkbox)：列表每行使用的多选基础控件。
- [表格](/arc/table)：面向多列结构化数据的完整表格组件。
- [数据网格](/arc/data-grid)：支持列排序与行选择的高密度数据网格。
- [收件箱侧边栏](/arc/inbox-sidebar)：常与批量消息处理搭配使用的邮件导航侧边栏。
- [页头](/arc/page-header)：用于承载与选择状态无关的常驻页面操作栏。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/SelectionToolbar.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
