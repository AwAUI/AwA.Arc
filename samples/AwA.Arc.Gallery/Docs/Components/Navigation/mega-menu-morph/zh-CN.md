---
title: "变形巨型菜单"
summary: "带有滑动高亮胶囊与共享浮层视口的顶部导航栏，在各分组间以弹簧平滑变形过渡。"
---

<Demo name="Preview" />

## 何时使用

`MegaMenuMorph` 面向营销官网与多产品矩阵应用的顶部导航。不同于传统下拉菜单每次关闭旧面板再打开新面板，所有顶层分组共享同一个浮动视口：当指针或键盘焦点从上一分组移到相邻分组时，浮层会以弹簧平滑过渡到目标面板的宽度、高度、指示箭头位置与水平坐标，内部链接网格则沿移动方向交叉淡化滑入。

- **分组丰富的网站页头**：组织 Products、Solutions、Developers 与 Company 等导航分组，内置多栏链接卡片、图标、徽标、推荐公告卡片与底部状态栏。
- **不同尺寸面板的无缝切换**：在窄版 `340 px` 单栏列表、带推荐卡片的 `660 px` 双栏网格与 `480 px` 文档面板之间平滑变形，消除突兀的跳变。
- **下拉分组与直达链接混排**：在带展开面板的 `Sections` 旁搭配无需下拉的 `PlainLinks`（如 `Pricing`）及末尾操作按钮 `Actions`（如 `Sign in`、`Start now`）。
- **独立胶囊触发条**：省略 `BrandName` 与 `Actions` 即可渲染居中的紧凑胶囊导航条。

## 何时不用

- **产品内部的侧边栏或工作区导航**：请使用[侧边栏](/arc/sidebar)或[标签页](/arc/tabs)，高频重复操作下悬停面板会降低效率。
- **单个按钮下的轻量操作列表**：请使用[下拉菜单](/arc/dropdown-menu)。
- **多层级深层树形目录**：巨型菜单每个分组仅展示一层链接面板，更深层级请使用[树形视图](/arc/tree-view)。
- **移动端纯触控屏幕**：悬停交互在触屏上不可用，小屏导航请使用[移动端壳层](/arc/mobile-shell)或[抽屉](/arc/drawer)。

## 用法

安装 `AwAUI.Arc.Pro` 并在应用启动时注册一次 Arc 主题令牌与 Pro 控件：

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Pro

<MegaMenuMorph BrandName="Tally"
               CurrentSectionId="products"
               Sections="@_sections"
               PlainLinks="@_plainLinks"
               Actions="@_actions"
               OnLinkSelect="link => Navigate(link.Title)" />
```

### 编程式 C# 用法

```csharp
using AwA.Arc.Pro;

