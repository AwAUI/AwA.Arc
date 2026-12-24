---
title: "液态标签栏"
summary: "用于应用主分区的图标标签栏：实心胶囊透镜在弹簧上滑向选中标签并自适应其宽度，同时将覆盖区域的描边图标与徽标以反色填实重绘，还支持拖动与快速甩动切换。"
---

<Demo name="LiquidTabBar" />

## 何时使用

`LiquidTabBar` 用于在几个同级主要分区之间切换，每个分区由一枚 24 × 24 描边图标与简短标签组成。当前选中项下方衬着一块前景色实心胶囊透镜，大小与标签完全吻合；切换选项时，透镜沿弹簧滑向目标并顺滑调整宽度而不会产生拉伸形变。透镜覆蓋范围内的内容会以反色二次绘制，使描边图标呈现填充效果（或切换为 `ActiveGlyph`），徽标色彩也同步翻转；用户还可以按住透镜横向拖拽或快速甩动切换分区。

- **应用核心一级导航**：移动端底部栏或紧凑桌面窗口顶部的分区切换条。
- **高频往返的少数分区**：三到五个常用功能区，即使处于 `ActiveOnly` 或 `Never` 模式下仅靠图标也能快速辨识。
- **带实时数字角标的分区**：未读消息或待处理任务以滚动数字角标展示在图标右上角。

## 何时不用

- **纯文字多标签页且各自绑定面板**：请使用支持溢出滚动的 [Tabs](/arc/tabs)。
- **紧凑视图或筛选切换**（日、周、月）：[Segmented control](/arc/segmented-control) 更加轻量紧凑。
- **带下拉面板与站内搜索的网站顶栏**：请使用 [Morph nav](/arc/morph-nav)。
- **超过五六个分区**：标签栏不支持折行或滚动，纯图标过多会降低可辨识度。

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

<LiquidTabBar AriaLabel="应用分区"
              DefaultSelectedValue="feed"
              Labels="LiquidTabBarLabels.ActiveOnly"
              Items="@(new LiquidTabBarItem[]
              {
                  new() { Id = "feed", Value = "feed", Label = "动态", Glyph = ArcIcons.House },
                  new() { Id = "chat", Value = "chat", Label = "消息", Glyph = ArcIcons.MessageCircle, Badge = "2", BadgeLabel = "2 条新消息" },
                  new() { Id = "me", Value = "me", Label = "我的", Glyph = ArcIcons.User }
              })" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var tabBar = new LiquidTabBar
{
    AriaLabel = "应用分区",
    SelectedValue = _activeSection,
    Labels = LiquidTabBarLabels.ActiveOnly,
    OnSelectedValueChange = value =>
    {
        _activeSection = value;
        Console.WriteLine($"切换到：{value}");
    },
};
```

### 标签显示模式、徽标与拖拽甩动

- **`Labels` 显示策略**：`LiquidTabBarLabels.ActiveOnly`（别名 `Active`，默认）仅展开当前选中标签显示文字；`Always` 始终展示所有文字标签；`Never`（别名 `None`）仅显示图标但保留完整屏幕阅读器标签。未设置 `Glyph` 的项会作为纯文字标签始终显示文字。
- **徽标与激活态图标**：设置 `Badge` 或 `BadgeCount` 可在图标角标处显示带轨道色镂空外环的滚动数字徽标，配合 `BadgeLabel` 提供自然语言播报（例如 `"3 new"`）；设置 `ActiveGlyph` 可在透镜内部替换为另一枚激活态矢量图标。
- **按住拖拽与甩动**：从当前选中标签按住拖动时，透镜 1:1 跟随指针，拖出轨道两端时产生橡皮筋阻力；松手吸附至最近可用标签，快速甩动则会沿速度方向向前投射且不会停回起始标签。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 前景透镜左右边缘由耦合的 `0.42 s` 无过冲弹簧驱动（`LiquidTabBarMetrics.Slide`），中途变更选中项时保留当前运动速度；各标签按同一弹簧展开或收窄，离开项文字在 `50 ms` 内淡出，确保相邻文字绝不重叠。
- 鼠标悬停其他标签时，透镜朝向该标签一侧的边缘会前倾伸出 14%；按下时透镜向内收紧 `2 px`；角标数字变化时以平滑弹簧滚动切换。
- 全部底座、文字、滚动数字与裁切反色重绘均在单张 `DrawingSurface` 上完成，每帧零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用透镜滑动、标签伸缩弹簧、悬停前倾、按压收缩与滚动角标；**Reduced** 与 **Off** 直接跳至目标标签与文字状态。

| 变化 | Full | Reduced | Off |
| --- | --- | --- | --- |
| 透镜移动 | 耦合边缘弹簧（`0.42 s`） | 直接跳至目标标签 | 直接跳至目标标签 |
| 标签展宽与收窄 | 弹簧平滑变化 | 立即跳变 | 立即跳变 |
| 悬停前倾与按压收缩 | 伸出 14% / 内缩 2 px | 无 | 无 |
| 悬停图标变色 | `160 ms` 过渡 | `120 ms` | 立即切换 |

## 无障碍与键盘

- 根元素暴露 `role="tablist"` 与 `aria-label`（取自 `AriaLabel`，默认 `"Sections"`）；每个标签渲染为 `role="tab"` 按钮，声明 `aria-selected`、`aria-label`（`"{Label}, {BadgeLabel}"`）以及禁用时的 `aria-disabled`。
- 整个标签栏在 `Tab` 顺序中仅保留当前选中项（`tabindex="0"` 与 `"-1"`），透镜内部的反色重绘纯属视觉绘制，不会在无障碍树中产生重复节点。
- 键盘聚焦时在对应标签胶囊四周绘制 `2 px` 焦点环，指针点击不显示焦点环。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| `Tab` | 将焦点移入标签栏并停在当前选中的标签上。 |
| `ArrowLeft` / `ArrowRight` | 将焦点与选中状态移至上一个或下一个可用标签，首尾循环。 |
| `Home` / `End` | 跳到并选中第一个或最后一个可用标签。 |
| `Enter` / `Space` | 激活并选中当前聚焦的标签。 |

## 响应式表现

- 纯图标标签宽度为 `44 px`（轨道高 `52 px`，内部行高 `44 px`），展开文字时按文本宽度平滑加宽；在窄屏移动端可将 `Labels` 设为 `LiquidTabBarLabels.Never` 以保持最小尺寸。
- 布局测量按目标稳定态总宽预留空间，因此透镜滑行过程中不会引起周围页面元素抖动。
- 容器设置 `touch-action: pan-y`，确保横向滑动顺畅拖拽透镜的同时，纵向滑屏仍可正常滚动页面。

## API 参考

`LiquidTabBar` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<LiquidTabBarItem>?` | `null` | 标签项集合；为 null 或空时渲染内置 4 项示例导航。 |
| `SelectedIndex` | `int?` | `null` | 受控的从零开始的当前选中索引。 |
| `SelectedValue` | `string?` | `null` | 受控的当前选中 `Value`（`Value` 为空时匹配 `Id`）。 |
| `DefaultSelectedIndex` | `int` | `0` | 非受控模式下省略 `DefaultSelectedValue` 时的默认选中索引。 |
| `DefaultSelectedValue` | `string?` | `null` | 非受控模式下的初始选中值。 |
| `Labels` | `LiquidTabBarLabels` | `LiquidTabBarLabels.ActiveOnly` | 控制标签文字仅在选中项显示、始终显示或永不显示。 |
| `LensColor` | `Color?` | `null` | `LensBackground` 的别名，用于覆盖移动胶囊填充色（默认取主题 `Foreground`）。 |
| `LensBackground` | `Color?` | `null` | 移动前景透镜胶囊的背景填充色（默认取主题 `Foreground`）。 |
| `LensForeground` | `Color?` | `null` | 透镜内部反色重绘时使用的前景色（默认取主题 `Background`）。 |
| `AriaLabel` | `string?` | `null` | `tablist` 容器的无障碍名称（为空时默认 `"Sections"`）。 |
| `TrackAnchor` | `double` | `0.5` | 当容器宽于标签栏时的水平对齐锚点（`0` 居左、`0.5` 居中、`1` 居右）。 |
| `OnSelect` | `Action<int, LiquidTabBarItem>?` | `null` | 选中标签时触发，传入索引与对应数据项。 |
| `OnSelectedValueChange` | `Action<string>?` | `null` | 有效选中值变化时触发，传入新值。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性集合。 |

