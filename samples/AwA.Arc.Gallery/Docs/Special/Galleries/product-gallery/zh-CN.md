---
title: "Product gallery 商品图库"
summary: "带三槽位弹簧滑动舞台、指针跟随悬停放大、触控惯性滑动与缩略图导航条的多角度商品展示组件。"
---

<Demo name="ProductGallery" />

## 何时使用

`ProductGallery` 适用于商品详情页顶部的核心媒体展示区。主舞台呈现当前选中的商品角度，其余角度排列在下方或侧边的缩略图条（`ThumbnailPlacement`）中。鼠标或手写笔移入主舞台时，画面会按 `ZoomScale` 倍率平滑放大并紧随指针移动，让买家无需打开弹窗即可看清面料纹理、釉面质感或标签小字；在触控设备上，横向滑动可按 1:1 跟随手指并在松手后保留甩动惯性切换角度。

- **电商商品详情页**：将商品多角度图、材质微距特写与场景图集中于一处，配合右侧价格与规格选择使用。
- **二手交易与房源信息页**：每一张实拍角度图都需要快速切换并放大核验细节。
- **颜色与材质款式切换**：当用户切换不同颜色或釉面款式时，替换 `Images` 同时保持当前查看的角度索引（`SelectedIndex`）不变。

## 何时不用

- **浏览大量独立照片或相册**：需要全屏网格与逐张弹出灯箱查看时，请改用 [Lightbox gallery](/arc/lightbox-gallery)。
- **混排多比例文章配图**：保留各自原始比例的等高行或瀑布流网格请使用 [Photo grid](/arc/photo-grid)。
- **前后效果对比展示**：需要用可拖拽分割线对比两张同视角图片时，请使用 [Image compare](/arc/image-compare)。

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

<ProductGallery Label="Speckled stoneware mug"
                MaxWidth="440"
                AspectRatio="1"
                ThumbnailPlacement="ProductGalleryThumbnailPlacement.Bottom"
                Stretch="ProductGalleryStretch.Uniform"
                ZoomScale="2"
                Images="@mugImages" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var mugImages = new[]
{
    new ProductGalleryImage { Id = "front", Title = "Front", Description = "Oat glaze. Front, handle on the right", ViewIndex = 0, GlazeIndex = 0 },
    new ProductGalleryImage { Id = "side", Title = "Side", Description = "Handle side profile", ViewIndex = 1, GlazeIndex = 0 },
    new ProductGalleryImage { Id = "glaze", Title = "Glaze", Description = "Close-up of the speckled glaze", ViewIndex = 2, GlazeIndex = 0 },
};

