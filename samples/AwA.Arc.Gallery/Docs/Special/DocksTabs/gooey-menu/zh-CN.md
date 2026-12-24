---
title: "粘液菜单"
summary: "点击后操作气泡如液滴般带着切线连续的元球液颈沿直线萌发并拉细断开、收起时顺势融回触发按钮的浮动操作菜单。"
---

<Demo name="GooeyMenu" />

## 何时使用

`GooeyMenu` 将三到六个高频操作收纳在单枚圆形触发按钮（默认 `56 px`）之后。展开时，各个操作气泡（触发器尺寸的 80%）沿 `Direction` 直线依次萌发，相邻气泡之间绘制解析三次贝塞尔元球（metaball）液颈，随着间距拉开逐步收细并在表面张力极限处利落断开；收起时气泡按逆序回拉并合拢回触发器。垂直菜单（`Up`、`Down`）在每个气泡旁淡入浮动标签胶囊，水平菜单（`Left`、`Right`）则在鼠标悬停或键盘聚焦的气泡上方浮现标签。

- **角落新建触发器**：在画布编辑器、笔记或仪表盘中快速创建三到五类对象。
- **极度紧凑的流式占位**：在布局中只能为触发器预留 `TriggerSize × TriggerSize` 固定空间时。
- **快捷键优先的悬浮面板**：高频用户展开按钮后可直接按单键（`N`、`U`、`S`、`D`）即时触发动作。

## 何时不用

- **长菜单、多级子菜单或带多行说明的项目**：请使用 [Dropdown menu](/arc/dropdown-menu) 或 [Context menu](/arc/context-menu)。
- **只有一个主要操作**：直接使用普通 [Button](/arc/button)，避免多一次点击开销。
- **需要持续可见的模式或工具栏**：请使用 [Tool dock](/arc/tool-dock) 或 [Segmented control](/arc/segmented-control)。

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

