---
title: "变形导航栏"
summary: "单表面变形网站顶部导航栏：品牌标志、分区触发器、下拉链接面板、移动端折叠菜单与四级排序内联搜索共用同一块圆角表面，并在页面滚动时自动收紧高度。"
---

<Demo name="MorphNav" />

## 何时使用

`MorphNav` 位于产品或营销网站顶部，在一条连续的圆角胶囊栏（默认高 `56 px`，开启 `IsCompact` 时缩至 `46 px`）中整合品牌标识、三到五个主分区、内联搜索和主要行动号召按钮。悬停或点击带有 `Links`、`Feature` 或 `FeatureNode` 的分区时，同一块表面顺势向下伸展出多列链接面板；滑向相邻分区时，导轨高亮胶囊平滑跟随，面板内容在同一容器内横向模糊推拉切换。点击搜索则直接将导航栏变形为支持四级相关性排序的搜索框（`SearchEntries`）；视口窄于 `CollapseBelow`（默认 `720 px`）时自动收拢为单一菜单入口。

- **官网与产品门户顶栏**：需要分组下拉链接和特色故事卡片（`MorphNavStory`）的顶部导航。
- **不脱离页头的内联站内搜索**：直接在导航表面内完成实时过滤，无需弹出全屏模态搜索框。
- **随页面滚动自动收紧的顶栏**：监听页面滚动切换 `IsCompact`，将高度从 `56 px` 压缩至 `46 px` 并柔和折叠品牌名称。

## 何时不用

- **同页面内的多视图切换**：请使用并排展示面板的 [Tabs](/arc/tabs)。
- **应用级底栏或顶栏分区导航**：图标主导的一级功能区请使用 [Liquid tab bar](/arc/liquid-tab-bar)。
- **纯命令操作列表**：无导航跳转语义的命令集合请使用 [Dropdown menu](/arc/dropdown-menu)。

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

