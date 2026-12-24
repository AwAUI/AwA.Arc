---
title: "Glass menu 磨砂玻璃菜单"
summary: "具备弹簧滑动高亮胶囊、沿行追踪的指针柔光、字母快速定位及内联/弹出双模式的磨砂玻璃命令菜单。"
---

<Demo name="GlassMenu" />

## 何时使用

`GlassMenu` 是一套呈现于磨砂玻璃面板之上的命令菜单：它实时模糊并柔和着色后方背景，使菜单能够轻盈地悬浮在摄影图片、设计画布或多彩页头之上而不遮断背景层次。当指针移动或键盘切换焦点时，一块更通透的高亮玻璃胶囊会以干脆的弹簧从一行滑向另一行，内部的横向柔光亦紧随指针沿当前行滑动。组件同时支持页面内联（`IsInline = true`）与按钮触发的锚点弹出层（`IsInline = false`）。

- **画布与图片编辑器操作**：在设计画布或照片上方浮现排列、复制、成组或锁定等快捷操作。
- **媒体播放器浮层菜单**：在视频或图片集上提供保存、分享、删除等轻量指令。
- **玻璃工具栏中的“更多”菜单**：从玻璃卡片或浮动操作栏触发一组简短操作。

## 何时不用

- **多级子菜单或勾选列表**：磨砂玻璃适合精简命令组；需要嵌套子菜单或可勾选项时，请改用 [Dropdown menu](/arc/dropdown-menu)。
- **任意区域的鼠标右键菜单**：需要绑定右键上下文触发时，请使用 [Context menu](/arc/context-menu)。
- **表单字段选值**：菜单用于执行动作而非表单选值；表单下拉选择请使用 [Select](/arc/select)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Surfaces 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<GlassMenu IsInline="false"
           TriggerLabel="Arrange"
           Placement="GlassMenuPlacement.BottomCenter"
           Items="@arrangeItems"
           OnItemInvoked="HandleCommand" />
```

### C# 示例

```csharp
using AwA.Arc;
using AwA.Arc.Special;

var items = new[]
{
    GlassMenuItem.Header("Workspace"),
    new GlassMenuItem { Id = "duplicate", Label = "Duplicate", Icon = ArcIcons.Copy, Shortcut = "Ctrl+D" },
    new GlassMenuItem { Id = "share", Label = "Share", Icon = ArcIcons.Share },
    GlassMenuItem.Separator(),
    new GlassMenuItem { Id = "trash", Label = "Move to trash", Icon = ArcIcons.Trash2, IsDestructive = true },
};

var menu = new GlassMenu
{
    IsInline = true,
    MinWidth = 220f,
    Items = items,
    OnItemInvoked = item => Console.WriteLine($"执行命令: {item.Label}"),
};
```

### 内联模式、弹出层与数据驱动

- **内联与弹出切换**：`IsInline = true`（默认）将菜单直接嵌入页面布局；设为 `IsInline = false` 时渲染一个触发按钮（由 `TriggerLabel` 与 `TriggerVariant` 控制），点击后按 `Placement` 与 `AnchorGap`（默认 `8` px）弹出浮动玻璃面板。可通过 `IsOpen` / `DefaultOpen` / `OnOpenChanged` 控制状态，或调用 `OpenPopup()`、`ClosePopup()` 与 `TogglePopup()`。
- **分组、分隔线与快捷键徽标**：使用 `GlassMenuItem.Separator()` 插入分隔线，`GlassMenuItem.Header("...")` 创建分组标题，设置 `IsDestructive = true` 标记危险操作，传入 `Shortcut` 即可渲染半透明按键徽标（`ShowShortcutKeycaps = true`）。
- **字符串数据源**：省略 `Items` 时可直接传入 `ItemsSource`（`IEnumerable<string>`）快速生成纯文本命令列表。
- **光学回退模式**：`NoBackdrop = true` 关闭模糊并绘制高不透明度的半透明底色；`ReduceTransparency = true` 切换为带 1px 实线边框的不透明表面。

### 最佳实践

- 命令标签尽量以简短动词开头（如“Duplicate”、“Move to trash”），保持列表精炼易扫读。
- 要么所有行统一配备图标，要么全部不带图标，保证命令文案左侧垂直对齐。
- 危险或破坏性操作应放在菜单底部并用分隔线隔开，同时标记 `IsDestructive = true`。
- `Shortcut` 仅用于渲染视觉快捷键提示；全局快捷键响应需在应用键盘监听中单独绑定。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-btn-px-md`, `--arc-control-md`, `--arc-control-on`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **弹簧滑动高亮**：指针移动或键盘切换行时，高亮玻璃胶囊以灵敏弹簧（约 `0.26 s`）在行间滑移，内部的横向柔光随指针水平位置流畅游走。
- **弹出入场动效**：弹出模式下菜单在 `160 ms` 内从 `97%` 缩放与 `4 px` 位移淡入就位；悬停、滑移与光泽渲染全程零 DOM 节点重建。
- **动效等级支持**：遵循 `ArcThemeManager.MotionLevel` — **Full** 启用高亮滑移、行内柔光与面板光泽；**Reduced** 改为淡入淡出并立即移位；**Off** 立即切换且关闭柔光与光泽。

