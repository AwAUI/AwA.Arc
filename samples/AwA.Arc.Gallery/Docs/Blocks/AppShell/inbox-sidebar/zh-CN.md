---
title: "收件箱侧边栏 (InboxSidebar)"
summary: "带有撰写按钮、未读计数文件夹、彩色标签与存储用量条的邮件侧边栏；点击折叠按钮或按 [ 键可弹簧收起为带工具提示的 64px 图标栏。"
---

<Demo name="Inbox sidebar" />

## 何时使用

`InboxSidebar` 是邮件客户端、团队共享收件箱或工单分拣工作台的左侧导航栏。顶部提供 `Primary` 风格的撰写（Compose）按钮与折叠开关，下方依次排列带未读数量的邮件文件夹、彩色标签筛选列表以及展示邮箱存储空间的 `UsageMeter`。点击折叠按钮或按下 `[` 键时，侧边栏会在 `256px` 展开态与带右侧提示的 `64px` 图标窄栏之间以物理弹簧平滑切换。

- **邮件客户端与共享收件箱**：让用户一键切换 `Inbox`、`Starred`、`Sent`、`Drafts`、`Archive` 与 `Trash`，随时掌握未读计数。
- **客服台与工单队列**：将 `Folders` 映射为待办队列，将 `Labels` 映射为带语义圆点颜色的分类标签（如 `Customers`、`Billing`、`Releases`、`Security`）。
- **分栏阅读消息工作区**：键盘用户可随时按 `[` 将侧边栏折叠为 `64px` 窄栏以腾出阅读空间，同时保留未读圆点提醒与撰写入口。

## 何时不用

- **无撰写动作与存储计量的一般工作区导航**：请使用 [侧边栏](/arc/sidebar)，它提供工作区下拉切换与嵌套子页面。
- **带版本切换与全文标题搜索的产品文档站**：请使用 [文档侧边栏](/arc/docs-sidebar)。
- **对多封选中邮件执行批量打标、归档或删除**：请在邮件列表下方搭配 [选择工具栏](/arc/selection-toolbar)，并使用 [通知中心](/arc/notification-center) 承载系统提醒。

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

<InboxSidebar Folders="@_folders"
              Labels="@_labels"
              StorageUsedGb="11.4"
              StorageTotalGb="15.0"
              FolderSelected="@OnSelectFolder"
              OnCompose="@OpenComposer" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<InboxSidebar.MailFolder> folders =
[
    new("inbox", "收件箱", ArcIcons.Inbox, 12),
    new("starred", "星标邮件", ArcIcons.Star, 2),
    new("sent", "已发送", ArcIcons.Send, 0),
    new("drafts", "草稿箱", ArcIcons.SquarePen, 3),
];

IReadOnlyList<InboxSidebar.MailLabel> labels =
[
    new("lbl-customers", "客户", "bg-accent", 9),
    new("lbl-billing", "账单", "bg-warning", 4),
    new("lbl-releases", "发布", "bg-success", 6),
];

