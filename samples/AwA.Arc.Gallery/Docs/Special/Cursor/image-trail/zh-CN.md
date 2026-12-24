---
title: "Image trail"
summary: "随指针划过弹出层叠图片画框的动效平面：图片沿轨迹带倾角弹性弹出，停留片刻后下沉淡隐，下方前景文案保持可读。"
---

<Demo name="ImageTrail" />

## 何时使用

`ImageTrail` 将指针移动转化为一串富有节奏感的图片画框轨迹。指针每移动 `Spacing` 像素（默认 72 px），就会在当前位置从 60% 缩放弹性弹出下一张画框，并随横向移动方向产生自然倾角；画框停留 `Lifetime`（默认 900 ms）后在 400 ms 内下沉并淡出。图片按顺序循环取自 `Sources`（未设置时默认使用十二幅内置风景插画），而放置在 `Children` 或 `Child` 中的标题等前景内容位于轨迹下方（`z-10`），轨迹消失后依然清晰可读。

- **作品集与设计工作室首屏**：用探索性的互动方式展示一组视觉作品，而非死板的静态网格。
- **活动、旅行与品牌专题页**：在一个主标题背后快速闪现多幅精彩瞬间。
- **邀请互动的留白区域**：配合居中的 `Hint` 文案或 `"Demo sweep"` 演示按钮激发访客划动探索。

## 何时不用

- **需要用户仔细端详或点选的图片列表**：每张画框仅停留约 1 秒，请改用[轮播 (Carousel)](/arc/carousel)或[照片网格 (Photo grid)](/arc/photo-grid)。
- **布满交互按钮的操作区**：轨迹图层浮在内容之上（`z-20`），图片停留期间会暂时遮挡视线。
- **纯触控且以点击为主的页面**：触屏上仅在手指按住拖动时生成轨迹，以免干扰页面正常上下滚动。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Motion 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Special

<ImageTrail Label="野外手记"
            Height="360"
            ImageSize="140"
            Spacing="72"
            ImageCornerRadius="12"
            Class="w-full">
    <text class="text-4xl font-semibold text-foreground">Field notes</text>
</ImageTrail>
```

### C# 代码用法、自定义图片与命令式触发

```csharp
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

var trail = new ImageTrail
{
    Label = "摄影精选",
    Height = 320f,
    ImageSize = 132f,
    Spacing = 68.0,
    Lifetime = TimeSpan.FromMilliseconds(900),
    MaxImages = 14,
    Sources =
    [
        new ImageTrailPicture { Image = photoBitmap1, Alt = "黎明山脊" },
        new ImageTrailPicture { SceneIndex = 2, AspectRatio = 4f / 3f, Alt = "琥珀色黄昏地平线" },
        new ImageTrailPicture
        {
            AspectRatio = 1f,
            Painter = (dc, box) => dc.FillRect(box, Color.FromRgb(42, 98, 128)),
        },
    ],
    Child = new Text("移动指针或点击 Demo sweep")
    {
        Class = "text-2xl font-semibold text-foreground",
    },
};

// 通过代码主动投放、演示扫过或清空：
trail.DropAt(new Point(220f, 125f));
trail.SweepDemo();
trail.Clear();
```

### 尺寸、间距与节奏

- `ImageSize`（默认 140 px）限定每张画框较长一边的像素长度，同时保持各自原始宽高比（`EffectiveAspectRatio`）。
- `Spacing`（默认 72 px）控制相邻两张图片间的指针行程；快速甩动时会自动沿路径等距插值投放，不会堆积成一团。
- `Lifetime`（默认 900 ms）控制图片在开始下沉 22 px 并淡出（400 ms）前的停留时长；`MaxImages`（默认 14）限制同屏最大图片数量，超出时最旧的先退场。

## 结构与状态

1. **前景内容层**（`Children` / `Child` / `Content` 或独立模式的 `Hint`）：居中位于轨迹下方（`z-10`），静止时保持清晰对比度。
2. **轨迹画布**（位于 `z-20` 的 `DrawingSurface`，`pointer-events-none`）：绘制带 `ShadowRaised` 阴影、`SurfaceMuted` 占位填充、画面内容与 1 px `BorderSubtle` 描边的圆角画框，并严格裁剪在根容器圆角内。
3. **演示扫过按钮**（无子元素且 `ShowDemoSweep` 为 `true` 或 `null` 时显示）：位于右下角的胶囊按钮，点击触发 `SweepDemo()`。

### 内容准则

建议在 `Sources` 中提供至少 6–12 张视觉风格协调的图片，避免快速重复；下方前景文案保持简短高对比度。若需要临时禁止产生图片轨迹，可传入空列表 `[]`。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **弹出与倾角**：新画框在 220 ms 内从 60% 大小带轻微过冲弹入，同时获得最多 ±6° 随机倾角与最多 ±4° 横向速度倾斜。
- **停留与下沉淡出**：停留 `Lifetime` 后在 400 ms 内向下沉降 22 px、略微缩小并淡出；全部画框在 `DrawingSurface` 上直接绘制，零每帧 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`（及 `MotionLevelOverride`）：**Full** 播放弹性弹出、速度倾角与下沉退场；**Reduced** 原地淡入淡出且不发生弹出缩放、倾斜或下沉；**Off** 完全关闭轨迹效果。

## 无障碍与键盘

