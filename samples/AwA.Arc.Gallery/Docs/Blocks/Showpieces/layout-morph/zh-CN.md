---
title: "布局变形"
summary: "同一组卡片在网格、瀑布流、列表、扇形堆叠、三维轮播与立体螺旋六种视图间自由切换，每张卡片都沿三维弹簧飞向自己的新位置。"
---

<Demo name="Layout morph" />

## 何时使用

`LayoutMorph` 将同一组卡片呈现在六种空间布局中——`Grid`（网格）、`Masonry`（瀑布流）、`List`（列表）、`Stack`（扇形堆叠）、`Carousel`（三维轮播）与 `Helix`（立体螺旋）。切换视图时，每张卡片都会沿各自的错峰三维透视弹簧（`MorphProgress`）配合飞行弧线抬升与横向侧倾飞入新坐标。悬停可从扇形堆叠中抽出卡片；拖拽或滚动可带速度惯性地旋转三维轮播或螺旋（`MorphSnap`）；点击任意卡片则会平滑放大展开为详情卡片（`MorphOpen`）并暗化背景卡片。

- **商品目录与画册展示**：让访客在紧凑 `Grid` 中快速扫览、在 `List` 中对照规格价格，或转动 3D `Carousel` 查看重点单品并点开详情。
- **团队与讲者名录**：使用 `Stack` 扇形牌组呈现成员卡片，或用 `Helix` 沿垂直螺旋逐一浏览介绍。
- **作品集与案例索引**：在 `Masonry` 中保留每张作品各自的 `AspectRatio` 比例，并随时切入焦点详情。

## 何时不用

- **数百或上千条数据**：每次视图切换都会对每张 `MorphCardItem` 执行实时三维变换，本组件面向约 10–40 张精选卡片；海量记录请使用 [Data grid](/arc/data-grid) 或 [Table](/arc/table)。
- **需要多列排序与复杂筛选**：`List` 视图仅展示标题、分类与单项指标；如需多列表格排序与筛选请使用 [Data grid](/arc/data-grid)。
- **单一固定轮播条**：如果无需多种视图间飞行形变，请改用更轻量的 [Carousel](/arc/carousel) 或 [Card stack](/arc/card-stack)。
- **页面路由跳转**：点击卡片会在舞台内原位展开详情面板，而非跳转到新页面。

## 用法

安装 `AwAUI.Arc.Blocks.Analytics`，并在应用启动时注册 Arc 主题令牌与分析区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<LayoutMorph Title="One shelf, six ways to look"
             Subtitle="The Harbor Lane spring edit: 14 desk pieces from 10 designers."
             InitialMode="grid"
             Framed="true" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var gallery = new LayoutMorph
{
    Title = "Spring desk catalogue",
    Subtitle = "14 pieces on a 3D ring. Drag to spin or click a piece to open its detail sheet.",
    Items = LayoutMorph.CreatePieces(),
    InitialMode = "carousel",
    Framed = true,
};
```

### 示例

#### 商品目录 · 三维轮播

配合 `LayoutMorph.CreatePieces()` 与 `InitialMode="carousel"`，将 14 件桌面器物排布在三维圆柱环形轨道上，支持拖拽惯性旋转与自动吸附。

<Demo name="Catalogue · Carousel" />

#### 团队成员 · 扇形堆叠

传入 `LayoutMorph.CreateDesigners()` 并设置 `InitialMode="stack"`，10 位设计师卡片排成弧形牌扇，指针悬停即可沿旋转轴抽起对应卡片。

<Demo name="Team · Stack fan" />

#### 立体螺旋与无边框布局

设置 `Framed="false"` 与 `InitialMode="helix"`，去掉外层边框壳体，以每圈 `10` 张卡片的垂直三维螺旋直接融入页面。

<Demo name="Helix & flat framing" />

#### 窄容器适配

启用 `CompactLayout="true"` 后，舞台高度从 `540px` 调整为 `460px`，并自动收紧卡片列数、间距与详情卡片布局。

<Demo name="Narrow container" />

### 结构与状态

1. **顶部标题与视图切换器**：展示 `Title`、`Subtitle` 以及包含 `"grid"`、`"masonry"`、`"list"`、`"stack"`、`"carousel"` 和 `"helix"` 的 `SegmentedControl`。
2. **三维透视舞台（`DrawingSurface`）**：每帧按世界坐标 Z 深度排序绘制（倾斜卡片走自适应像素密度的 `PushPerspectiveLayer`，平面卡片走零离屏开销的 2D 仿射快速路径），并在卡片尺寸静止时复用保留式 `DisplayList` 缓存。
3. **原位详情面板**：点击任意卡片会平滑放大为详情视图，显示大写分类标签、标题、指标、自动折行的 `Detail` 正文、`ActionText` 操作胶囊按钮与 `"✕"` 关闭按钮，同时将其余卡片淡化后退。
4. **底部状态栏**：显示卡片总数、当前高亮或打开的卡片信息（`Title (Metric)`）或操作反馈文本，并在右侧给出当前模式对应的手势提示。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **错峰三维飞行**：调用 `SetMode` 切换视图时，每张卡片按距离错峰（`330ms`）沿 `MorphProgress`（`k=100, c=20`）飞行，并在飞行中伴随弧线抬升（`0.1·D`）与横向侧倾（`6.2e-5 rad/px`）。
- **轮播与螺旋惯性**：拖拽环形或螺旋时 1:1 跟随指针，越过首尾卡片触发橡皮筋阻力回弹，松手后沿释放速度通过 `MorphSnap`（`k=110, c=19.5`）吸附至最近卡片；滚轮则逐张步进。
- **悬停抬升与详情展开**：指针悬停由 `MorphLift`（`k=500, c=49`）抬起卡片；点击展开与关闭通过 `MorphOpen`（`k=130, c=26`）驱动舞台景深后退。
- **减弱与关闭模式**：遵循 `MotionLevel` 与 `ArcThemeManager.MotionLevel`，直接就位到目标布局与详情姿态，跳过飞行弧线与惯性滑行。

## 无障碍与键盘

- 顶部模式切换器为标准可聚焦 `SegmentedControl`，三维 `DrawingSurface` 舞台支持键盘聚焦（`tabindex="0"`）。
- 点击卡片或调用 `SelectCardById(id, openDetail: true)` 后，详情页完整呈现文本信息，并提供清晰可点击的 `"✕"` 关闭按钮与操作按钮。
- 底部状态栏以纯文本形式同步当前聚焦卡片名称、指标与按钮动作反馈。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowUp` | 在 `Carousel` 或 `Helix` 模式下向前切换一张卡片。 |
| `ArrowRight` / `ArrowDown` | 在 `Carousel` 或 `Helix` 模式下向后切换一张卡片。 |
| `Escape` | 关闭当前打开的详情卡片并返回当前空间布局。 |
| `Tab` | 在视图模式 `SegmentedControl` 与交互舞台之间移动焦点。 |