<GooeyMenu Label="新建"
           Direction="GooeyMenuDirection.Up"
           LabelSide="GooeyMenuLabelSide.Start"
           Items="@(new GooeyMenuItem[]
           {
               new() { Id = "note", Label = "新建笔记", Glyph = ArcIcons.FilePlus, Shortcut = "N" },
               new() { Id = "upload", Label = "上传文件", Glyph = ArcIcons.Upload, Shortcut = "U" },
               new() { Id = "share", Label = "分享链接", Glyph = ArcIcons.Share2, Shortcut = "S" },
               new() { Id = "delete", Label = "删除草稿", Glyph = ArcIcons.Trash2, Shortcut = "D", IsDanger = true }
           })" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var menu = new GooeyMenu
{
    Label = "新建",
    Direction = GooeyMenuDirection.Right,
    Gap = 14f,
    OnItemInvoked = (item, index) => Console.WriteLine($"已触发 {item.Id}（索引 {index}）"),
    OnOpenChange = open => Console.WriteLine($"菜单展开状态：{open}"),
};
```

### 方向、标签位置与自定义配色

- **布局占位与展开方向**：`GooeyMenu` 在文档流中严格只占 `TriggerSize × TriggerSize`（`Size` 为等效别名），气泡、元球液颈与标签胶囊均在边界外无裁切绘制。请将 `Direction`（`Up`、`Down`、`Left`、`Right`）指向屏幕开阔区域，并在垂直菜单上合理配置 `LabelSide`（`Start` 或 `End`，`IsRtl` 为 true 时自动镜像），以免标签超出视口边缘。
- **配色与触发图标**：`LiquidColor`、`LiquidHoverColor` 与 `LiquidForeground` 可自定义液体填充与图标描边色（默认取主题 `Accent`、`AccentStrong` 与 `AccentForeground`）；`IsDanger="true"` 的项自动采用 `DangerColor` 与 `DangerForeground`。`TriggerGlyph` 默认为 `ArcIcons.Plus`，打开时旋转 45°。
- **受控与非受控状态**：传入 `IsOpen` + `OnOpenChange` 可由外部受控，未传时由 `DefaultOpen` 初始化并支持 `Open()`、`Close()` 与 `Toggle()` 命令式调用。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 所有动画在 `DrawingSurface` 上通过闭式弹簧驱动，每帧零 DOM 重建：展开时气泡按 `40 ms` 错峰向外生长并拉出解析元球液颈直至表面张力断开；收起时按逆序（`25 ms` 错峰）沿临界阻尼弹簧合并回触发器。
- 悬停气泡时放大 12% 向邻近气泡微微鼓胀，按压时微缩至 91%，触发器图标随开关弹簧旋转 45°。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用错峰弹簧、元球液颈、悬停膨胀与 45° 旋转；**Reduced** 原地以 `160 ms` 淡入淡出且不绘制液颈与位移；**Off** 立即显示或隐藏。

| 变化 | Full | Reduced | Off |
| --- | --- | --- | --- |
| 展开 / 收起气泡 | 错峰弹簧配合解析元球液颈 | 原地 `160 ms` 淡入淡出，无液颈 | 立即显示 / 隐藏 |
| 触发图标 | 45° 弹簧旋转 | 直接切换至 45° / 0° | 立即切换 |
| 悬停放大与按压缩放 | 悬停放大 12% / 按压缩至 91% | 无 | 无 |
| 标签胶囊 | `150 ms` 淡入 / `110 ms` 淡出 | 淡入 / 淡出 | 立即切换 |

## 无障碍与键盘

- 触发按钮暴露 `aria-label`（`Label`）、`aria-haspopup="menu"` 与 `aria-expanded`；每个可见动作项均渲染为 `role="menuitem"` 按钮，配置 `Shortcut` 时同步暴露 `aria-keyshortcuts`（禁用项设置 `Disabled`）。
- 在垂直菜单中，点击气泡旁的浮动标签胶囊同样可触发对应的操作项。
- 键盘聚焦时会在触发按钮或当前聚焦气泡周围绘制焦点环，鼠标或触屏交互不显示焦点环。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| 关闭状态下按 `Enter` / `Space` | 打开菜单并聚焦首个可用操作项。 |
| 关闭状态下按 `ArrowUp` / `ArrowDown`（水平方向为 `ArrowLeft` / `ArrowRight`） | 打开菜单并聚焦首个可用操作项。 |
| 打开状态下按方向键 | 在可用操作项间循环移动焦点。 |
| 打开状态下按 `Home` / `End` | 跳到第一个或最后一个可用操作项。 |
| 打开状态下按动作 `Shortcut` 字母键 | 直接触发匹配的可用操作项。 |
| 打开状态下按 `Enter` / `Space` | 触发当前聚焦操作项（若无聚焦项则关闭菜单）。 |
| `Escape` | 关闭菜单并将焦点归还触发按钮。 |
| `Tab` / `Shift+Tab` | 关闭菜单并将焦点正常移至下一个或上一个控件。 |

## 响应式表现

- `56 px` 触发按钮与操作气泡（视觉尺寸 `44.8 px`，最小触控命中直径 `44 px`）在桌面端与移动端均保持良好的点击热区。
- 菜单绘制在自身布局框之外且不会自动翻转，因此在窄屏或靠边位置请将 `Direction` 与 `LabelSide` 朝向视口内侧。

## API 参考

`GooeyMenu` 的公开属性、回调与方法：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<GooeyMenuItem>?` | `null` | 展开时萌发的操作项集合（第一项最靠近触发按钮）。 |
| `IsOpen` | `bool?` | `null` | 受控展开状态；留空 `null` 表示非受控模式。 |
| `DefaultOpen` | `bool` | `false` | 非受控模式下初始是否展开。 |
| `Direction` | `GooeyMenuDirection` | `GooeyMenuDirection.Right` | 操作气泡从触发器向外展开的方向。 |
| `LabelSide` | `GooeyMenuLabelSide` | `GooeyMenuLabelSide.End` | 垂直菜单（`Up` / `Down`）中浮动标签胶囊出现的一侧。 |
| `Label` | `string` | `"Quick actions"` | 触发按钮和菜单的无障碍名称。 |
| `TriggerGlyph` | `SvgDocument?` | `null` | 可选的 24 × 24 描边触发图标；默认为 `ArcIcons.Plus` 并在打开时旋转 45°。 |
| `TriggerSize` | `float` | `56` | 圆形触发按钮直径逻辑像素（操作气泡为其 80% 大小）。 |
| `Size` | `float?` | `null` | `TriggerSize` 的可选别名覆盖项。 |
| `Gap` | `float` | `14` | 静止状态下相邻气泡边缘之间的间距逻辑像素。 |
| `CloseOnOutsideClick` | `bool` | `true` | 点击菜单外部时是否自动关闭。 |
| `CloseOnInvoke` | `bool` | `true` | 触发某个操作后是否自动收起菜单。 |
| `IsDisabled` | `bool` | `false` | 是否禁用触发按钮和所有操作气泡。 |
| `IsRtl` | `bool` | `false` | 从右到左阅读方向覆盖（会反转 `LabelSide` 的 `Start` / `End`）。 |
| `LiquidColor` | `Color?` | `null` | 液体触发器、气泡及元球桥接的填充色覆盖（默认取主题 `Accent`）。 |
| `LiquidHoverColor` | `Color?` | `null` | 关闭态触发器悬停时的填充色覆盖（默认取主题 `AccentStrong`）。 |
| `LiquidForeground` | `Color?` | `null` | 普通气泡内部图标的描边颜色覆盖（默认取主题 `AccentForeground`）。 |
| `DangerColor` | `Color?` | `null` | 危险操作气泡的填充色覆盖（默认取主题 `Danger`）。 |
| `DangerForeground` | `Color?` | `null` | 危险操作气泡内部图标的描边色覆盖（默认取主题 `Background`）。 |
| `OnItemInvoked` | `Action<GooeyMenuItem, int>?` | `null` | 通过点击、标签点击、键盘或快捷键激活操作气泡时调用。 |
| `OnOpenChange` | `Action<bool>?` | `null` | 菜单打开或关闭状态变化时调用。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性集合。 |

