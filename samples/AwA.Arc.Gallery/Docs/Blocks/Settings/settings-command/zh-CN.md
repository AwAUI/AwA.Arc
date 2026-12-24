---
title: "设置命令面板"
summary: "通过一个搜索框实时筛选任意设置项并原地调整：切换开关、轮换选项与触发操作全部即时生效。"
---

<Demo name="Settings command" />

## 何时使用

`SettingsCommand` 在 `max-w-2xl` 的 `BlockParts.Shell` 面板（`arc-block-settings-command`）中提供实时可搜索的快捷设置列表。用户只需在顶部 `SearchField` 输入关键词，即可跨标题、分类与描述实时过滤并高亮匹配文本（`AppBlockHelpers.HighlightText`），同时在每行右侧直接翻转开关、循环切换多值选项或触发维护操作，无需逐层翻找设置页面。

- **快捷偏好设置面板（`⌘,` / `Ctrl+,`）**：配合 [Dialog](/arc/dialog) 或快捷浮层使用，方便用户直接搜索 `"Color theme"`、`"Interface density"` 或 `"Reduced motion"` 并即时生效。
- **即时生效的通知与摘要控制**：直接在列表内切换 `"Desktop notifications"` 或轮换 `"Email digest cadence"`（`Daily`、`Weekly`、`Never`），底部状态栏会实时反馈变更结果（`"{Title} set to On"` / `"{Title} cycled to {Choice}"`）。
- **高频导出与缓存清理入口**：将 `"Export workspace data"`（`Export`）和 `"Clear local cache"`（`Clear`）等工具操作与常规外观设置收拢在同一检索面板中。

## 何时不用

- **需要完整表单、输入校验或统一保存/重置栏的设置**：请使用 [Settings page](/arc/settings-page)。
- **包含大量选项或需要自由文本输入的字段**：请在设置表单中使用 [Select](/arc/select)、[Combobox](/arc/combobox) 或 [Input](/arc/input)。
- **按事件与渠道配置的通知路由矩阵**：请使用 [Notification preferences](/arc/notification-preferences)。
- **用于应用页面跳转或通用业务指令的搜索**：请使用 [Command palette](/arc/command-palette)。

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

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<SettingsCommand Class="mx-auto" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var settingsCommand = new SettingsCommand
{
    Class = "mx-auto",
};
```

### 结构与交互流程

1. **顶部标题栏（`BlockParts.HeaderBar`）**：展示 `ArcIcons.Settings` 图标、`"Quick settings"` 标题、`"Find and adjust any preference without leaving your workflow"` 副标题，以及右侧 `SearchField`（占位 `"Filter settings..."`、`Size = ControlSize.Small`、`ShortcutHint = "⌘,"`、`Class = "w-56"`）。
2. **实时过滤设置行（`arc-app-row`）**：
   - 每条 `SettingItem` 展示 `32px` 图标容器、标题、分类 `Badge` 以及单行截断描述；命中搜索词的片段会通过 `AppBlockHelpers.HighlightText` 以强调色高亮。
   - **按 `SettingKind` 渲染行内控件**：
     - `SettingKind.Toggle`：渲染 `Switch` 开关（如 `"Reduced motion"`、`"Desktop notifications"`）。
     - `SettingKind.Choice`：渲染带 `ArcIcons.ChevronsUpDown` 图标的次要按钮，点击按 `Choices` 数组循环切换（如 `"Color theme"`、`"Interface density"`、`"Email digest cadence"`）。
     - `SettingKind.Action`：渲染次要操作按钮（`ActionLabel ?? "Run"`，如 `"Export"`、`"Clear"`）。
3. **无匹配空状态**：当过滤结果为空时，渲染 `EmptyState`（`ArcIcons.Search`、`"No matching settings"`、`"Try \"theme\", \"motion\", or \"export\"."`）。
4. **底部状态栏与播报**：显示最近一次操作状态（默认显示 `"{count} settings shown"`）与 `"Changes apply immediately"` 提示，并同步更新 `BlockAnnouncer`。

### 设计令牌

本区块及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-text-muted`, `--arc-text-secondary`