## API 参考

`LayoutMorph` 的公开属性与方法（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"One shelf, six ways to look"` | 显示在区块顶部的主标题。 |
| `Subtitle` | `string` | `"The Harbor Lane spring edit: 14 desk pieces from 10 designers. Choose a view and every card glides to its new spot."` | 显示在主标题下方的说明文本。 |
| `Items` | `IReadOnlyList<MorphCardItem>` | `DefaultItems (24)` | 在六种布局间变形排布的卡片集合（默认包含 14 件器物与 10 位设计师）。 |
| `InitialMode` | `string` | `"grid"` | 初始视图模式：`"grid"`、`"masonry"`、`"list"`、`"stack"`、`"carousel"` 或 `"helix"`。 |
| `Framed` | `bool` | `true` | 是否绘制外层圆角卡片边框与表面背景；设为 `false` 则无框融入页面。 |
| `CompactLayout` | `bool` | `false` | 开启紧凑模式：将舞台高度设为 `460px` 并适配窄屏密度。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 为当前组件实例覆盖全局 `ArcThemeManager.MotionLevel`。 |
| `OnReady` | `Action<LayoutMorph>?` | `null` | 挂载就绪回调，便于宿主获取实例引用并调用命令式方法。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `ActiveMode` | `string` | `"grid"` | 只读属性，返回当前激活的布局模式键。 |

### 命令式方法与静态工厂

| 成员 | 签名 | 说明 |
| --- | --- | --- |
| `SetMode` | `void SetMode(string mode)` | 以错峰三维弹簧动画切换至目标布局（`"grid"` / `"masonry"` / `"list"` / `"stack"` / `"carousel"` / `"helix"`）。 |
| `SelectCardById` | `void SelectCardById(string id, bool openDetail = false)` | 按 `Id` 定位卡片（在轮播或螺旋中转到前方）并可选直接展开详情页。 |
| `CreatePieces` | `static IReadOnlyList<MorphCardItem> CreatePieces()` | 返回内置 14 件 Harbor Lane 桌面器物示例卡片。 |
| `CreateDesigners` | `static IReadOnlyList<MorphCardItem> CreateDesigners()` | 返回内置 10 位 Harbor Lane 设计师示例卡片。 |

## 配套类型

### `MorphCardItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 卡片唯一标识符，用于 `SelectCardById` 定位。 |
| `Title` | `string` | `—` | 显示在封面、列表行与详情页中的卡片标题。 |
| `Category` | `string` | `—` | 显示在列表次行、详情副标题与眉标的分类或职位描述。 |
| `Metric` | `string` | `—` | 价格、计数或关键指标文本。 |
| `Detail` | `string` | `—` | 展开详情面板后自动折行显示的正文介绍。 |
| `PaletteIndex` | `int` | `—` | 调色板索引（`0`–`5`），决定封面插画的色彩组合。 |
| `AspectRatio` | `double` | `1.15` | 卡片宽高比，用于确定 `Masonry` 瀑布流列中的高度比例。 |
| `VisualKind` | `string` | `"cover"` | 插画类型（`"cover"`、`"portrait"`、`"lamp"`、`"chair"`、`"pourover"`、`"desk"` 或 `"print"`）。 |
| `ActionText` | `string` | `"Inspect"` | 展开详情面板底部操作胶囊按钮上的文字。 |

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整三维错峰弹簧飞行、弧线抬升、侧倾、惯性吸附与详情形变。 |
| `Reduced` | `1` | 减弱动效：直接切换布局与详情状态，跳过三维飞行弧线。 |
| `Off` | `2` | 关闭动效：所有布局切换、旋转定位与详情展开瞬时生效。 |

## 相关组件

- [Carousel](/arc/carousel)：带分页指示的单一水平幻灯片轮播。
- [Card stack](/arc/card-stack)：支持滑动翻页的堆叠卡片组。
- [Activity terrain](/arc/activity-terrain)：一周 7×24 小时三维活动地形图与俯视热力图。
- [Customer galaxy](/arc/customer-galaxy)：2,400 客户账户三维螺旋与簇群浏览器。
- [Exploded view](/arc/exploded-view)：可逐层展开的三维屏幕结构展示区块。
- [Semantic zoom](/arc/semantic-zoom)：支持 1×–53× 连续缩放的组织架构地图。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/LayoutMorph.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