## 无障碍与键盘

- 菜单主体暴露 `role="menu"`，命令项暴露 `role="menuitem"`，分隔线暴露 `role="separator"`，分组标题暴露 `role="presentation"`。
- 弹出模式下触发按钮带有 `aria-haspopup="menu"` 与 `aria-expanded`，点击空白关闭遮罩层标记为 `aria-hidden="true"`。
- 禁用行（`IsEnabled = false`）与分组标题会在键盘导航中自动跳过，且支持输入首字母快速跳转对应命令（typeahead）。

### 键盘操作

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` / `ArrowUp` | 将高亮移至下一条或上一条启用命令（循环）；在关闭的触发按钮上按 `ArrowDown` 会展开菜单并聚焦首项。 |
| `Home` / `End` | 跳至第一条或最后一条启用命令。 |
| `Enter` / `Space` | 执行当前高亮命令（在触发按钮上则打开菜单）。 |
| `A`–`Z` / `0`–`9` | 键入字符快速跳转至下一条以该字符开头的启用命令。 |
| `Escape` | 关闭打开的弹出菜单并将焦点返回触发按钮。 |
| `Tab` / `Shift+Tab` | 移入或移出菜单焦点。 |

## API 参考

`GlassMenu` 的公开属性、方法与回调：

| 属性 / 方法 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<GlassMenuItem>?` | `null` | 菜单命令、分组标题与分隔线集合；为 `null` 时展示内置 6 条示例命令。 |
| `ItemsSource` | `IEnumerable<string>?` | `null` | 未传入 `Items` 时用于自动生成文本命令行的字符串数据源。 |
| `IsInline` | `bool` | `true` | 为 `true` 时在页面内联渲染；为 `false` 时渲染触发按钮及浮动弹出菜单。 |
| `IsOpen` | `bool?` | `null` | `IsInline` 为 `false` 时弹出菜单的受控展开状态。 |
| `DefaultOpen` | `bool` | `false` | 非受控弹出模式下的初始展开状态。 |
| `TriggerLabel` | `string` | `"Actions"` | `IsInline` 为 `false` 时触发按钮显示的文字。 |
| `TriggerVariant` | `ButtonVariant` | `Secondary` | 弹出触发按钮的视觉变体。 |
| `Placement` | `GlassMenuPlacement` | `BottomStart` | 浮动菜单相对触发按钮的弹出方位。 |
| `AnchorGap` | `double` | `8` | 触发按钮与浮动菜单之间的垂直间距（像素）。 |
| `LightDismiss` | `bool` | `true` | 点击弹出菜单外部区域时是否自动关闭菜单。 |
| `MinWidth` | `float` | `220` | 菜单面板最小宽度（像素）。 |
| `Width` | `float?` | `null` | 可选的菜单面板固定宽度（像素）。 |
| `CornerRadius` | `double?` | `null` | 可选外圆角覆盖（像素；默认随主题按 `20 px` 缩放）。 |
| `BlurRadius` | `double` | `22` | 合成器背景模糊半径（像素）。 |
| `SheenIntensity` | `double` | `1` | 指针光泽与边缘高光强度系数（`0..1`）。 |
| `NoBackdrop` | `bool` | `false` | 为 `true` 时关闭背景模糊，改用较高不透明度的半透明回退底色。 |
| `ReduceTransparency` | `bool` | `false` | 为 `true` 时渲染带 1px 实线边框与纯色高亮的不透明面板，关闭模糊与光泽。 |
| `ShowShortcutKeycaps` | `bool` | `true` | 是否将 `Shortcut` 渲染为半透明按键帽徽标。 |
| `DefaultHighlightedIndex` | `int?` | `null` | 可选的初始高亮行索引。 |
| `OnItemInvoked` | `Action<GlassMenuItem>?` | `null` | 用户激活某条命令时触发。 |
| `OnOpenChanged` | `Action<bool>?` | `null` | 弹出菜单展开/收起状态变化时触发。 |
| `HighlightedIndex` / `HighlightedItem` | `int` / `GlassMenuItem?` | `-1` / `null` | 只读属性：当前高亮行的索引与命令对象。 |
| `IsMenuOpen` / `IsFrosted` / `IsSolid` | `bool` | `—` | 只读属性：弹出状态、是否处于磨砂模式及是否处于实色不透明模式。 |
| `Class` | `string?` | `null` | 合并到根元素的额外 CSS 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性字典。 |
| `OpenPopup(focusFirstItem)` / `ClosePopup(returnFocus)` / `TogglePopup(focusFirstItem)` | `void` | `—` | 在弹出模式下命令式打开、关闭或切换菜单状态。 |

