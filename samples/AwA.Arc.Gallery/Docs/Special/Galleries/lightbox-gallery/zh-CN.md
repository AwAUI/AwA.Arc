---
title: "Lightbox gallery 灯箱图库"
summary: "响应式等比例缩略图网格，点击可触发共享元素裁切飞行展开为全视口可缩放、可旋转与滑动切换的灯箱视图。"
---

<Demo name="LightboxGallery" />

## 何时使用

`LightboxGallery` 将一组照片排布为规格统一的响应式方块网格，点击任意方块即可在整个视口上方展开全屏灯箱。打开时，照片会从方块裁切框平滑展开飞入完整画面并覆盖模糊暗色遮罩；关闭时再缩回当前所看照片对应的网格方块（即使中途在灯箱内切换了其他照片）。在灯箱内，用户可通过方向键、左右箭头或滑动手势切换照片，通过滚轮、双指捏合、双击或工具栏按钮围绕指针缩放（受 `MaxZoom` 限制），支持 90° 步进旋转以及上下拖拽关闭。

- **相册与旅行影集**：需要将大量照片先紧凑平铺、再逐张全幅细看的照片集合。
- **作品集与项目展示**：需要无干扰全视口呈现与底部图注说明的视觉作品。
- **工单、房源或消息附件**：在紧凑网格中挂载图片附件并随时弹出大图检视。

## 何时不用

- **单件商品的多角度展示**：电商商品页需要缩略图条与价格、规格选择并排；请改用 [Product gallery](/arc/product-gallery)。
- **在网格中保留各自原始比例**：若希望每张照片在网格里直接按自身长宽比展示，请使用 [Photo grid](/arc/photo-grid)。
- **多页文档与扫描件阅读**：需要分页、按宽自适应与连续滚动控制时，请使用 [Page viewer](/arc/page-viewer)。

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

<LightboxGallery Label="Walking trip photos"
                 MaxWidth="640"
                 MinTileWidth="140"
                 TileAspectRatio="1"
                 Spacing="8"
                 MaxZoom="4"
                 ShowFilmstrip="true"
                 Images="@photos" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var photos = new[]
{
    new LightboxGalleryImage
    {
        Id = "ridge",
        Title = "Dawn ridge",
        Caption = "First light on the ridge, from the hut at 2,100 m",
        AspectRatio = 1.5,
        SceneIndex = 0,
    },
    new LightboxGalleryImage
    {
        Id = "harbour",
        Title = "Harbour dusk",
        Caption = "Boats coming home as the harbour lights come on",
        AspectRatio = 0.75,
        SceneIndex = 1,
    },
};

LightboxGallery? galleryRef = null;
var gallery = new LightboxGallery
{
    Label = "Walking trip photos",
    Columns = 4,
    MaxWidth = 640,
    MaxZoom = 6.0,
    Images = photos,
    OnReady = g => galleryRef = g,
    OnOpenIndexChanged = (idx, img) => Console.WriteLine(idx < 0 ? "已关闭灯箱" : $"正在查看 #{idx}: {img?.Title}"),
    OnZoomChanged = zoomed => Console.WriteLine($"缩放状态: {zoomed}"),
};