- 外层容器为可聚焦的 `role="group"`（`TabIndex = 0`），由 `Label` 命名并标记 `aria-roledescription="image trail"`；画布上的装饰性轨迹画框设置 `aria-hidden="true"`，确保屏幕阅读器专注于 `Children` 内容。
- 键盘聚焦时在容器外缘 4 px 处绘制 2 px 焦点环。

| 按键 | 操作 |
| --- | --- |
| `Tab` | 聚焦图片轨迹平面（及独立模式下的 Demo sweep 按钮） |
| 方向键 | 驱动虚拟轨迹光标每次移动 24 px（按住 `Shift` 为 72 px） |
| `Enter` / `Space` | 在当前虚拟光标位置投下一张图片 |
| `Escape` | 立即清除屏幕上所有可见轨迹画框 |

## API 参考

`ImageTrail` 公开属性与方法：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Height` | `float` | `250` | 固定逻辑像素高度（独立模式默认 `250`；有子元素时回退按 `MinHeight` 自适应）。 |
| `Hint` | `string` | `"Glide cursor across the canvas"` | 独立无子元素模式下居中显示的提示文案。 |
| `ImageCornerRadius` | `float` | `12` | 每张弹出图片的圆角半径（逻辑像素）。 |
| `ImageSize` | `float` | `140` | 每张弹出图片较长一边的尺寸（逻辑像素）。 |
| `Label` | `string` | `"Image trail"` | 平面分组的无障碍名称。 |
| `Lifetime` | `TimeSpan` | `900ms` | 每张图片在下沉消失前的停留时长。 |
| `MaxImages` | `int` | `14` | 同屏最多保留的图片数量（超出时最旧的先退场）。 |
| `MaxWidth` | `float?` | `null` | 可选最大宽度（逻辑像素）。 |
| `MinHeight` | `float?` | `240` | 最小高度（逻辑像素）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选实例级动效等级覆盖。 |
| `ShowDemoSweep` | `bool?` | `null` | 控制右下角 `Demo sweep` 按钮显隐；无子元素时默认 `true`，有子元素时默认 `false`。 |
| `Spacing` | `double` | `72` | 连续投下两张图片之间所需的指针移动距离（逻辑像素）。 |
| `Width` | `float` | `440` | 固定逻辑像素宽度（独立模式且无宽度类名时默认 `440`）。 |
| `Cards` | `IReadOnlyList<ImageTrailCard>?` | `null` | 向后兼容的渐变艺术卡片数据源（在 `Sources` 为 `null` 时生效）。 |
| `Sources` | `IReadOnlyList<ImageTrailPicture>?` | `null` | 按顺序循环的图片集合；为 `null` 时默认使用 12 幅内置风景插画（传 `[]` 可禁止投放）。 |
| `Child` | `Node?` | `null` | `Children` 为空时渲染在轨迹下方的单个前景子元素。 |
| `Content` | `Node?` | `null` | `Child` 的别名属性。 |
| `Children` | `NodeList?` | `null` | 渲染在轨迹图层下方（`z-10`）的前景子元素集合。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `Style` | `string?` | `null` | 附加到根容器的内联 CSS 样式。 |
| `DroppedCount` | `int` | `只读` | 自启动以来累计投放的图片总数。 |
| `VisibleImages` | `int` | `只读` | 当前屏幕上仍可见的图片数量。 |

命令式方法：

- `void DropAt(Point point)`：在局部坐标 `point` 处手动投下一张图片。
- `void SweepDemo()`：沿平滑弧线自动扫过画布并留下一串带速度倾角的图片轨迹。
- `void Clear()`：立即清除屏幕上所有轨迹图片。

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧弹出、速度倾角与 22 px 下沉淡出动效。 |
| `Reduced` | `1` | 图片在原位干净地淡入淡出，无缩放弹出、倾斜或下沉。 |
| `Off` | `2` | 禁用轨迹：移动指针或键盘光标均不会生成图片。 |

### `ImageTrailCard` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 旧版渐变艺术卡片中显示的标题。 |
| `StartColor` | `Color` | `—` | 卡片背景渐变起始色。 |
| `EndColor` | `Color` | `—` | 卡片背景渐变结束色。 |
| `Tag` | `string` | `""` | 卡片上的可选标签文本。 |

### `ImageTrailPicture` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Image` | `Bitmap?` | `null` | 绘制在圆角画框内的可选位图图像。 |
| `SceneIndex` | `int?` | `null` | 可选内置风景插画索引（`0..11`）。 |
| `Painter` | `Action<DrawingContext, Rect>?` | `null` | 可选自定义矢量/像素绘制回调（在圆角裁剪区内调用）。 |
| `AspectRatio` | `float` | `4f / 3f` | 固有宽高比（提供 `Image` 时以位图实际像素比例为准）。 |
| `Alt` | `string?` | `null` | 可选描述性替代文本。 |
| `EffectiveAspectRatio` | `float` | `计算属性` | 用于将较长边适配至 `ImageSize` 的最终宽高比。 |

## 相关组件

- [引力井 (Gravity well)](/arc/gravity-well)：随指针产生坍缩弯曲与冲击波的方块网格。
- [点阵网格 (Dot grid)](/arc/dot-grid)：带透镜推力与涟漪的弹簧点阵背景。
- [轮播 (Carousel)](/arc/carousel)：适合逐张细致浏览图片的轮播组件。
- [照片网格 (Photo grid)](/arc/photo-grid)：图片需要稳定停留以供查看或点选的网格布局。

## 源码

- `src/AwA.Arc.Special.Motion/Cursor/ImageTrail.cs`
- NuGet 包：`AwAUI.Arc.Special`