## 配套类型

### `GlassMenuItem`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 命令行的稳定标识符。 |
| `Label` | `string` | `""` | 显示在界面上的命令文字或分组标题。 |
| `Icon` | `SvgDocument?` | `null` | 可选行首矢量图标（如 `ArcIcons.Copy`）。 |
| `Shortcut` | `string?` | `null` | 可选快捷键提示文字，渲染为半透明按键帽（如 `"Ctrl+D"`）。 |
| `IsDestructive` | `bool` | `false` | 为 `true` 时采用危险操作前景色与悬停高亮。 |
| `IsSeparator` | `bool` | `false` | 为 `true` 时渲染为水平分隔线（可用 `GlassMenuItem.Separator()` 创建）。 |
| `IsHeader` | `bool` | `false` | 为 `true` 时渲染为不可交互的分组标题（可用 `GlassMenuItem.Header(label)` 创建）。 |
| `IsEnabled` | `bool` | `true` | 该命令行是否允许高亮与激活。 |
| `Data` | `object?` | `null` | 关联到此行的任意业务数据（使用 `ItemsSource` 时自动填充）。 |
| `OnClick` | `Action?` | `null` | 当前命令被激活时触发的单项回调。 |

### `GlassMenuPlacement`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `BottomStart` | `0` | 在触发按钮下方弹出，左边缘对齐按钮起始边（默认）。 |
| `BottomCenter` | `1` | 在触发按钮下方弹出，水平居中对齐。 |
| `BottomEnd` | `2` | 在触发按钮下方弹出，右边缘对齐按钮末尾边。 |
| `TopStart` | `3` | 在触发按钮上方弹出，左边缘对齐按钮起始边。 |
| `TopCenter` | `4` | 在触发按钮上方弹出，水平居中对齐。 |
| `TopEnd` | `5` | 在触发按钮上方弹出，右边缘对齐按钮末尾边。 |

### `ButtonVariant`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Primary` | `0` | 高强调实心主色调触发按钮。 |
| `Secondary` | `1` | 带细边框的浅底色触发按钮（`TriggerVariant` 默认值）。 |
| `Ghost` | `2` | 无边框透明按钮，悬停时显示柔和底色。 |
| `Danger` | `3` | 用于危险操作的高强调警示触发按钮样式。 |
| `Text` | `4` | 极简纯文本样式触发按钮。 |

## 相关组件

- [Dropdown menu](/arc/dropdown-menu)：支持多级子菜单与可勾选项的完整下拉菜单。
- [Context menu](/arc/context-menu)：绑定到任意区域右键触发的上下文命令菜单。
- [Glass card](/arc/glass-card)：带 1px 高光描边与指针倾斜效果的磨砂玻璃内容卡片。
- [Glass segmented](/arc/glass-segmented)：带拉伸液态玻璃滑块的磨砂分段控制器。
- [Glass tab bar](/arc/glass-tab-bar)：悬浮在页面内容之上的磨砂玻璃底部导航栏。

## 源码

- `src/AwA.Arc.Special.Surfaces/Glass/GlassMenu.cs`
- NuGet 包：`AwAUI.Arc.Special`