## 配套类型

### `LiquidTabBarItem`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 稳定标识符，省略 `Value` 时作为回退值使用。 |
| `Value` | `string?` | `null` | 与 `SelectedValue` / `DefaultSelectedValue` 匹配的选中值。 |
| `Label` | `string` | `""` | 显示在标签内及无障碍树中的名称。 |
| `Glyph` | `SvgDocument?` | `null` | 24 × 24 描边矢量图标；省略时该项变为始终显示文字的纯文本标签。 |
| `ActiveGlyph` | `SvgDocument?` | `null` | 可选的激活态替换图标，仅在透镜覆蓋范围内绘制。 |
| `Badge` | `string?` | `null` | 徽标数字字符串，会解析为计数显示在图标角标。 |
| `BadgeCount` | `int?` | `null` | 数值型徽标计数（设置后优先于 `Badge`）。 |
| `BadgeLabel` | `string?` | `null` | 可选的附加无障碍朗读文本（如 `"3 new"`）。 |
| `IsEnabled` | `bool` | `true` | 控制该标签是否允许选中和聚焦。 |

### `LiquidTabBarLabels`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `ActiveOnly` | `0` | 仅当前选中标签展开显示文字，其余标签只显示图标。 |
| `Active` | `0` | `ActiveOnly` 的等价别名。 |
| `Always` | `1` | 所有标签始终显示文字。 |
| `Never` | `2` | 所有标签都不显示可见文字（仅图标，但仍保留无障碍标签）。 |
| `None` | `2` | `Never` 的等价别名。 |

## 相关组件

- [Tabs](/arc/tabs)：支持横向溢出滚动和关联内容面板的纯文字选项卡。
- [Segmented control](/arc/segmented-control)：用于切换视图模式或筛选条件的紧凑分段控件。
- [Morph nav](/arc/morph-nav)：带变形下拉面板和内联搜索的站点顶部导航栏。
- [Tool dock](/arc/tool-dock)：带激活底色与分组托盘的浮动工具栏。

## 源码

- `src/AwA.Arc.Special.Surfaces/DocksTabs/LiquidTabBar.cs`
- NuGet 包：`AwAUI.Arc.Special`