var nav = new MegaMenuMorph
{
    BrandName = "Tally",
    CurrentSectionId = "products",
    Sections = tallySections,
    PlainLinks = ["Pricing"],
    Actions = [new("Sign in"), new("Start now", Primary: true)],
    OnLinkSelect = link => Navigate(link.Title),
    OnNavigate = dest => HandleNavigation(dest),
};
```

### 结构剖析

1. **顶部导航栏**：包含可选的前置 `BrandName` 品牌标识、横向胶囊触发条（`Sections` + `PlainLinks`）以及可选的后置 `Actions` 按钮组。
2. **滑动高亮胶囊**：基于 `ArcMotionPresets.Snappy` 弹簧跟随悬停、聚焦或已打开的触发器。
3. **触发器与旋转箭头**：每个 `MegaMenuSection` 在打开时平滑旋转展开箭头；匹配 `CurrentSectionId` 的当前页面分组会以主前景色与底部强调指示条突出显示。
4. **共享浮层视口与指示箭头**：在 `MaxPanelWidth`（默认 `760 px`）与视口安全边距内自动钳制，由弹簧定位的指示箭头将其与当前触发器视觉锚定。
5. **分组面板内容**：支持多栏 `MegaMenuLink` 卡片（`Icon`、`Title`、`Description`、可选 `Badge`）、可选 `GroupHeading` 标题、推荐卡片（`FeaturedTitle`、`FeaturedDescription`、`FeaturedCta`）及底部 `FooterText` 状态条。

### 悬停意图与延迟时间

`OpenDelay`（默认 `80 ms`）防止鼠标快速划过导航栏时意外闪烁打开菜单；面板已打开时切换相邻分组则是即时的。`CloseDelay`（默认 `220 ms`）在指针斜向从触发栏移入浮层面板期间提供缓冲时间；开启 `ShowSafeArea = true` 可在保护生效时显示状态标识。

## 示例

### 独立胶囊触发条

省略 `BrandName` 与 `Actions` 时，`MegaMenuMorph` 渲染为紧凑的胶囊触发栏。鼠标依次扫过 `Product`（`300 px`）、`Teams`（带推荐卡片的 `620 px`）与 `Resources`（带状态页脚的 `460 px`），可直观观察非对称尺寸间的弹簧变形与视口边缘自动钳制。

<Demo name="Standalone pill bar" />

```csharp
new MegaMenuMorph
{
    Label = "Workspace",
    Sections = standaloneSections,
    PlainLinks = ["Pricing"],
    OnLinkSelect = link => Navigate(link.Title),
};
```

### 仅点击触发与键盘导航

设置 `OpensOnHover = false` 后，悬停仅移动高亮胶囊，面板只在点击、轻触或键盘操作时打开。使用 `ArrowLeft` / `ArrowRight` / `Home` / `End` 在触发器间移动（已打开的面板会同步变形跟随），按 `ArrowDown` 进入面板，使用 `ArrowUp` / `ArrowDown` / `Tab` 遍历链接，按 `Escape` 关闭并将焦点退回触发器。

<Demo name="Click-only & keyboard navigation" />

```csharp
new MegaMenuMorph
{
    BrandName = "Tally",
    OpensOnHover = false,
    Sections = tallySections,
    PlainLinks = ["Pricing"],
    OnLinkSelect = link => Navigate(link.Title),
};
```

## 动效

- **零重建 60 fps 动效引擎**：所有连续弹簧与补间动画均在 `MegaMenuMorphAnimator` 内步进，并通过 `SetStyleOverrides` 直接写入持久保留的元素引用（动画帧期间 `BuildCount` 保持不变）。
- **面板与箭头变形**：悬停触发器时高亮胶囊按 `ArcMotionPresets.Snappy` 滑动；经过 `OpenDelay` 打开后，相邻切换时面板矩形 `(X, Width, Height)` 与箭头以 `SpringSpec.FromVisual(0.38, 0)` 平滑变形，旧页面与新页面沿切换方向错位 `36 px` 交叉淡化。
- 遵循 `ArcThemeManager.MotionLevel`（或控件级 `MotionLevel` 覆盖）：**Full** 播放完整弹簧物理与方向滑动，**Reduced** 退化为无空间位移动画的短时交叉淡化，**Off** 立即完成所有状态切换。

## 无障碍与键盘

- **语义地标与状态**：根导航地标由 `Label`（默认 `"Main"`）命名；可展开触发器暴露 `aria-expanded` 与 `aria-haspopup`，当前分组暴露 `aria-current`，打开的面板使用 `role="region"` 与 `aria-label`。
- **焦点管理**：键盘焦点可顺畅流经触发器与面板链接；按 `Escape` 关闭面板并将焦点归还给所属触发器。
- **多导航区命名**：当页面中还存在其他导航地标时，请通过 `Label` 或 `Rest` 设置具区分度的无障碍名称。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在顶部触发器、面板内链接、普通直达链接与末尾操作按钮间顺序移动焦点。 |
| `ArrowLeft` / `ArrowRight` | 聚焦上一个或下一个顶部触发器；若面板已打开，则同步变形切换至目标分组。 |
| `Home` / `End` | 跳转焦点至第一个或最后一个顶部触发器。 |
| `Enter` / `Space` | 打开/关闭当前聚焦的分组面板，或激活当前聚焦的链接/按钮。 |
| `ArrowDown` | 打开当前聚焦分组面板并进入首条链接，或在已打开的面板中移至下一条链接。 |
| `ArrowUp` | 在已打开的面板中移至上一条链接。 |
| `Escape` | 关闭当前面板并将焦点返回对应触发器。 |

## API 参考

`MegaMenuMorph` 的公开属性、方法与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `BrandName` | `string?` | `null` | 渲染在导航栏前端的可选品牌标识与名称。 |
| `Sections` | `IReadOnlyList<MegaMenuSection>` | `[]` | 顶层导航分组列表，配置栏数、面板目标宽度、可选推荐卡片、分组标题与底部状态栏。 |
| `PlainLinks` | `IReadOnlyList<string>?` | `null` | 不带下拉面板的顶层普通链接文本（如 `"Pricing"`）。 |
| `Actions` | `IReadOnlyList<MegaMenuAction>?` | `null` | 导航栏末尾的操作按钮集合（如 `"Sign in"`、`"Start now"`）。 |
| `CurrentSectionId` | `string?` | `null` | 标记当前页面所属分组，展示主前景色与底部强调指示条。 |
| `OpenDelay` | `TimeSpan` | `80 ms` | 从关闭状态悬停打开前的意图延迟；面板已打开时切换分组为即时响应。 |
| `CloseDelay` | `TimeSpan` | `220 ms` | 指针同时离开导航栏与面板后的宽限关闭延迟。 |
| `MaxPanelWidth` | `double` | `760` | 浮动面板宽度的像素上限。 |
| `OpensOnHover` | `bool` | `true` | 为 `false` 时悬停仅移动高亮胶囊，需点击或键盘激活才会打开面板。 |
| `Label` | `string` | `"Main"` | 导航地标的无障碍名称（`aria-label`）。 |
| `DefaultOpenIndex` | `int?` | `null` | 初次挂载时默认立即打开的分组索引。 |
| `ShowSafeArea` | `bool` | `false` | 启用斜向悬停意图保护时显示状态指示标识。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的控件级动效级别覆盖（`Full`、`Reduced` 或 `Off`）。 |
| `OnLinkSelect` | `Action<MegaMenuLink>?` | `null` | 点击或激活面板内链接卡片时触发的回调。 |
| `OnNavigate` | `Action<string>?` | `null` | 激活链接、推荐卡片、普通链接、品牌标志或操作按钮时触发的回调，传入目标名称。 |
| `OnReady` | `Action<MegaMenuMorph>?` | `null` | 组件挂载完成后触发的回调，传入当前组件实例。 |
| `Class` | `string?` | `null` | 合并到根导航容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |
| `OpenIndex` | `int` | `-1` | 只读当前打开的分组索引，关闭时为 `-1`。 |
| `IsOpen` | `bool` | `false` | 只读布尔值，指示当前是否有分组面板处于打开状态。 |
| `BuildCount` | `int` | `0` | 只读累计 `Build()` 执行次数（60 fps 弹簧动画帧期间保持不变）。 |
| `IsAnimating` | `bool` | `false` | 只读状态，指示当前是否有弹簧或补间动画正在运行。 |
| `HasActiveTimers` | `bool` | `false` | 只读状态，指示是否存在活跃的打开/关闭延迟或动画循环定时器。 |
| `IsOpenPending` | `bool` | `false` | 只读状态，指示是否正在等待 `OpenDelay` 打开。 |
| `IsClosePending` | `bool` | `false` | 只读状态，指示是否正在等待 `CloseDelay` 关闭。 |
| `CurrentPanelRect` | `Rect` | `Rect` | 只读当前动画中的浮动面板矩形（菜单坐标系）。 |
| `TargetPanelRect` | `Rect` | `Rect` | 只读当前弹簧收敛后的目标面板矩形。 |
| `CurrentCaretX` | `double` | `0` | 只读当前动画中的指示箭头 X 锚点（菜单坐标系）。 |
| `CurrentPresence` | `double` | `0` | 只读当前面板呈现进度（`0..1`）。 |
| `CurrentHighlightRect` | `Rect` | `Rect` | 只读当前触发器高亮胶囊矩形（触发栏坐标系）。 |
| `CurrentHighlightOpacity` | `double` | `0` | 只读当前触发器高亮胶囊不透明度（`0..1`）。 |
| `LeavingSectionIndex` | `int` | `-1` | 只读切换过渡期间正在退出的分组索引，空闲时为 `-1`。 |
| `CurrentIncomingShiftX` | `double` | `0` | 只读进入页面的当前水平滑动偏移（px）。 |
| `CurrentOutgoingShiftX` | `double` | `0` | 只读退出页面的当前水平滑动偏移（px）。 |
| `CurrentIncomingOpacity` | `double` | `0` | 只读进入页面的当前不透明度（`0..1`）。 |
| `CurrentOutgoingOpacity` | `double` | `0` | 只读退出页面的当前不透明度（`0..1`）。 |

命令式方法：`Open(int index, bool focusPanel = false)` 可编程打开指定分组面板；`Close()` 立即关闭当前面板。

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果、方向性页面滑动与面板/箭头变形过渡。 |
| `Reduced` | `1` | 减弱动效：保留快速交叉淡化，关闭空间缩放与位移弹簧。 |
| `Off` | `2` | 关闭动效：面板、高亮胶囊与页面内容立即切换，不播放动画。 |

### `MegaMenuAction`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 显示在顶部末尾操作区的按钮文本。 |
| `Primary` | `bool` | `false` | 为 `true` 时渲染为强调色主操作胶囊按钮。 |
| `OnClick` | `Action?` | `null` | 点击该顶部操作按钮时触发的回调。 |

### `MegaMenuLink`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 分组面板内链接卡片的主标题。 |
| `Description` | `string` | `—` | 精简的单行目标功能说明。 |
| `Icon` | `SvgDocument?` | `null` | 显示在链接卡片左侧图标位的可选图标。 |
| `Badge` | `string?` | `null` | 显示在链接标题旁的可选状态徽标（如 `"New"`）。 |
| `OnClick` | `Action?` | `null` | 激活该链接卡片时触发的回调。 |

### `MegaMenuSection`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 分组稳定标识符，用于与 `CurrentSectionId` 匹配。 |
| `Label` | `string` | `—` | 显示在顶部导航栏中的触发器名称。 |
| `Links` | `IReadOnlyList<MegaMenuLink>` | `—` | 该分组面板内渲染的导航链接卡片列表。 |
| `Columns` | `int` | `2` | 面板内部链接网格的列数。 |
| `PanelWidth` | `double` | `520` | 浮动面板目标宽度（px，受 `MaxPanelWidth` 与视口边界限制）。 |
| `FeaturedTitle` | `string?` | `null` | 面板右侧可选推荐卡片的标题。 |
| `FeaturedDescription` | `string?` | `null` | 推荐卡片中的可选说明文案。 |
| `GroupHeading` | `string?` | `null` | 显示在链接网格上方的可选分组小标题。 |
| `FeaturedCta` | `string?` | `null` | 推荐卡片底部的可选行动号召文本。 |
| `FooterText` | `string?` | `null` | 显示在面板底部条带中的可选状态或摘要文案。 |

## 相关组件

- [网站页头](/arc/site-header)：整合标志、导航与操作按钮的完整站点页头区块。
- [下拉菜单](/arc/dropdown-menu)：锚定在单个触发按钮下方的紧凑浮动菜单。
- [标签页](/arc/tabs)：用于同一页面内并列视图切换的 Pill/Line 标签组件。
- [抽屉](/arc/drawer)：适合窄屏与移动端滑出展示的导航面板。

## 源码

- `src/AwA.Arc.Pro/Navigation/MegaMenuMorph.cs`
- NuGet 包：`AwAUI.Arc.Pro`
