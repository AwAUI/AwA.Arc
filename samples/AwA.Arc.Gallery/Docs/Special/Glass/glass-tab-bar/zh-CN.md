---
title: "Glass tab bar 磨砂玻璃标签栏"
summary: "悬浮在滚动内容之上的磨砂玻璃底部导航栏，配备独立双弹簧拉伸透镜、拖拽切换、徽标与紧凑纯图标模式。"
---

<Demo name="GlassTabBar" />

## 何时使用

`GlassTabBar` 专为移动端风格的应用外壳打造，作为一条悬浮在页面底边上方的磨砂玻璃导航胶囊，通过 `DrawBackdrop` 实时模糊下方滚动过的信息流或动态画布，并带有 1px 方向性高光描边与指针光泽。每个标签由线性图标、短文字与可选角标徽标组成；当前选中项位于抬升的折射玻璃透镜内，切换时透镜前后沿分别由独立弹簧驱动，拉伸滑向目标标签，按住并拖动透镜即可在各目的地间流畅滑动切换。

- **移动端应用外壳根导航**：承载 Home、Search、Saved、Profile 等 3–5 个一级核心页面入口。
- **窄窗口与手机预览壳层**：让内容流毫无阻断地直通视口底边，从半透明胶囊下方透出层次。
- **媒体、地图与探索页**：在保持全画幅沉浸感的同时提供稳固可及的底部导航切换。

## 何时不用

- **宽屏桌面应用导航**：桌面端拥有充足横向空间时，请改用 [Sidebar](/arc/sidebar) 或顶部 [Tabs](/arc/tabs)。
- **超过 5 个一级目的地**：建议精简至 3–5 项，或将次要入口收入“更多”菜单。
- **单页内部的视图或筛选切换**：页内模式切换请使用 [Glass segmented](/arc/glass-segmented) 或 [Segmented control](/arc/segmented-control)。
- **触发即时操作而非页面跳转**：动作按钮请使用 [Button](/arc/button) 或 [Floating button group](/arc/floating-button-group)。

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

<GlassTabBar Label="App navigation"
             DefaultSelectedIndex="0"
             ShowLabels="true"
             Tabs="@navTabs"
             OnSelect="HandleTabSelected" />
```

### C# 示例

```csharp
using AwA.Arc;
using AwA.Arc.Special;

var tabs = new[]
{
    new GlassTab { Id = "home", Label = "Home", Icon = ArcIcons.House },
    new GlassTab { Id = "search", Label = "Search", Icon = ArcIcons.Search },
    new GlassTab { Id = "saved", Label = "Saved", Icon = ArcIcons.Bookmark, Badge = "" },
    new GlassTab { Id = "profile", Label = "Profile", Icon = ArcIcons.User },
};