// 通过 OnReady 引用进行命令式调用：
// galleryRef?.Open(0);
```

### 网格方块与底部胶片条

当 `Columns` 为 `0`（默认值）时，网格会根据 `MinTileWidth`（`160`）与 `MaxWidth` 自动计算容纳的最大列数；传入正整数则锁定固定列数。`TileAspectRatio`（默认 `1.0` 正方形，可设为 `1.5` 展示 3:2 宽幅方块）仅决定网格裁切框比例，而灯箱内始终按照片自身的 `AspectRatio` 完整呈现。开启 `ShowFilmstrip = true` 可在灯箱底栏显示缩略图胶片条；设置 `ReduceTransparency = true` 可关闭暗色遮罩背后的背景模糊。

### 受控与命令式控制

传入 `OpenIndex`（关闭时为 `-1`）即可进入受控模式，保持 `null` 则由组件从 `DefaultOpenIndex`（`-1`）起内部管理。通过 `OnReady` 捕获实例后可调用 `Open(index)`、`Close()`、`ZoomBy(factor)`、`ResetZoom()`、`RotateClockwise()`、`RotateCounterClockwise()` 与 `ResetRotation()`；只读属性 `Count`、`CurrentOpenIndex`、`IsOpen`、`IsZoomed` 与 `RotationDegrees` 实时反映当前状态。

### 最佳实践

- 为每张 `LightboxGalleryImage` 提供 `Caption` 或 `Description`，确保屏幕阅读器在网格与灯箱中都能读出准确上下文。
- 预先知道比例时填写 `AspectRatio`，让灯箱在高清 `Source` 位图解码完成前就具备正确的画框尺寸。
- 图片数量较多时为网格传入较小尺寸的 `Thumbnail`，避免大图解码阻塞网格滚动体验。
- 不要在网格方块内嵌套可点击按钮或链接；整块缩略图本身就是一个完整的灯箱触发按钮。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **共享元素裁切飞行**：打开时缩略图以 `0.46 s` 临界阻尼弹簧飞入灯箱中央，每帧动态重算裁切使画面无拉伸地自然展开，同时圆角由方块过渡为直角；关闭时按 `0.4 s` 飞回当前照片对应的网格方块。
- **滑动、缩放与下拉关闭**：横向滑动保留甩动惯性并在首尾施加橡皮筋阻力；滚轮、双击与工具栏缩放围绕指针锚点定位；上下拖拽会轻微缩小画面并渐隐遮罩，超过 `18%` 高度或 `700 px/s` 速度即关闭灯箱。
- **确定性时序驱动**：基于 AwAUI 的 `UIClock` 直接在 `DrawingSurface` 上驱动，每帧零节点重建，并遵循 `ArcThemeManager.MotionLevel`（或实例级 `MotionLevel`）：**Full** 播放完整物理弹簧；**Reduced** 改为 `160 ms` 快速淡入淡出；**Off** 立即切换。

## 无障碍与键盘

- 网格容器暴露 `role="list"` 与取自 `Label` 的 `aria-label`，每个缩略图项暴露 `role="listitem"` 及基于 `ImageNameFormat` 格式化的 `aria-label`（如 `"Photo 3 of 12"`）。
- 打开后的灯箱暴露 `role="dialog"`、`aria-modal="true"`、`aria-labelledby` 与可选的 `aria-describedby`（关联图注），将焦点限制在对话框内，关闭时将焦点精准归还给当前所看照片的网格方块。
- 工具栏按钮的无障碍标签分别通过 `CloseLabel`、`PreviousLabel`、`NextLabel`、`ZoomInLabel`、`ZoomOutLabel`、`RotateLeftLabel` 与 `RotateRightLabel` 定制。

### 键盘操作

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | 未打开时在网格方块间导航；灯箱内未放大时切换上一张/下一张，放大后平移画面。 |
| `Enter` / `Space` | 在聚焦的网格方块上打开灯箱。 |
| `+` / `-` / `0` | 在灯箱中放大、缩小或重置为 `1×` 完整适应视图。 |
| `r` / `Shift+R` | 顺时针或逆时针旋转 `90°`。 |
| `Home` / `End` | 跳至第一张或最后一张照片。 |
| `Escape` | 关闭灯箱并将焦点返还给对应网格方块。 |

## API 参考

`LightboxGallery` 的公开属性、方法与回调：

| 属性 / 方法 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Images` | `IReadOnlyList<LightboxGalleryImage>?` | `null` | 展示的照片列表；为 `null` 时默认显示内置 12 张风景作品。 |
| `OpenIndex` | `int?` | `null` | 受控模式下当前打开的照片索引（关闭时为 `-1`）；为 `null` 时由内部管理。 |
| `DefaultOpenIndex` | `int` | `-1` | 非受控模式下的初始打开照片索引。 |
| `Columns` | `int` | `0` | 固定列数；`0` 表示根据 `MinTileWidth` 自动响应式排布列数。 |
| `MinTileWidth` | `double` | `160` | 触发响应式减列前的最小方块宽度（像素）。 |
| `TileAspectRatio` | `double` | `1` | 网格方块宽高比（`1.0` 为正方形，`1.5` 为 3:2 横向方块）。 |
| `Spacing` | `double` | `8` | 网格方块之间的间距（像素）。 |
| `MaxWidth` | `double?` | `null` | 网格容器的可选最大宽度（像素）。 |
| `MaxZoom` | `double` | `4` | 灯箱内相对适应尺寸的最大放大倍数（限制在 `1..16`）。 |
| `ShowFilmstrip` | `bool` | `false` | 是否在灯箱底栏显示缩略图胶片条。 |
| `Backdrop` | `Color?` | `null` | 自定义灯箱遮罩背景色；为 `null` 时使用 `#F00B0B0D`。 |
| `ReduceTransparency` | `bool` | `false` | 为 `true` 时关闭灯箱暗色遮罩的背景模糊效果。 |
| `Label` | `string` | `"Photos"` | 网格列表与灯箱对话框的无障碍名称（`aria-label`）。 |
| `ImageNameFormat` | `string` | `"Photo {0} of {1}"` | 照片位置播报格式（`{0}` 为从 1 开始的序号，`{1}` 为总数）。 |
| `CloseLabel` / `PreviousLabel` / `NextLabel` | `string` | `"Close"` / `"Previous photo"` / `"Next photo"` | 灯箱关闭与前后翻页按钮的无障碍标签。 |
| `ZoomInLabel` / `ZoomOutLabel` | `string` | `"Zoom in"` / `"Zoom out"` | 放大与缩小工具栏按钮的无障碍标签。 |
| `RotateLeftLabel` / `RotateRightLabel` | `string` | `"Rotate counter-clockwise"` / `"Rotate clockwise"` | 逆时针与顺时针旋转按钮的无障碍标签。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选动效等级覆盖；为 `null` 时读取 `ArcThemeManager`。 |
| `OnOpenIndexChanged` | `Action<int, LightboxGalleryImage>?` | `null` | 当前打开照片索引变化时触发（关闭时传入 `-1` 与 `null`）。 |
| `OnZoomChanged` | `Action<bool>?` | `null` | 在 `1×` 与放大状态之间切换时触发。 |
| `OnReady` | `Action<LightboxGallery>?` | `null` | 挂载完成时回传组件实例，用于代码驱动打开或缩放。 |
| `Count` / `CurrentOpenIndex` / `IsOpen` / `IsZoomed` / `RotationDegrees` | `int` / `bool` | `—` | 只读状态属性：图片总数、当前打开索引、打开/放大状态及旋转角度。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性字典。 |
| `Open(index)` / `Close()` | `void` | `—` | 命令式在指定索引处打开灯箱或关闭灯箱。 |
| `ZoomBy(factor)` / `ResetZoom()` | `void` | `—` | 按倍率相对缩放，或重置为 `1×` 适应屏幕视图。 |
| `RotateClockwise()` / `RotateCounterClockwise()` / `ResetRotation()` | `void` | `—` | 以 `90°` 为步进旋转当前照片，或重置为 `0°`。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用物理弹簧、共享元素飞行与连续过渡动画。 |
| `Reduced` | `1` | 减弱动效：用快速淡入淡出替代空间飞行与缩放弹性动画。 |
| `Off` | `2` | 关闭所有过渡动效，直接瞬时切换至目标状态。 |