<MorphNav BrandName="Arc Studio"
          ActionLabel="立即开始"
          Current="product"
          Items="@(new MorphNavItem[]
          {
              new()
              {
                  Value = "product",
                  Label = "产品",
                  Links =
                  [
                      new() { Label = "设计令牌", Description = "OKLCH 色阶与物理弹簧曲线", Icon = ArcIcons.Palette, Href = "/tokens" },
                      new() { Label = "组件库", Description = "无障碍基础组件与高阶特效控件", Icon = ArcIcons.LayoutGrid, Href = "/components" }
                  ],
                  Feature = new MorphNavStory { Title = "Arc Special v2", Description = "原生液态元球、玻璃光学与交互画廊。", Href = "/release-notes", SceneIndex = 1 }
              },
              new() { Value = "pricing", Label = "定价", Href = "/pricing" }
          })"
          SearchEntries="@(new MorphNavSearchEntry[]
          {
              new() { Label = "GlassCard", Group = "Glass", Description = "带边缘高光的磨砂玻璃面板", Href = "/glass-card", Keywords = "frosted tilt sheen" }
          })" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var nav = new MorphNav
{
    BrandName = "Lantern",
    ActionLabel = "开始使用",
    Current = _currentSection,
    IsCompact = _scrolledPastHeader,
    OnNavigate = e =>
    {
        _currentSection = e.Section;
        Console.WriteLine($"跳转到 {e.Label} ({e.Href})");
    },
    OnActionInvoked = () => Console.WriteLine("点击了主行动按钮"),
};
```

### 路由跳转、内联搜索、滚动紧凑与响应式折叠

- **导航与当前分区标记**：点击链接、故事卡片、搜索结果、无面板普通项或品牌按钮都会触发 `OnNavigate`，并传递 `MorphNavNavigateEvent`（`Label`、`Href`、`Section`、`Destination`）；更新 `Current` 可高亮当前所属分区并设置 `aria-current="page"`。
- **四级相关性内联搜索**：只要 `SearchEntries` 非空即自动显示搜索按钮；搜索框空置时显示前五条建议，输入关键词后按“标签前缀 > 单词开头 > 标签子串 > 说明/分组/关键词”四级权重排序，最多展示六条匹配项。
- **紧凑模式与断点折叠**：页面向下滚动时开启 `IsCompact`，高度从 `56 px` 收缩至 `46 px` 并平滑隐藏 `BrandName`；容器宽度低于 `CollapseBelow`（`720 px`）时自动将分区收进单一菜单（`IsCollapsed`）。还可通过 `Open(value)`、`OpenMenu()`、`ClosePanel()`、`OpenSearch()` 和 `CloseSearch()` 进行命令式控制。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 单块表面通过 `DrawingSurface` 与 `SetStyleOverride` 驱动宽度、高度、圆角与阴影高度的连续变形，每帧零 DOM 重建（展开 `0.44 s` 带 `0.06` 微弹，收起 `0.35 s` 无过冲）。
- 悬停触发器带有 `60 ms` 意图防抖以避免快速掠过时误开；在相邻分区间移动则立即切换并伴随方向性的横向滑动模糊交叉淡化；指针移出导航表面后延迟 `180 ms` 再收起。
- 遵循 `ArcThemeManager.MotionLevel`（或单实例 `MotionLevel`）：**Full** 启用全部表面变形弹簧、方向滑入模糊、高亮跟随与紧凑动画；**Reduced** 以短促淡入淡出切换面板并直接跳至目标尺寸；**Off** 立即完成切换。

| 变化 | Full | Reduced | Off |
| --- | --- | --- | --- |
| 表面尺寸与圆角 | 物理弹簧（`0.44 s` / `0.35 s`） | 直接跳至目标尺寸 | 立即到位 |
| 面板与内联搜索 | 横向滑动 + 模糊交叉淡化 | 短促透明度淡入淡出 | 立即切换 |
| 导航项高亮底片 | 沿轨道平滑滑行 | 立即跳到目标项 | 立即跳到目标项 |
| 紧凑模式 (`IsCompact`) | 弹簧缩高并折叠品牌名 | 高度直接跳变，品牌名淡出 | 立即切换 |

## 无障碍与键盘

- 根元素暴露 `role="navigation"` 与来自 `Label` 的 `aria-label`（默认 `"Primary navigation"`），当前路由标记 `aria-current="page"`，带面板的触发器声明 `aria-expanded`，展开面板作为带名称的 `region` 暴露。
- 内联搜索结果区使用 `role="listbox"` / `role="option"` 与 `aria-selected`，并通过礼貌型实时区域（`aria-live="polite"`）朗读结果计数（`SuggestedLabel`、`SingleResultLabel`、`ResultsFormat`、`NoResultsFormat`）。
- 启用 `CloseOnOutsideClick` 时点击导航外部或焦点移出导航均会自动收起面板或搜索。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 沿导航项移动焦点（首尾循环），面板展开时同步切换至新聚焦项的面板。 |
| `Home` / `End` | 跳到第一项或最后一项导航按钮。 |
| 面板触发器上的 `ArrowDown` / `Enter` / `Space` | 打开该分区的下拉面板并将焦点移至第一个链接。 |
| 面板或搜索列表中的 `ArrowUp` / `ArrowDown` | 在面板链接或搜索结果间上下移动（在首个链接按 `ArrowUp` 返回原触发器）。 |
| 搜索框中的 `Enter` | 导航到当前高亮的搜索结果。 |
| `Escape` | 关闭打开的下拉面板或内联搜索，并将焦点归还原触发按钮。 |

## 响应式表现

- 文档流中仅保留顶栏自身高度（`56 px`，紧凑模式下 `46 px`），展开面板浮于页面上方，绝不会挤压下方内容布局。
- 面板最大宽度 `700 px`，内联搜索最大宽度 `544 px`，两者均自动限制在 `容器宽度 - 16 px` 以内；低于 `CollapseBelow`（`720 px`）时自动整合为单一菜单并仅保留品牌标志；低于 `420 px` 时面板自动转为单列并省略链接图标。

## API 参考

`MorphNav` 的公开属性、回调与状态属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<MorphNavItem>?` | `null` | 顶层导航分区列表；为 null 或空时默认渲染 3 项示例导航。 |
| `SearchEntries` | `IReadOnlyList<MorphNavSearchEntry>?` | `null` | 内联搜索索引条目；传入空列表时会隐藏搜索图标按钮。 |
| `BrandName` | `string?` | `"Arc Studio"` | 显示在左侧品牌按钮上的品牌名称。 |
| `BrandMark` | `Node?` | `null` | 渲染在 `BrandName` 旁的自定义品牌标志节点。 |
| `BrandHref` | `string?` | `"/"` | 点击品牌按钮时传递给 `OnNavigate` 的目标地址。 |
| `ActionLabel` | `string?` | `"Get started"` | 右侧主行动号召按钮文案；设为空或 null 可隐藏。 |
| `ActionIcon` | `SvgDocument?` | `null` | 可选的右侧主行动按钮图标。 |
| `Current` | `string?` | `null` | 当前所处路由分区的 `Value`（附加 `aria-current="page"`）。 |
| `IsCompact` | `bool` | `false` | 是否启用紧凑滚动模式（高度从 `56 px` 缩为 `46 px` 并收起品牌名）。 |
| `CollapseBelow` | `double` | `720` | 自动折叠为单一菜单的容器宽度断点（逻辑像素）。 |
| `ViewportWidth` | `double?` | `null` | 可选的显式宽度覆盖，用于固定断点或响应式预览。 |
| `Label` | `string` | `"Primary navigation"` | 导航地标的无障碍名称。 |
| `SearchPlaceholder` | `string` | `"Search components, tokens, guides..."` | 内联搜索输入框的占位提示文本。 |
| `SearchLabel` | `string` | `"Search"` | 搜索图标按钮的无障碍名称。 |
| `CloseSearchLabel` | `string` | `"Close search"` | 关闭搜索按钮的无障碍名称。 |
| `SearchResultsLabel` | `string` | `"Search results"` | 搜索结果列表容器的无障碍名称。 |
| `MenuLabel` | `string` | `"Menu"` | 宽度低于 `CollapseBelow` 折叠后显示的菜单触发器文案。 |
| `SuggestedLabel` | `string` | `"Suggested"` | 查询为空时显示在推荐列表上方的标题。 |
| `SingleResultLabel` | `string` | `"1 result"` | 恰好匹配一条结果时播报的状态文本。 |
| `ResultsFormat` | `string` | `"{0} results"` | 匹配多条结果时播报的格式化文本。 |
| `NoResultsFormat` | `string` | `"No results for “{0}”"` | 无匹配搜索结果时显示的格式化提示。 |
| `ReduceTransparency` | `bool` | `false` | 禁用背景半透明，改用纯色抬升表面填充。 |
| `CloseOnOutsideClick` | `bool` | `true` | 点击导航外部时是否自动关闭展开面板或搜索。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的单实例动效等级覆盖。 |
| `OnNavigate` | `Action<MorphNavNavigateEvent>?` | `null` | 任意链接、分区、故事卡片、搜索结果或品牌按钮被激活时调用。 |
| `OnActionInvoked` | `Action?` | `null` | 点击右侧主行动按钮时调用。 |
| `OnReady` | `Action<MorphNav>?` | `null` | 组件挂载完成时传入实例的可选回调。 |
| `OpenValue` | `string?` | `—` | 当前展开分区面板的 `Value`（关闭或处于折叠菜单时为 `null`，只读）。 |
| `IsSearchOpen` | `bool` | `—` | 内联搜索当前是否处于打开状态（只读）。 |
| `IsCollapsed` | `bool` | `—` | 当前是否已折叠为单一菜单模式（只读）。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性集合。 |

