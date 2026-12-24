---
title: "Photo grid 摄影照片网格"
summary: "不裁切画面的等高行与瀑布流照片网格，支持原地放大展开单张照片及集合变更时的实时 FLIP 弹簧重排。"
---

<Demo name="PhotoGrid" />

## 何时使用

`PhotoGrid` 将摄影照片紧贴边缘排列而不裁切原始构图。在默认的 `Justified` 等高行模式下，每行持续加入照片直至按 `RowHeight` 超出容器宽度，随后将该行照片等比缩放使左右边缘严丝合缝；在 `Masonry` 瀑布流模式下，每张照片按各自比例落入当前最短的一列。点击或用键盘选中任意照片时，它会在独立行上横跨展开大图，其余照片随之平滑让位；当绑定 `ObservableCollection<PhotoGridPhoto>` 时，增删、重排与切换布局都会触发流畅的原地 FLIP 弹簧重排。

- **相册与相机胶卷**：同时展示竖版、方形与横版等多种比例且不希望裁切画面的照片集。
- **摄影作品集与视觉档案**：每张图片原始画幅与构图都很重要的编辑型网格展示。
- **动态搜索结果与实时图流**：依托 `ObservableCollection<T>` 在浏览过程中不断新增、移除或排序的图片墙。

## 何时不用

- **需要全屏暗色灯箱与双指/滚轮细看**：若用户需要进入独立对话框进行高倍缩放与旋转，请使用 [Lightbox gallery](/arc/lightbox-gallery)。
- **带标题与操作按钮的等大卡片网格**：包含复杂文本、价格或按钮的卡片更适合通用网格布局而非无边框照片墙。
- **单件商品的多角度展示**：需要与商品信息并排展示缩略图条与悬停放大镜时，请使用 [Product gallery](/arc/product-gallery)。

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

<PhotoGrid Label="Walking trip photos"
           Layout="PhotoGridLayout.Justified"
           RowHeight="160"
           Spacing="6"
           ShowCaptionOnHover="true"
           Photos="@photos" />
```

### C# 示例

```csharp
using System.Collections.ObjectModel;
using AwA.Arc.Special;

var photos = new ObservableCollection<PhotoGridPhoto>
{
    new PhotoGridPhoto { Id = "ridge", Title = "Dawn ridge", Description = "First light on the ridge", AspectRatio = 1.5, SceneIndex = 0 },
    new PhotoGridPhoto { Id = "tower", Title = "Signal tower", Description = "The old stone signal tower", AspectRatio = 0.75, SceneIndex = 1 },
    new PhotoGridPhoto { Id = "dunes", Title = "Noon dunes", Description = "Wind lines on the dunes at noon", AspectRatio = 1.78, SceneIndex = 3 },
};