var inboxSidebar = new InboxSidebar
{
    Folders = folders,
    Labels = labels,
    StorageUsedGb = 11.4,
    StorageTotalGb = 15.0,
    FolderSelected = id => LoadMailboxView(id),
    OnCompose = () => ShowComposeModal(),
};
```

### 禁用 `[` 快捷键

`IsShortcutEnabled` 默认为 `true`，按 `[` 键即可折叠或展开图标窄栏。当同一页面嵌入多个侧边栏，或宿主应用已为 `[` 绑定了自定义操作时，可将其设为 `false`：

```xml
<InboxSidebar IsShortcutEnabled="false"
              Folders="@_folders"
              Labels="@_labels" />
```

## 结构与状态

### 结构组成

1. **顶部操作栏**：包含 `Primary` 按钮 `"Compose"`（带 `SquarePen` 图标与 `aria-label="Compose"`）以及 `PanelLeft` 折叠开关。收起为 `64px` 窄栏时，顶栏高度从 `61px` 平滑过渡到 `105px`，使撰写按钮顺滑落到折叠开关正下方并居中对齐。
2. **文件夹列表**（`Folders`）：每个 `MailFolder` 渲染为 `SidebarParts.Row`，包含 `16px` 图标、截断标签以及 `UnreadCount > 0` 时的等宽数字徽标；折叠为窄栏时，数字收敛为图标右上角 `6px` 圆点，并在悬停时显示 `"<Label> · <Count>"` 右侧提示。
3. **标签分组**（`Labels`）：以可折叠为 `1px` 分割线的 `"Labels"` 标题开头，每个 `MailLabel` 显示 `10px` 彩色圆点（`DotClass`）、`Name` 和条目 `Count`。
4. **存储空间条与状态栏**：包裹在 `ArcSpringDisclosure`（`ArcSpring.Quick`）中，随侧边栏折叠平滑收起；展示 `UsageMeter`（`"Mailbox storage"`，以 `"GB"` 为单位显示 `StorageUsedGb` / `StorageTotalGb`）以及底部状态提示条。

### 交互行为

- **撰写操作**：点击 `"Compose"` 会使 `"drafts"` 草稿计数加 1，更新底部状态条为 `"New draft created"`，通过 `BlockAnnouncer` 播报，并回调 `OnCompose`。
- **折叠状态属性（`data-state`）**：根容器同步更新 `data-state="expanded"` 或 `"collapsed"`，并在收起静止态内联锁定 `width: 64px;`，避免外部宽度工具类撑开窄栏。

### 组合与通用属性

所有 AwA.Arc 区块共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到 `arc-block-inbox-sidebar` 根容器（展开时默认 `w-64`），`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`FolderSelected` 与 `OnCompose` 为标准 C# 委托回调。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **宽度弹簧过渡**：`SidebarFold` 通过 `MotionValue` 配合 `ArcSpring.Quick` 在测量宽度（默认 `256px`）与 `64px` 窄栏之间平滑驱动根容器宽度，全程不重建列表行节点。
- **协同收起过渡**：`.arc-app-fold-fade` 在宽度弹簧前 `120ms` 内淡出文字与计数，`.arc-app-fold-size` 与 `.arc-app-fold-label` 在 `471ms`（`--ease-arc-quick`）内过渡顶栏高度与撰写按钮标签宽度，`.arc-app-fold-dot` 在 `200ms` 内缩放计数圆点，同时 `ArcSpringDisclosure` 收起存储用量条。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放完整弹簧与过渡动画；**Reduced** 仅保留 `120ms` 透明度渐隐而移除尺寸动画；**Off** 立即切换至终态。

## 无障碍与键盘

- 折叠开关设置 `aria-label`（`"Collapse sidebar"` / `"Expand sidebar"`）、`aria-expanded` 与 `aria-keyshortcuts="["`；撰写按钮设置 `aria-label="Compose"`，确保在图标窄栏状态下仍可被屏幕阅读器识别。
- 所有文件夹与标签行均渲染为 `<button type="button">`，维护 `aria-current="page" | "false"` 与 `focus-visible:ring-2` 焦点环，折叠态下自动启用右侧 `Tooltip`。
- `BlockAnnouncer` 实时区域会在操作后播报 `"New draft created"`、`"Opened <Folder>"` 或 `"Filtered by <Label>"`。

| 按键 | 操作 |
| --- | --- |
| `[` | 在 `IsShortcutEnabled` 为 `true`（默认）时，于非文本输入、`contenteditable`、对话框、菜单或列表框的任意焦点位置切换 `256px` 展开态与 `64px` 图标窄栏；设为 `false` 后不再响应 `[`。 |
| `Tab` / `Shift+Tab` | 在撰写按钮、折叠开关、文件夹行与标签行之间移动键盘焦点。 |
| `Enter` / `Space` | 激活当前聚焦的文件夹、标签、撰写按钮或折叠开关。 |

## API 参考

`InboxSidebar` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Folders` | `IReadOnlyList<MailFolder>` | `6 items` | 渲染在主导航区并带有未读数徽标的邮件文件夹列表。 |
| `Labels` | `IReadOnlyList<MailLabel>` | `4 items` | 渲染在文件夹下方的彩色分类标签列表。 |
| `StorageUsedGb` | `double` | `11.4` | 已使用的邮箱存储容量（GB），传递给 `UsageMeter.Used`。 |
| `StorageTotalGb` | `double` | `15` | 邮箱总存储配额（GB），传递给 `UsageMeter.Total`。 |
| `IsShortcutEnabled` | `bool` | `true` | 是否响应 `[` 键盘快捷键来折叠或展开侧边栏；设为 `false` 可停用 `[` 监听，适用于多侧边栏共存或宿主应用自定义 `[` 快捷键的场景。 |
| `FolderSelected` | `Action<string>?` | `null` | 点击文件夹或标签时触发，传入选中的 `MailFolder.Id` 或 `MailLabel.Id`。 |
| `OnCompose` | `Action?` | `null` | 点击 `"Compose"` 按钮时触发的回调。 |
| `Class` | `string?` | `null` | 合并到组件根容器（展开时默认 `w-64`）的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `MailFolder` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 文件夹唯一标识符，选中时传递给 `FolderSelected`（`"drafts"` 还会同步递增撰写计数）。 |
| `Label` | `string` | `—` | 文件夹名称，同时用于展开行文本与窄栏工具提示。 |
| `Icon` | `SvgDocument` | `—` | `16px` 行首图标，折叠至 `64px` 窄栏时保持居中显示。 |
| `UnreadCount` | `int` | `—` | 未读消息数量（为 `0` 时隐藏徽标与窄栏圆点）。 |

### `MailLabel` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 标签唯一标识符，选中时传递给 `FolderSelected`。 |
| `Name` | `string` | `—` | 标签名称，显示在彩色圆点旁及窄栏工具提示中。 |
| `DotClass` | `string` | `—` | 控制 `10px` 彩色圆点背景色的 Tailwind/Arc 工具类（如 `"bg-accent"`、`"bg-warning"`）。 |
| `Count` | `int` | `—` | 该标签下的条目数量，显示在行尾及窄栏工具提示中。 |

## 相关组件

- [侧边栏](/arc/sidebar)：带工作区切换、嵌套子页面与 `64px` 图标窄栏的通用工作区导航。
- [文档侧边栏](/arc/docs-sidebar)：带版本切换、实时搜索与可折叠分组的文档导航栏。
- [通知中心](/arc/notification-center)：带全部/未读/提及筛选与已读切换的通知面板。
- [选择工具栏](/arc/selection-toolbar)：用于对列表选中项执行打标、归档或删除的浮动工具栏。
- [用量条](/arc/usage-meter)：嵌入在展开态页脚中的配额进度组件。
- [提示框](/arc/tooltip)：折叠态 `64px` 窄栏下在行右侧展示的文字提示。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/InboxSidebar.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