## 动效

- `SettingsCommand` 通过 `.arc-app-row`（`arc-blocks-app.css` 中 `140ms var(--ease-arc-standard)` 的背景与边框过渡）、`Switch`、`SearchField` 与 `Button` 响应 `ArcThemeManager.MotionLevel`：**Full** 启用行悬停与开关滑块动画；**Reduced** 将行悬停过渡简化为 `120ms` 淡变；**Off** 立即禁用全部过渡。

## 无障碍与键盘

- **礼貌实时播报**：每次切换开关、轮换选项或触发命令按钮时，除底部状态文本外，`BlockAnnouncer`（`role="status"`、`aria-live="polite"`）也会同步播报当前结果。
- **高对比度命中高亮与空状态提示**：搜索匹配片段在不破坏分类上下文的前提下以主题强调色高亮，无结果时给出清晰的关键词提示。
- **键盘导航**：焦点位于面板内时按下 `⌘,`（`Meta+,`）或 `Ctrl+,` 可直接聚焦顶部 `SearchField` 输入框。`Tab` / `Shift+Tab` 在顶部 `SearchField`（带有 `⌘,` 快捷键徽章提示）与各筛选结果行的 `Switch` / `Button` 之间顺序移动；`Space` 或 `Enter` 激活当前焦点控件。

## API 参考

`SettingsCommand` 的公开属性（继承 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器外壳上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根渲染元素的未匹配特性集合。 |

## 配套类型

### `SettingsCommand.SettingKind`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Toggle` | `0` | 布尔偏好设置，渲染为行内 `Switch` 开关。 |
| `Choice` | `1` | 多选项偏好设置，渲染为点击循环切换 `Choices` 的次要 `Button`。 |
| `Action` | `2` | 即时执行的操作项，渲染为显示 `ActionLabel` 的次要 `Button`。 |

### `SettingsCommand.SettingItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 设置行与控件键的唯一标识。 |
| `Title` | `string` | `—` | 显示在行内并参与搜索匹配的设置标题。 |
| `Category` | `string` | `—` | 分类徽章文本（如 `"Appearance"`、`"Notifications"`），同样参与搜索过滤。 |
| `Description` | `string` | `—` | 标题下方的单行说明文本，同样参与搜索过滤。 |
| `Kind` | `SettingKind` | `—` | 决定该行渲染 `Switch`、选项轮换 `Button` 还是操作 `Button`。 |
| `Icon` | `SvgDocument` | `—` | 渲染在 `32px` 图标块内的 `ArcIcons` 矢量图标。 |
| `BoolValue` | `bool` | `false` | `SettingKind.Toggle` 类型的初始开关状态。 |
| `Choices` | `string[]?` | `null` | `SettingKind.Choice` 类型的有序可选值数组。 |
| `ChoiceIndex` | `int` | `0` | `SettingKind.Choice` 类型当前选中的选项索引。 |
| `ActionLabel` | `string?` | `null` | `SettingKind.Action` 类型的按钮文案（为 `null` 时回退为 `"Run"`）。 |

## 相关组件

- [Settings page](/arc/settings-page)：带左侧导航栏与统一保存/重置条的多分区设置页外壳。
- [Command palette](/arc/command-palette)：面向页面导航与全局操作指令的命令面板。
- [Notification preferences](/arc/notification-preferences)：支持按项目覆盖的事件-渠道通知路由矩阵。
- [Security settings](/arc/security-settings)：包含安全评分、在线改密、两步验证与设备会话管理的安全面板。
- [Search field](/arc/search-field)：顶部栏所用的带快捷键提示搜索框原语。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Settings/SettingsCommand.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