ProductGallery? galleryRef = null;
var gallery = new ProductGallery
{
    Label = "Speckled stoneware mug",
    MaxWidth = 560f,
    ThumbnailPlacement = ProductGalleryThumbnailPlacement.Left,
    AspectRatio = 1.25,
    ZoomScale = 2.5,
    Images = mugImages,
    OnReady = g => galleryRef = g,
    OnSelectionChanged = (idx, img) => Console.WriteLine($"当前视角 {idx}: {img.Description}"),
    OnZoomChanged = zoomed => Console.WriteLine($"悬停放大: {zoomed}"),
};
```

### 缩略图位置、画面填充与悬停放大

- `ThumbnailPlacement` 控制缩略图条的位置：`Bottom`（默认底部横向行）、`Left` / `Start`（左侧纵向列）或 `End`（右侧纵向列）。
- `AspectRatio`（默认 `1.0`）与 `Stretch`（`Uniform`、`UniformToFill`、`Fill`、`None`）共同决定主舞台比例及图片在浅色底板上的适配方式。
- `ZoomScale`（默认 `2.0`，限制在 `1..6`）设置悬停放大倍率；将 `IsHoverZoomEnabled` 设为 `false` 或将 `ZoomScale` 设为 `1.0` 可关闭悬停放大。

### 款式同步与命令式导航

切换商品款式或配色时，更新 `Images` 并保持 `SelectedIndex` 同步，即可在更换款式的同时维持用户当前所选角度。通过 `OnReady` 捕获实例后，可调用 `Select(index)`、`SelectNext()` 或 `SelectPrevious()`，并读取 `Count`、`SelectedImage` 与 `IsZoomed`。

### 最佳实践

- 将最简洁直观的正面主图排在 `Images` 第一位，作为初始默认视图。
- 传入至少为主舞台显示尺寸 `2×` 分辨率的 `Source` 图片，保证 `ZoomScale` 放大后依然清晰锐利。
- 不同配色或材质款式的图片序列应保持一致的拍摄角度顺序，以便切换款式时 `SelectedIndex` 无缝对应。
- 为每张 `ProductGalleryImage` 填写准确的 `Description`，供屏幕阅读器朗读，避免把重要参数仅写在图片中。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **三槽位弹簧滑动舞台**：切换缩略图或点击翻页箭头时，新图片在 `DrawingSurface` 上通过临界阻尼弹簧从对应方向滑入，跨越多张跳转时仅在起止两张可见画面之间滑动，零节点重建。
- **触控滑动与悬停放大**：触控拖动 1:1 跟随手指并在首尾施加橡皮筋阻力，滑动过半或速度超过 `360 px/s` 时平滑切换；鼠标悬停在 `240 ms` 内逐渐放大至指针锚点并隐藏浮层箭头与计数，离开时在 `160 ms` 内平滑复原。
- **动效等级支持**：基于 `UIClock` 驱动并遵循 `ArcThemeManager.MotionLevel`（或实例级 `MotionLevel`）— **Full** 启用弹簧滑动与渐进放大，**Reduced** 改为 `160 ms` 交叉淡入淡出与瞬时缩放，**Off** 立即切换。

## 无障碍与键盘

- 主舞台容器暴露 `role="region"`、`aria-roledescription="carousel"` 与取自 `Label` 的 `aria-label`。
- 缩略图条暴露 `role="group"` 与 `aria-label="Thumbnails"`，内部缩略图按钮采用漫游 `TabIndex`、`aria-current` 与基于 `ImageNameFormat` 格式化的 `aria-label`（如 `"Image 2 of 5"`）。
- 左右翻页浮层按钮具备 `PreviousLabel`、`NextLabel` 与边界状态 `aria-disabled`。

### 键盘操作

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 切换到上一张或下一张角度图（当缩略图条位于 `Left` / `End` 纵向排列时，焦点在缩略图条内使用 `ArrowUp` / `ArrowDown`）。 |
| `Home` / `End` | 跳转至第一张或最后一张商品图片。 |
| `Tab` | 在主舞台区域与当前选中的缩略图按钮之间移动焦点。 |
| `Escape` | 立即退出当前的悬停放大状态。 |

## API 参考

`ProductGallery` 的公开属性、方法与回调：

| 属性 / 方法 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Images` | `IReadOnlyList<ProductGalleryImage>?` | `null` | 展示的商品角度集合；为 `null` 时默认展示内置 5 视角粗陶马克杯图组。 |
| `SelectedIndex` | `int?` | `null` | 受控模式下当前选中的图片索引；为 `null` 时由组件内部管理。 |
| `DefaultSelectedIndex` | `int` | `0` | 非受控模式下的初始选中图片索引。 |
| `ZoomScale` | `double` | `2` | 悬停放大倍率（限制在 `1..6`；设为 `1` 时禁用放大）。 |
| `IsHoverZoomEnabled` | `bool` | `true` | 是否在鼠标或手写笔移入主舞台时启用跟随放大。 |
| `ThumbnailPlacement` | `ProductGalleryThumbnailPlacement` | `Bottom` | 缩略图条位置（`Bottom`、`Left` / `Start` 或 `End`）。 |
| `Stretch` | `ProductGalleryStretch` | `Uniform` | 图片在主舞台框内的缩放填充模式。 |
| `AspectRatio` | `double` | `1` | 主舞台宽高比（`1.0` 为正方形，`1.25` 为 5:4 宽幅）。 |
| `MaxWidth` | `float?` | `null` | 可选图库最大宽度（像素；底部缩略图默认 `440`，侧边缩略图默认 `560`）。 |
| `StageWidth` | `float?` | `null` | 可选显式主舞台宽度（像素），设置后会覆盖由 `MaxWidth` 推导的宽度。 |
| `Label` | `string` | `"Product images"` | 图库舞台的无障碍名称（`aria-label`）。 |
| `ImageNameFormat` | `string` | `"Image {0} of {1}"` | 图片位置播报格式（`{0}` 为从 1 开始的序号，`{1}` 为总数）。 |
| `PreviousLabel` / `NextLabel` | `string` | `"Previous image"` / `"Next image"` | 主舞台上一张/下一张按钮的无障碍标签。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选动效等级覆盖；为 `null` 时跟随 `ArcThemeManager`。 |
| `OnSelectionChanged` | `Action<int, ProductGalleryImage>?` | `null` | 当前选中图片索引变化时触发。 |
| `OnZoomChanged` | `Action<bool>?` | `null` | 进入或退出悬停放大状态时触发。 |
| `OnReady` | `Action<ProductGallery>?` | `null` | 挂载完成时回传组件实例，用于代码驱动切换视角。 |
| `Count` / `SelectedImage` / `IsZoomed` | `int` / `ProductGalleryImage?` / `bool` | `—` | 只读状态属性：图片总数、当前图片对象及放大状态。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性字典。 |
| `Select(index)` / `SelectNext()` / `SelectPrevious()` | `bool` | `—` | 命令式切换至指定索引、下一张或上一张商品图。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用弹簧滑动与渐进式悬停放大动效。 |
| `Reduced` | `1` | 减弱动效：用 `160 ms` 淡入淡出替代滑动弹簧并瞬时切换放大倍率。 |
| `Off` | `2` | 关闭所有动效，立即瞬时切换角度与缩放状态。 |