var tabBar = new GlassTabBar
{
    Label = "App navigation",
    Tabs = tabs,
    ShowLabels = true,
    DefaultSelectedIndex = 0,
    OnSelect = (index, tab) => Console.WriteLine($"切换到 {tab.Id} (#{index})"),
};
```

### 紧凑纯图标模式与角标徽标

- **`ShowLabels = false`**：将标准 `52 px` 图文标签栏切换为更低矮的 `44 px` 纯图标紧凑模式，同时保留每个标签的 `Label` 作为无障碍名称。
- **`Badge`**：传入空字符串 `""` 渲染新消息红点；传入 `"3"` 或 `"9+"` 等短文本渲染数字角标；传入 `null` 不显示徽标。
- **底部滚动留白**：当标签栏悬浮在滚动列表上方时，建议为滚动内容底部预留约 `96–110 px` 内边距，确保最后一条内容可完全滚出标签栏遮挡区域。

### 光学回退模式

设置 `NoBackdrop = true` 可关闭合成器背景模糊并提高半透明底色浓度，让背景画面清晰透出；设置 `ReduceTransparency = true` 则渲染为带 1px 实线边框的不透明表面，关闭模糊与光泽。

### 最佳实践

- 标签文字保持简短单词，搭配风格一致的线性图标。
- 仅在真正需要提示关注的目的地上使用徽标：红点表示有新动态，数字表示待处理条数。
- 在所有一级页面中保持一致的标签数量与排列顺序。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **双弹簧拉伸透镜**：选中胶囊的前后沿采用独立弹簧驱动，切换标签时透镜朝目标方向舒展拉伸并精准收拢对齐，全程零 DOM 节点重建。
- **按压抬升与拖拽切换**：按住当前标签会使透镜四周鼓起 `LensSwell`（默认每边 `3 px`）；水平拖拽即可在各标签间自由擦洗，松手时自动落定至最近的启用标签。
- **动效等级支持**：遵循 `ArcThemeManager.MotionLevel` — **Full** 启用透镜拉伸、按压鼓起与指针光泽；**Reduced** 改为标签间原地淡入淡出，取消鼓起与光泽；**Off** 立即到位。

## 无障碍与键盘

- 导航栏容器暴露 `aria-label`（取自 `Label`）与 `aria-disabled`；每个标签暴露 `role="tab"`、`aria-selected`、`aria-disabled` 及包含徽标状态（红点或计数）的 `aria-label`。
- 采用漫游 `TabIndex`（当前选中标签为 `0`，其余为 `-1`），且当 `IsRightToLeft = true` 时自动反转 `ArrowLeft` 与 `ArrowRight` 方向。

### 键盘操作

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 将焦点移入当前选中标签或移出标签栏。 |
| `ArrowRight` / `ArrowDown` | 选中下一个启用标签（支持循环；开启 `IsRightToLeft` 时 `ArrowRight` 向左回退）。 |
| `ArrowLeft` / `ArrowUp` | 选中上一个启用标签（支持循环；开启 `IsRightToLeft` 时 `ArrowLeft` 向右前进）。 |
| `Home` / `End` | 选中第一个或最后一个启用标签。 |

## API 参考

`GlassTabBar` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Tabs` | `IReadOnlyList<GlassTab>?` | `null` | 导航标签列表；为 `null` 时默认展示 `Home`、`Search`、`Saved`、`Profile` 四项入口。 |
| `SelectedIndex` | `int?` | `null` | 受控模式下的选中标签索引；为 `null` 时从 `DefaultSelectedIndex` 开始内部管理。 |
| `DefaultSelectedIndex` | `int` | `0` | 非受控模式下的初始选中标签索引。 |
| `ShowLabels` | `bool` | `true` | 是否在图标下方显示标签文字（`52 px` 高度）；设为 `false` 切换为 `44 px` 紧凑纯图标栏。 |
| `Label` | `string` | `"Floating tab bar"` | 标签栏的无障碍名称（`aria-label`）。 |
| `LensSwell` | `double` | `3` | 按住或拖拽时选中透镜向四周鼓起的像素量。 |
| `BlurRadius` | `double` | `22` | 合成器背景模糊半径（像素）。 |
| `SheenIntensity` | `double` | `1` | 指针光泽与边缘高光强度系数（`0..1`）。 |
| `NoBackdrop` | `bool` | `false` | 为 `true` 时关闭背景模糊，改用较高不透明度的半透明回退底色。 |
| `ReduceTransparency` | `bool` | `false` | 为 `true` 时渲染带 1px 边框的不透明表面，关闭模糊与光泽。 |
| `IsDisabled` | `bool` | `false` | 为 `true` 时禁用整个导航栏（不透明度降至 `0.5`，屏蔽交互）。 |
| `IsRightToLeft` | `bool` | `false` | 为 `true` 时在键盘导航中反转 `ArrowLeft` 与 `ArrowRight` 方向。 |
| `OnSelect` | `Action<int, GlassTab>?` | `null` | 点击、拖拽松手或键盘切换选中启用标签时触发。 |
| `IsFrosted` / `IsSolid` / `IsDragging` / `IsLensMoving` | `bool` | `—` | 只读状态属性：光学模式状态、拖拽中状态与透镜动画状态。 |
| `UnderLensIndex` | `int` | `0` | 只读属性：当前位于玻璃透镜下方的标签索引。 |
| `CurrentLensRect` / `TargetLensRect` | `Rect` | `—` | 只读属性：选中透镜当前的实时矩形与目标矩形（栏内局部坐标）。 |
| `CurrentLensLift` / `CurrentLensOpacity` | `double` | `—` | 只读属性：透镜当前按压抬升系数（`0..1`）与不透明度（`0..1`）。 |
| `Class` | `string?` | `null` | 合并到根元素的额外 CSS 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性字典。 |

## 配套类型

### `GlassTab`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 导航目的地的稳定标识符。 |
| `Label` | `string` | `""` | 显示在图标下方的标签文字（`ShowLabels` 为 `true` 时）及无障碍名称。 |
| `Icon` | `SvgDocument?` | `null` | 标签矢量图标（如 `ArcIcons.House`）。 |
| `Badge` | `string?` | `null` | 可选角标：传 `""` 显示红点，传非空文本显示数字徽标，传 `null` 隐藏。 |
| `IsDisabled` | `bool` | `false` | 为 `true` 时禁止通过点击、拖拽或键盘选中该标签。 |

## 相关组件

- [Glass segmented](/arc/glass-segmented)：适用于单页内部视图或模式切换的磨砂玻璃分段控制器。
- [Tabs](/arc/tabs)：适用于桌面端宽布局页面内分区的标准标签页组件。
- [Mobile shell](/arc/mobile-shell)：集成了导航栏壳层与内容视口的完整移动端应用框架。
- [Glass card](/arc/glass-card)：带 1px 高光描边与指针倾斜效果的磨砂玻璃卡片。
- [Glass menu](/arc/glass-menu)：带弹簧滑动高亮胶囊的磨砂玻璃命令菜单。

## 源码

- `src/AwA.Arc.Special.Surfaces/Glass/GlassTabBar.cs`
- NuGet 包：`AwAUI.Arc.Special`