## 配套类型

### `MorphNavItem`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | 分区唯一键值，用于匹配 `Current` 与 `Open(string)`。 |
| `Label` | `string` | `""` | 显示在顶部导航条上的分区名称。 |
| `Href` | `string?` | `null` | 当该分区不带下拉面板时的直接跳转目标地址。 |
| `Links` | `IReadOnlyList<MorphNavLink>` | `[]` | 展开面板中展示的导航链接集合。 |
| `Columns` | `int` | `0` | 面板链接列数（`1` 或 `2`；`0` 表示超过 3 项时自动分为 2 列）。 |
| `Feature` | `MorphNavStory?` | `null` | 显示在链接旁边的可选特色故事卡片。 |
| `FeatureNode` | `Node?` | `null` | 当 `Feature` 为空时显示在链接旁边的自定义 AwAUI 节点。 |
| `FooterText` | `string?` | `null` | 显示在细分隔线下方的可选页脚说明文字。 |
| `FooterLink` | `MorphNavLink?` | `null` | 显示在细分隔线下方的可选带箭头页脚链接。 |
| `FooterNode` | `Node?` | `null` | 显示在细分隔线下方的可选自定义页脚节点。 |
| `HasPanel` | `bool` | `—` | 计算属性，指示该项是否包含可展开的面板（只读）。 |