### `ProductGalleryImage`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 此商品视角的可选稳定标识符。 |
| `Title` | `string` | `""` | 此商品视角的可选短标题。 |
| `Description` | `string?` | `null` | 供屏幕阅读器与界面反馈使用的角度描述。 |
| `AccentColor` | `Color?` | `null` | `Source` 为空时程序化渲染的可选强调色调。 |
| `Source` | `Bitmap?` | `null` | 主舞台显示的高清商品图位图。 |
| `Thumbnail` | `Bitmap?` | `null` | 缩略图条使用的可选小图位图；为 `null` 时回退使用 `Source`。 |
| `Painter` | `Action<DrawingContext, Rect>?` | `null` | 主舞台视角的自定义矢量绘制委托。 |
| `ThumbnailPainter` | `Action<DrawingContext, Rect>?` | `null` | 缩略图方块的自定义矢量绘制委托。 |
| `ViewIndex` | `int?` | `null` | 内置粗陶马克杯渲染的视角索引（`0..4`）。 |
| `GlazeIndex` | `int?` | `null` | 内置粗陶马克杯渲染的釉色索引（`0` = Oat，`1` = Tide，`2` = Terracotta）。 |

### `ProductGalleryStretch`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Uniform` | `0` | 保持纵横比并将整张图片完整容纳在舞台中（默认）。 |
| `UniformToFill` | `1` | 保持纵横比并填满舞台，均匀裁切溢出边缘。 |
| `Fill` | `2` | 拉伸图片以精确填满舞台边界。 |
| `None` | `3` | 按原始像素尺寸居中显示图片，不进行缩放。 |

### `ProductGalleryThumbnailPlacement`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Bottom` | `0` | 在主舞台下方显示水平缩略图行（默认）。 |
| `Left` | `1` | 在主舞台左侧显示纵向缩略图列。 |
| `Start` | `1` | `Left` 的别名，适配起始边布局语义。 |
| `End` | `2` | 在主舞台右侧（末尾边）显示纵向缩略图列。 |

## 相关组件

- [Lightbox gallery](/arc/lightbox-gallery)：点击缩略图网格展开全视口缩放灯箱的图库组件。
- [Photo grid](/arc/photo-grid)：保留各自原始比例的等高行与瀑布流照片网格。
- [Image compare](/arc/image-compare)：带可拖拽对比分割线的前后图像对比舞台。
- [Turntable viewer](/arc/turntable-viewer)：支持 48 帧连续 360° 旋转的商品展台卡片。
- [Product detail](/arc/product-detail)：包含规格选择与加购流程的完整商品详情区块。

## 源码

- `src/AwA.Arc.Special.Visuals/Galleries/ProductGallery.cs`
- NuGet 包：`AwAUI.Arc.Special`
