---
title: "命令面板 (CommandPalette)"
summary: "键盘驱动的完整操作面板，支持实时搜索高亮、分组列表、最近命令胶囊与快捷键标识。"
---

<Demo name="Command palette" />

## 何时使用

`CommandPalette` 是一个自包含的键盘驱动命令面板，将页面导航与工作区操作收拢到同一个可搜索卡片中。用户在顶部 `SearchField` 输入几个字符即可实时过滤分组命令并高亮匹配子串，通过最近执行胶囊快速复用高频操作，并用 `Enter` 或点击立即执行当前高亮项。

- **大型管理控制台导航**：在包含数十个路由的多模块工作台中，运营或开发人员只需输入简短关键字（如 `"settings"` 或 `"webhook"`）即可直达目标页面，无需在深层侧边栏中逐级展开。
- **跨视图通用的高频操作**：将 `"Create new document"`、`"Invite teammate"` 或 `"Manage API keys"` 等通用动作集中在统一入口中，无论停留在哪个页面都能一致触达。
- **快捷键学习与效率工作流**：每个 `CommandEntry` 都会在行尾展示 `⌘` 与快捷键徽标（如 `⌘N`、`⌘K`、`⌘T`），让用户在检索命令的同时逐步记住对应按键。
- **带即时执行反馈的操作台**：命令触发后，底部状态栏会显示执行结果（`"Ran: ..."`），通过 `BlockAnnouncer` 播报无障碍提示，并将该命令提升至最多 4 个槽位的最近使用胶囊栏。

## 何时不用

- **带分面筛选、日期范围、排序与详情面板的工作区检索**：请使用 [搜索结果](/arc/search-results)，它提供分类计数、排序选择、可移除筛选标签和右侧详情面板。
- **页头或工具栏中仅用于过滤当前列表的紧凑搜索框**：请使用 [展开式搜索](/arc/expanding-search) 或 [搜索框](/arc/search-field)。
- **表单中选择某个字段值**：请使用 [组合框](/arc/combobox) 或 [选择器](/arc/select)；命令面板用于触发动作，而非保存表单字段状态。
- **针对单行或单个对象的上下文操作**：请使用锚定在目标行上的 [下拉菜单](/arc/dropdown-menu) 或 [右键菜单](/arc/context-menu)。
- **执行前需要二次确认或填写多项参数的破坏性操作**：请使用 [对话框](/arc/dialog)，确保用户在提交前能完整阅读风险提示。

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

<CommandPalette Placeholder="搜索工作区命令..."
                Commands="@_commands"
                OnExecute="@HandleCommand" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<CommandPalette.CommandEntry> commands =
[
    new("new-doc", "新建文档", "快捷操作", "在当前空间创建空白文档", "N", ArcIcons.FilePlus),
    new("invite-member", "邀请成员", "快捷操作", "通过邮件发送工作区邀请链接", "I", ArcIcons.Users),
    new("switch-theme", "切换深色主题", "偏好设置", "在浅色与深色外观间切换", "T", ArcIcons.SunMoon),
    new("api-keys", "管理 API 密钥", "开发者", "创建、查看或吊销访问令牌", "K", ArcIcons.Key),
];

