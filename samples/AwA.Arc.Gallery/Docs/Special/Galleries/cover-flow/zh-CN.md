---
title: "Cover flow 封面流"
summary: "带镜像地面倒影、惯性甩动与临界阻尼弹簧停靠的 3D 透视专辑封面轮播。"
---

<Demo name="CoverFlow" />

## 何时使用

`CoverFlow` 通过用户一眼就能辨识的封面视觉来展示专辑、书籍或精选作品集合。居中的封面正对前方，下方呈现标题与副标题；两侧的封面以真实 3D 透视角度（`Perspective`、`TiltAngle`）向中心偏转并向远处层层排开，立于带渐变淡出倒影的光亮地面之上。拖动时封面列紧跟指针移动，并在超出首尾边界时施加橡皮筋阻力；快速甩动松手后会按指数衰减滑行并平稳停靠在目标封面上；点击侧边封面可将其移至中心，点击或激活中心封面即可打开详情。

- **音乐、播客与有声书**：让用户凭封面艺术浏览专辑、歌单或节目单。
- **书籍、杂志与出版物**：使用更修长的 2:3 书籍比例展示阅读清单或过刊书架。
- **精选合集与模板展示**：在首屏或产品介绍页中突出呈现游戏、影片或设计模板。
- **触控板与触屏浏览**：支持单次轻甩快速掠过整排封面并准确对齐停靠。

## 何时不用

- **按名称或字段快速检索**：可搜索的 [Table](/arc/table) 或 [Data grid](/arc/data-grid) 比翻阅封面更高效。
- **大规模图片库**：同时仅能看到少量居中及邻近封面；大量图片请改用 [Photo grid](/arc/photo-grid) 或 [Lightbox gallery](/arc/lightbox-gallery)。
- **比例各异的摄影集**：横竖比例混杂的照片在透视倾角下会显得拥挤；请使用保留原始纵横比的 [Photo grid](/arc/photo-grid)。
- **图文混排的普通轮播页**：若每页包含复杂排版或交互控件而非封面陈列，请使用 [Carousel](/arc/carousel)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Visuals 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<CoverFlow Label="Albums"
           DefaultSelectedIndex="4"
           CoverWidth="180"
           CoverAspectRatio="1"
           TiltAngle="55"
           ShowsReflection="true"
           Items="@albums" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var albums = new[]
{
    new CoverFlowItem { Title = "Paper Lanterns", Subtitle = "Mira Vale", PaletteIndex = 0 },
    new CoverFlowItem { Title = "Copper Hours", Subtitle = "The Lindens", PaletteIndex = 1 },
    new CoverFlowItem { Title = "North of Nowhere", Subtitle = "Oskar Fen", PaletteIndex = 2 },
};