var grid = new PhotoGrid
{
    Label = "Walking trip photos",
    Layout = PhotoGridLayout.Justified,
    RowHeight = 160f,
    Spacing = 6f,
    Photos = photos,
    OnSelectionChanged = (index, photo) => Console.WriteLine(index < 0 ? "已收起" : $"已展开: {photo?.Title}"),
};
```

### 等高行与瀑布流布局

- **`PhotoGridLayout.Justified`**（默认）：以 `RowHeight`（默认 `200`）为目标行高填充每一行，并将满行照片整体缩放以严密对齐网格宽度；末尾未满行保留目标行高。
- **`PhotoGridLayout.Masonry`**：按 `ColumnWidth`（默认 `220`）划分等宽列，并将每张照片按自然比例放入当前最短的一列中。

### 实时集合重排与原地展开

向 `Photos` 传入 `ObservableCollection<PhotoGridPhoto>` 后，新增照片会从 `92%` 缩放比例原地淡入生长，删除照片在原处淡出，移动与切换布局则会平滑滑行至新坐标。点击照片（或按 `Enter` / `Space`）会将其在独立一行中宽幅展开（最大高度受 `SelectedMaxHeight` 默认 `520` 限制），再次点击或按 `Escape` 收起。若仅作静态排版，可设置 `IsSelectionEnabled = false`；传入 `SelectedIndex` 可实现受控展开。

### 最佳实践

- 尽可能为每张 `PhotoGridPhoto` 填写 `AspectRatio`，使网格在位图加载完成前即计算出精确位置，避免加载后跳动。
- 根据页面常见宽度选择合适的 `RowHeight`，保证每行能容纳 3 至 5 张照片。
- 为每张照片填写 `Description`，兼顾屏幕阅读器朗读与悬停/选中时的底部图注展示。
- 在 `Justified` 模式下避免将极窄竖图或超宽全景图与普通小图混排在同一行，以免单行被过度拉伸或压扁。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **FLIP 弹簧重排**：窗口缩放、选中展开、切换布局或集合增删时，每张照片都会在单一 `DrawingSurface` 上以 `0.5 s` 临界阻尼弹簧从当前实时矩形平滑滑行至新矩形，过程中零节点重建。
- **集合增删过渡**：新增照片从 `92%` 放大并淡入；移除的照片在最后所在位置淡出，周围照片同步让位或补齐空隙。
- **动效等级支持**：遵循 `ArcThemeManager.MotionLevel` — **Full** 播放连续弹簧重排；**Reduced** 取消空间滑行并在新位置快速交叉淡入（`240 ms`）；**Off** 立即瞬时重排。

## 无障碍与键盘

- 舞台容器暴露 `role="list"` 与取自 `Label` 的 `aria-label`，并在键盘焦点移动时实时更新基于 `ImageNameFormat` 格式化的 `aria-valuetext`（如 `"Photo 4 of 18"`）。
- 整个网格作为单个 Tab 停靠点，支持空间感知的方向键导航（`ArrowUp` / `ArrowDown` 会定位当前布局中正上方或正下方最近的照片）。

### 键盘操作

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 按照片顺序移动焦点至上一张或下一张。 |
| `ArrowUp` / `ArrowDown` | 按空间位置移动焦点至上方或下方最近的一张照片。 |
| `Home` / `End` | 跳转焦点至第一张或最后一张照片。 |
| `Enter` / `Space` | 原地展开聚焦的照片，或收起已选中的照片。 |
| `Escape` | 收起当前展开的照片。 |

## API 参考

`PhotoGrid` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Photos` | `IReadOnlyList<PhotoGridPhoto>?` | `null` | 要展示的照片列表；支持传入 `ObservableCollection<PhotoGridPhoto>` 触发实时 FLIP 重排，为 `null` 时使用内置风景照片集。 |
| `Layout` | `PhotoGridLayout` | `PhotoGridLayout.Justified` | 布局模式：等高对齐行（`Justified`）或等宽瀑布流列（`Masonry`）。 |
| `RowHeight` | `float` | `200` | 等高行模式下的目标行高（像素）。 |
| `ColumnWidth` | `float` | `220` | 瀑布流模式下单列最小宽度（像素），宽度不足时自动减列。 |
| `Spacing` | `float` | `6` | 照片之间水平与垂直方向的间距（像素）。 |
| `SelectedIndex` | `int?` | `null` | 受控模式下展开的照片索引（`-1` 表示无选中）；为 `null` 时由内部管理。 |
| `DefaultSelectedIndex` | `int` | `-1` | 非受控模式下的初始选中照片索引。 |
| `IsSelectionEnabled` | `bool` | `true` | 是否允许点击或按 `Enter` / `Space` 原地展开照片。 |
| `SelectedMaxHeight` | `float` | `520` | 照片选中展开后的最大高度（像素）。 |
| `ShowCaptionOnHover` | `bool` | `true` | 悬停或选中照片时是否在底部显示渐变图注遮罩。 |
| `Label` | `string` | `"Photos"` | 照片网格的无障碍名称（`aria-label`）。 |
| `ImageNameFormat` | `string` | `"Photo {0} of {1}"` | 位置播报格式字符串（`{0}` 为从 1 开始的序号，`{1}` 为总数）。 |
| `OnSelectionChanged` | `Action<int, PhotoGridPhoto>?` | `null` | 选中照片变化时触发，参数为 `(newIndex, photo)`。 |
| `OnSelectionIndicesChanged` | `Action<int, int, PhotoGridPhoto>?` | `null` | 选中照片变化时触发，参数为 `(oldIndex, newIndex, photo)`。 |
| `Count` | `int` | `0` | 只读属性，返回当前网格中排布的照片数量。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性字典。 |

## 配套类型

### `PhotoGridLayout`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Justified` | `0` | 等高对齐行：按目标行高排满宽度后整体等比缩放对齐两端，保留各自比例；末行保持目标行高。 |
| `Masonry` | `1` | 瀑布流列：等宽分列，每张照片按自身高度顺次插入当前最短的一列。 |

### `PhotoGridPhoto`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 照片的可选稳定唯一标识符。 |
| `Title` | `string` | `""` | 悬停与选中底部图注展示的短标题。 |
| `Description` | `string?` | `null` | 供辅助技术朗读及底部图注显示的详细描述。 |
| `AspectRatio` | `double` | `0` | 宽高比；保持 `0` 时在提供位图后采用其原始比例，此前默认按 `1.5`（3:2）排布。 |
| `AccentColor` | `Color?` | `null` | 程序化插画的可选强调色覆盖。 |
| `Image` | `Bitmap?` | `null` | 可选真实摄影位图，按 `UniformToFill` 裁切绘制。 |
| `SceneIndex` | `int?` | `null` | 可选内置风景插画索引（`0..11`）。 |
| `Painter` | `Action<DrawingContext, Rect>?` | `null` | 可选自定义矢量绘制委托。 |
| `Tag` | `object?` | `null` | 关联到此照片的任意自定义业务数据。 |

## 相关组件

- [Lightbox gallery](/arc/lightbox-gallery)：从统一缩略图网格全屏打开可缩放灯箱的图库组件。
- [Product gallery](/arc/product-gallery)：带缩略图条与悬停放大的商品展示区。
- [Card to article](/arc/card-to-article)：从故事卡片展开为完整阅读页的共享元素转场。
- [Infinite moodboard](/arc/infinite-moodboard)：可惯性漫游的无限二维灵感画布。
- [Folder stack](/arc/folder-stack)：悬停或点击扇形展开照片的文件夹堆叠组件。

## 源码

- `src/AwA.Arc.Special.Visuals/Galleries/PhotoGrid.cs`
- NuGet 包：`AwAUI.Arc.Special`