### `LightboxGalleryImage`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 照片条目的稳定唯一标识符。 |
| `Title` | `string` | `""` | 照片短标题。 |
| `Caption` | `string?` | `null` | 在灯箱底部展示的图注说明文字。 |
| `Description` | `string?` | `null` | 辅助技术朗读的无障碍描述；为空时回退到 `Caption` 或 `Title`。 |
| `Source` | `Bitmap?` | `null` | 灯箱中展示的高清原图位图。 |
| `Thumbnail` | `Bitmap?` | `null` | 网格方块使用的可选小尺寸缩略图；为 `null` 时使用 `Source`。 |
| `Painter` | `Action<DrawingContext, Rect>?` | `null` | `Source` 为空时调用的自定义矢量绘制委托。 |
| `SceneIndex` | `int?` | `null` | 可选内置风景插画索引（`0..11`），用于离线矢量渲染。 |
| `AccentColor` | `Color?` | `null` | 程序化插画的可选天空/强调色覆盖。 |
| `AspectRatio` | `double` | `0` | 自然宽高比，用于在灯箱内预先确定画框比例。 |
| `Tag` | `object?` | `null` | 关联到此照片的任意自定义业务数据。 |

## 相关组件

- [Product gallery](/arc/product-gallery)：带缩略图条与悬停局部放大的单品多角度展示区。
- [Photo grid](/arc/photo-grid)：保留各自原始比例的等高行或瀑布流照片墙。
- [Card to article](/arc/card-to-article)：从卡片平滑飞出展开为完整阅读视图的共享元素转场。
- [Infinite moodboard](/arc/infinite-moodboard)：带惯性滑行的无限二维灵感画布。
- [Cover flow](/arc/cover-flow)：带镜像地面倒影的 3D 透视专辑封面轮播。

## 源码

- `src/AwA.Arc.Special.Visuals/Galleries/LightboxGallery.cs`
- NuGet 包：`AwAUI.Arc.Special`