var flow = new CoverFlow
{
    Label = "Albums",
    DefaultSelectedIndex = 1,
    CoverWidth = 180f,
    CoverAspectRatio = 1f,
    TiltAngle = 55f,
    ShowsReflection = true,
    Items = albums,
    OnSelectionChanged = (index, item) => Console.WriteLine($"居中封面 {index}: {item.Title}"),
    OnItemInvoked = (index, item) => Console.WriteLine($"打开 {item.Title} - {item.Subtitle}"),
};
```

### 封面比例与地面倒影

通过 `CoverWidth`（默认 `180`，限制在 `40..800`）与 `CoverAspectRatio`（默认 `1` 表示方形专辑）控制封面尺寸。展示书籍或海报时，可将 `CoverAspectRatio` 设为 `0.6667f`（2:3），将 `TiltAngle` 调柔（如 `40f`），并设置 `ShowsReflection = false` 关闭地面倒影；还可通过 `Perspective`（`650`）、`CenterGap`（`0.62`）、`SideSpacing`（`52`）与 `SideScale`（`0.86`）微调景深与间距。

### 自定义绘制与打开回调

每个 `CoverFlowItem` 可传入 `Image` 位图（自动按 `UniformToFill` 裁切并生成镜像倒影）、自定义矢量绘制委托 `Painter`（`Action<DrawingContext, Rect, TextEngine>`），或使用 `PaletteIndex` / `AccentColor` 渲染内置编辑风格封面。点击居中封面或按下 `Enter` / `Space` 会触发 `OnItemInvoked(index, item)`。传入 `SelectedIndex` 可进入受控模式，留空则由控件从 `DefaultSelectedIndex` 开始内部管理。

### 最佳实践

- 为每个 `CoverFlowItem` 提供 `Title`：它会显示在居中封面下方并供屏幕阅读器朗读。
- 若集合没有严格的首项顺序，将初始索引设在中间位置，使左右两侧透视封面同时呈现在舞台上。
- 当页面已有外部翻页控件时可将 `ShowNavigationControls` 设为 `false`，否则保留默认 `true` 显示标题两侧的翻页箭头。
- 避免在小尺寸 `CoverWidth` 下使用纯小字排版封面，因为侧边封面经过透视倾斜和明暗衰减后会降低可读性。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **3D 透视舞台**：所有封面的位移、偏转角与缩放均由单一连续滚动位置计算，并在 `DrawingSurface` 上通过 `PushPerspectiveLayer` 直接绘制，动画过程中零节点重建。
- **拖拽与甩动物理**：拖拽时封面列 1:1 跟随指针，越过首尾边界时呈现橡皮筋回弹阻力；松手甩动按指数衰减惯性滑行，再由临界阻尼弹簧平稳停靠。
- **动效等级支持**：遵循 `ArcThemeManager.MotionLevel` — **Full** 启用惯性滑行与弹簧停靠；**Reduced** 改为标题交叉淡入淡出并立即切换封面位置；**Off** 瞬时到位。

## 无障碍与键盘

- 整个封面舞台作为单个 Tab 停靠点暴露，携带 `aria-label`（取自 `Label`）、`aria-roledescription="cover flow"`，以及由当前封面标题、副标题与 `ItemNameFormat` 拼接的 `aria-valuetext`（例如 `"Glass Garden, Ayla Brook, 5 of 12"`）。
- 当 `ShowNavigationControls` 为 `true` 时，左右翻页按钮均提供清晰的 `aria-label`。

### 键盘操作

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 将上一张或下一张封面移至中心。 |
| `PageUp` / `PageDown` | 向前或向后跨越 5 张封面。 |
| `Home` / `End` | 跳转至第一张或最后一张封面。 |
| `Enter` / `Space` | 激活居中封面（触发 `OnItemInvoked`）。 |

## API 参考

`CoverFlow` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<CoverFlowItem>?` | `null` | 要展示的封面集合；为 `null` 或空时默认展示内置的 12 张唱片封面。 |
| `SelectedIndex` | `int?` | `null` | 受控模式下的居中封面索引；为 `null` 时由组件内部维护选中状态。 |
| `DefaultSelectedIndex` | `int` | `4` | 非受控模式下的初始居中封面索引。 |
| `CoverWidth` | `float` | `180` | 单张封面宽度（像素，限制在 `40..800`）。 |
| `CoverAspectRatio` | `float` | `1` | 封面宽高比（`1` 为方形唱片，`0.6667` 为 2:3 书籍）。 |
| `TiltAngle` | `float` | `55` | 两侧封面的旋转偏转角（度，限制在 `0..80`；`0` 表示平铺）。 |
| `ShowsReflection` | `bool` | `true` | 是否在封面下方绘制带渐变淡出的光亮地面倒影。 |
| `Perspective` | `float` | `650` | 视点到封面舞台的透视距离（像素）。 |
| `SideSpacing` | `float` | `52` | 两侧相邻封面之间的水平间距（像素）。 |
| `CenterGap` | `float` | `0.62` | 居中封面与首张侧边封面之间的距离（占 `CoverWidth` 的比例）。 |
| `SideScale` | `float` | `0.86` | 侧边倾斜封面相对于居中封面的缩放比例。 |
| `ReflectionHeight` | `float` | `0.32` | 地面倒影高度占封面高度的比例。 |
| `ReflectionGap` | `float` | `3` | 封面底部与地面倒影之间的垂直间距（像素）。 |
| `Label` | `string` | `"Covers"` | 封面舞台的无障碍名称（`aria-label`）。 |
| `ItemNameFormat` | `string` | `"{0} of {1}"` | 位置播报格式字符串（`{0}` 为从 1 开始的序号，`{1}` 为总数）。 |
| `ShowNavigationControls` | `bool` | `true` | 是否在标题两侧显示上一张/下一张轻量化箭头按钮。 |
| `OnSelectionChanged` | `Action<int, CoverFlowItem>?` | `null` | 居中封面索引变化时触发。 |
| `OnItemInvoked` | `Action<int, CoverFlowItem>?` | `null` | 点击居中封面或按下 `Enter` / `Space` 激活时触发。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性字典。 |

## 配套类型

### `CoverFlowItem`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `""` | 居中封面下方显示的主标题（如专辑名或书名）。 |
| `Subtitle` | `string?` | `null` | 居中封面下方显示的副标题（如艺术家或作者）。 |
| `Image` | `Bitmap?` | `null` | 可选封面位图，按 `UniformToFill` 裁切并自动生成地面倒影。 |
| `Painter` | `Action<DrawingContext, Rect, TextEngine>?` | `null` | 可选自定义矢量与排版绘制委托，用于程序化生成封面画面。 |
| `PaletteIndex` | `int?` | `null` | 未提供 `Image` 或 `Painter` 时使用的内置配色主题索引。 |
| `AccentColor` | `Color?` | `null` | 程序化封面绘制的可选强调色覆盖。 |
| `Tag` | `object?` | `null` | 关联到此封面的任意自定义业务数据对象。 |

## 相关组件

- [Carousel](/arc/carousel)：带指示器与前后翻页按钮的通用幻灯片轮播。
- [Holo card](/arc/holo-card)：支持 3D 倾斜与全息光泽的收藏卡组件。
- [Folder stack](/arc/folder-stack)：悬停或点击即可扇形展开卡片的交互式文件夹预览。
- [Lightbox gallery](/arc/lightbox-gallery)：点击缩略图即可展开全视口缩放查看的灯箱图库。
- [Photo grid](/arc/photo-grid)：支持等高行与瀑布流的响应式摄影图库布局。

## 源码

- `src/AwA.Arc.Special.Visuals/Galleries/CoverFlow.cs`
- NuGet 包：`AwAUI.Arc.Special`