## 配套类型

### `GooeyMenuItem`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 操作项的稳定业务标识符。 |
| `Label` | `string` | `""` | 显示在浮动标签及无障碍 `menuitem` 中的名称。 |
| `Glyph` | `SvgDocument?` | `null` | 绘制在气泡内的可选 24 × 24 描边矢量图标。 |
| `Shortcut` | `string?` | `null` | 可选的单字符快捷键徽章与菜单加速键。 |
| `IsDanger` | `bool` | `false` | 为 true 时将弹出后的气泡切换为危险语义配色。 |
| `IsEnabled` | `bool` | `true` | 控制该操作气泡是否可聚焦及可触发。 |
| `IsVisible` | `bool` | `true` | 控制该操作气泡是否出现在展开菜单中。 |
| `Command` | `ICommand?` | `null` | 操作被触发时可选执行的 `ICommand`。 |
| `CommandParameter` | `object?` | `null` | 传递给 `Command.CanExecute` 与 `Command.Execute` 的参数。 |
| `Tag` | `object?` | `null` | 附加在操作项上的自定义业务数据。 |

### `GooeyMenuDirection`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Up` | `0` | 气泡从触发器向上依次萌发（首项紧邻其上方）。 |
| `Down` | `1` | 气泡从触发器向下依次萌发（首项紧邻其下方）。 |
| `Left` | `2` | 气泡从触发器向左依次萌发（首项紧邻其左侧）。 |
| `Right` | `3` | 气泡从触发器向右依次萌发（首项紧邻其右侧）。 |

### `GooeyMenuLabelSide`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Start` | `0` | 在垂直菜单中将标签胶囊放在阅读方向起点一侧（LTR 下为左侧）。 |
| `End` | `1` | 在垂直菜单中将标签胶囊放在阅读方向终点一侧（LTR 下为右侧）。 |

## 相关组件

- [Orbit menu](/arc/orbit-menu)：沿弧形展开并支持单手势按住拖拽释放的快捷轮盘。
- [Action morph](/arc/action-morph)：将角落按钮变形为快捷菜单与内嵌输入表单的控件。
- [Dropdown menu](/arc/dropdown-menu)：支持长文本、分组和子菜单的下拉命令列表。
- [Tool dock](/arc/tool-dock)：用于持久化切换编辑器工作工具的浮动工具栏。

## 源码

- `src/AwA.Arc.Special.Surfaces/DocksTabs/GooeyMenu.cs`
- NuGet 包：`AwAUI.Arc.Special`