### `MorphNavLink`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `""` | 面板或页脚链接的主标题。 |
| `Description` | `string?` | `null` | 显示在主标题下方的简短说明。 |
| `Icon` | `SvgDocument?` | `null` | 链接左侧的可选矢量图标。 |
| `Href` | `string?` | `null` | 传递给 `MorphNavNavigateEvent` 的目标路由地址。 |

### `MorphNavStory`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `""` | 特色故事卡片的主标题。 |
| `Description` | `string?` | `null` | 标题下方的辅助说明文字。 |
| `Href` | `string?` | `null` | 点击故事卡片时跳转的目标地址。 |
| `AccentColor` | `Color?` | `null` | 故事卡片预览区的可选强调色。 |
| `Image` | `Bitmap?` | `null` | 卡片顶部按 16:10 裁剪展示的可选位图。 |
| `SceneIndex` | `int?` | `null` | 当 `Image` 为 null 时使用的内置程序化风景索引（`0..11`）。 |

### `MorphNavSearchEntry`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `""` | 内联搜索索引的主标题。 |
| `Description` | `string?` | `null` | 参与搜索相关性排名的可选说明文本。 |
| `Group` | `string?` | `null` | 显示在搜索结果右侧的分组标签。 |
| `Icon` | `SvgDocument?` | `null` | 搜索结果左侧的可选矢量图标。 |
| `Href` | `string?` | `null` | 传递给 `MorphNavNavigateEvent` 的目标地址。 |
| `Keywords` | `string?` | `null` | 参与第四级匹配排名的隐藏附加关键词。 |

### `MorphNavNavigateEvent`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 被激活目标的显示名称。 |
| `Href` | `string?` | `—` | 被激活目标的路由地址。 |
| `Section` | `string?` | `—` | 所属顶层分区的 `Value`（如适用）。 |
| `Destination` | `object?` | `—` | 选中的原始对象（`MorphNavItem`、`MorphNavLink`、`MorphNavStory`、`MorphNavSearchEntry`），点击品牌按钮时为 `null`。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整表面变形弹簧、悬停意图过渡、模糊交叉淡化与滑动高亮。 |
| `Reduced` | `1` | 减弱动效：快速淡入淡出，禁用位移、模糊与弹簧过冲。 |
| `Off` | `2` | 关闭动效：在面板、搜索与紧凑状态间立即切换。 |

## 相关组件

- [Liquid tab bar](/arc/liquid-tab-bar)：适合应用程序一级分区的图标胶囊切换栏。
- [Tabs](/arc/tabs)：适合页面内部并排内容视图的选项卡组件。
- [Dropdown menu](/arc/dropdown-menu)：由单个按钮触发的命令与操作下拉菜单。
- [Site header](/arc/site-header)：全宽营销站点页头区块。

## 源码

- `src/AwA.Arc.Special.Surfaces/DocksTabs/MorphNav.cs`
- NuGet 包：`AwAUI.Arc.Special`