var palette = new CommandPalette
{
    Placeholder = "输入命令或搜索...",
    Commands = commands,
    OnExecute = entry => NavigateOrRun(entry.Id),
};
```

## 结构与状态

### 结构组成

1. **顶部搜索行**：包含 `Search` 图标、`SearchField`（`ControlSize.Small`，带 `"⌘K"` `ShortcutHint`），每次输入都会实时刷新过滤结果并将高亮索引重置为 `0`。
2. **最近使用胶囊栏**：当查询为空且存在匹配的最近命令 ID 时显示，在 `"Recent"` 标签后渲染最多 4 个可点击的 `BlockParts.PillButton` 快捷胶囊。
3. **分组命令列表**：最大高度 `340px` 的可滚动列表，按 `CommandEntry.Group` 首次出现的顺序分组展示。每行包含可选 `28px` 图标徽章、经 `AppBlockHelpers.HighlightText` 高亮的 `Label`、可选单行 `Description` 以及右侧 `⌘` + `Shortcut` 键帽。
4. **空匹配状态**：当 `Label`、`Group` 和 `Description` 均未命中查询词时，居中展示搜索图标、`"No commands match \"...\""` 与检索关键词建议。
5. **底部状态栏**：左侧展示最近执行结果（带成功对勾的 `"Ran: <Label>"`）或 `↑ ↓ Navigate` / `↵ Run` 按键提示；右侧展示当前匹配命令总数与 `"Run selected"` 幽灵按钮。

### 过滤、最近记录与执行流

- **不区分大小写过滤**：组件会去除查询首尾空白，并按 `StringComparison.OrdinalIgnoreCase` 匹配 `Label`、`Group` 和 `Description`。
- **最近执行队列**：通过点击、`Enter` 或 `"Run selected"` 触发命令时，会将其 `Id` 置顶到最近列表（最多保留 4 个不重复项）、更新底部状态提示、通过 `BlockAnnouncer` 播报 `"Executed <Label>"`，并调用 `OnExecute`。
- **默认命令目录**：未传入自定义 `Commands` 时，内置 `Quick actions`、`Preferences`、`Navigation`、`Developer` 与 `Help` 共 8 条示例命令。

### 最佳实践

- **保持 `Id` 稳定**：最近使用胶囊通过 `CommandEntry.Id` 反查 `Commands` 列表，稳定的标识符可确保命令列表更新后最近记录依然准确。
- **使用“动词 + 对象”的简短标签**：如 `"Create new document"`、`"Inspect webhook logs"`，避免在单行描述与键帽旁出现截断。
- **把检索同义词放进 `Description`**：由于过滤同时覆盖 `Description`，在描述中补充关键场景词（如 `"Billing, security, and team controls"`）能明显提升命中率。

### 组合与通用属性

所有 AwA.Arc 区块共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到 `arc-block-command-palette` 卡片根容器（默认 `max-w-xl w-full`），`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`OnExecute` 采用标准 `Action<CommandEntry>?` 委托回调。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 命令列表行通过 `.arc-app-row` 在背景色与边框色变化时执行 `140ms`（`--ease-arc-standard`）平滑过渡，跟随指针悬停与键盘选中状态。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放标准过渡动效；**Reduced** 退化为 `120ms` 纯透明度渐变；**Off** 设置 `transition: none` 立即切换。

## 无障碍与键盘

- 命令列表行渲染为原生 `<button type="button">` 元素，内置 `BlockAnnouncer` 礼貌式实时区域（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在命令执行时播报结果。
- 如需在页面中将命令面板作为独立区域标识，可通过 `Rest` 为根容器补充 `aria-label`。

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` | 将高亮向下移动到下一条匹配命令，到达末尾时循环回到第一条。 |
| `ArrowUp` | 将高亮向上移动到上一条匹配命令，到达首条时循环回到最后一条。 |
| `Enter` | 执行当前高亮的命令并触发 `OnExecute`。 |

## API 参考

`CommandPalette` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Placeholder` | `string` | `"Type a command or search..."` | 搜索框为空时显示的占位提示文本。 |
| `Commands` | `IReadOnlyList<CommandEntry>` | `8 items` | 按 `Group` 分组并针对 `Label`、`Group`、`Description` 实时过滤的命令集合。 |
| `OnExecute` | `Action<CommandEntry>?` | `null` | 通过点击、`Enter` 或 `"Run selected"` 执行命令时触发，传入选中的 `CommandEntry`。 |
| `Class` | `string?` | `null` | 合并到组件根容器（默认 `max-w-xl w-full`）的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `CommandEntry` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 命令的唯一稳定标识，用于追踪与去重最近命令胶囊。 |
| `Label` | `string` | `—` | 行内主标题文本，匹配查询词时会自动高亮对应子串。 |
| `Group` | `string` | `—` | 分组标题名称（如 `"Quick actions"`、`"Developer"`），按首次出现顺序排列。 |
| `Description` | `string?` | `null` | 可选的单行辅助说明，显示在 `Label` 下方并参与搜索匹配。 |
| `Shortcut` | `string?` | `null` | 可选快捷键字母或符号，与 `⌘` 键帽一起渲染在行尾。 |
| `Icon` | `SvgDocument?` | `null` | 可选图标，渲染在行首 `28px` 图标框与最近使用胶囊中。 |

## 相关组件

- [搜索结果](/arc/search-results)：包含分类计数、日期范围、排序开关、可移除筛选标签与详情面板的完整工作区搜索页。
- [侧边栏](/arc/sidebar)：带工作区切换、分组、按高度展开的子页面与未读计数的工作区导航；点击按钮或按 `[` 键可弹簧收起为图标窄栏。
- [页头](/arc/page-header)：支持面包屑、紧凑模式切换及带滚动计数的分段标签页的项目页头。
- [通知中心](/arc/notification-center)：支持已读状态、分组与可展开详情的通知面板。
- [选择工具栏](/arc/selection-toolbar)：随列表选中项出现的底部浮动工具栏，包含计数、全选、批量操作与清除。
- [空状态集](/arc/empty-states)：带场景切换与恢复操作的四场景空状态展示块。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/CommandPalette.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
