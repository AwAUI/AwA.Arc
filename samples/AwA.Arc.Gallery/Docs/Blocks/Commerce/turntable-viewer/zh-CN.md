---
title: "360° 旋转展台"
summary: "配备精密铝制底座的玻璃音箱商品卡片：支持拖拽、滑动或方向键旋转 48 帧连续视角，具备帧间平滑混合与不同玻璃材质的无缝交叉淡化。"
---

<Demo name="Turntable viewer" />

## 何时使用

`TurntableViewer` 以 4:5 竖版 `DrawingSurface` 为舞台构建了一张 360° 交互式商品展示卡片。内置 Halden One 手工吹制玻璃音箱与拉丝铝制底座的 48 帧连续旋转渲染，支持指针/触控拖拽惯性滑行、键盘方向键旋转、底部拖拽提示向实时角度读数的原位淡化切换、三栏规格参数、带自绘玻璃色卡的材质单选组（`Frosted`、`Clear`、`Smoked`），以及按材质独立记录状态的 `"Add to bag"` 按钮。同时支持传入预解码的 `Bitmap` 帧序列以渲染真实摄影素材。

- **硬件旗舰或工业设计商品卡**：让访客从 360° 任意视角审视材质通透度、背部接口与内部声学结构。
- **多材质与配色对比**：切换材质时严格保留当前旋转角度，并通过残影层交叉淡化完成过渡。
- **高性能 60 Hz 交互陈列**：旋转期间直接重绘 `DrawingSurface` 并局部更新属性，不触发整棵节点树重建。

## 何时不用

- **仅需展示几张静态多角度照片**：请使用 [Product gallery](/arc/product-gallery) 或 [Carousel](/arc/carousel)。
- **需要拆解内部层级结构与零部件说明**：请使用 [Exploded view](/arc/exploded-view)。
- **包含尺码选择、配送标签与评论区的完整商品详情页**：请使用 [Product detail](/arc/product-detail)。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册 Arc 主题令牌与营销区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<TurntableViewer DefaultMaterial="clear"
                 Intro="true"
                 Class="py-4" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var viewer = new TurntableViewer
{
    Product = new TurntableProduct(
        Name: "Halden One",
        Price: "$690",
        Description: "Two way speaker sealed in hand blown glass.",
        Specs:
        [
            new("Output", "120 W"),
            new("Height", "32 cm"),
            new("Weight", "4.2 kg"),
        ]),
    DefaultMaterial = "smoked",
    Intro = true,
    OnMaterialChange = id => Console.WriteLine($"Switched finish: {id}"),
    OnAddToBag = id => Console.WriteLine($"Added finish {id} to bag"),
};
```

### 结构与交互机制

1. **4:5 旋转舞台（`arc-turntable-stage`）**：包含仅供屏幕阅读器使用的 `role="img"` 描述节点、`DrawingSurface` 渲染画布、同格叠加且无布局抖动的底部提示/角度读数层（如 `"90° · Right side"`），以及覆盖舞台的滑块交互层（`arc-turntable-handle`）。
2. **商品信息区（`arc-turntable-intro`）**：并排显示 `Product.Name` 与等宽数字 `Product.Price`，下方呈现 `Product.Description`。
3. **三栏规格行（`arc-turntable-specs`）**：在上下细边框之间以三列等宽网格展示最多三项 `TurntableSpec`。
4. **材质切换器（`arc-turntable-finishes`）**：采用漫游焦点的 `radiogroup`，内含平滑滑动高亮胶囊（`arc-turntable-finish-pill`）与 20×20 自绘玻璃圆形色卡（`PaintSwatch`）。
5. **加购操作按钮**：全宽主按钮独立记忆每种材质的加购状态，点击后切换为带对勾图标的 `"Added to bag"`。

### 拖拽、惯性滑行与自定义帧序列

- 在舞台上水平拖拽一个舞台宽度即旋转 180°（`frameCount / 2` 帧）。触控设备上会先检测 6 px 横向阈值（`touch-action: pan-y`）再捕获指针，确保页面纵向滚动不被误拦截。
- 轻甩松手后触发约 340 ms 的指数衰减惯性滑行（`CoastTauSeconds = 0.115`），最终平稳停靠在最近的整数帧上；旋转过程中通过 `DecomposeBlendedView` 连续混合相邻两帧。
- 可使用静态方法 `TurntableViewer.TurntableFrames(id, basePath, count)` 生成 48 帧路径，或在 `TurntableFrameSet` 中直接提供预解码的 `LightBitmaps` / `DarkBitmaps`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-focus-ring`, `--arc-foreground`, `--arc-radius-control`, `--arc-radius-surface`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## 动效

- **开场自动旋转**：当 `Intro` 为 `true` 且 `ArcThemeManager.MotionLevel` 为 `ArcMotionLevel.Full` 时，首次挂载会以三次缓入缓出曲线在 2.4 秒内完成一次平滑 360° 展示并回到 `0°`；任何指针或键盘操作都会立即中止开场动画。
- **惯性与材质切换**：甩动释放后按 340 ms 指数曲线滑行停靠；切换材质时会将旧材质冻结在相同角度的残影层上并在约 220 ms 内交叉淡出，同时选中胶囊按 `ArcMotionPresets.Morph` 弹簧滑移。
- **减弱与关闭动效**：通过 `UIClock` 遵循 `ArcThemeManager.MotionLevel`；在 **Reduced** 和 **Off** 模式下取消开场旋转与惯性滑行、直接对齐整数帧、清除残影淡出并将高亮胶囊瞬时就位。

## 无障碍与键盘

- **舞台滑块语义**：交互覆盖层暴露 `role="slider"`、`aria-label="Turn {Product.Name}"`、`aria-describedby`、`aria-orientation="horizontal"`、`aria-valuemin="0"`、`aria-valuemax`（48 帧时为 `352.5`）、`aria-valuenow` 与自然语言描述 `aria-valuetext`（如 `"90 degrees, right side"`）。
- **图像替代文本与实时播报**：`DrawingSurface` 标记为 `aria-hidden="true"`，由相邻的 `sr-only` `role="img"` 节点承载当前材质的 `Alt` 文案；切换材质和加入购物袋时会通过 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）播报结果。
- **材质单选组**：外层设置 `role="radiogroup"`（`aria-label="Glass finish"`），选项按钮设置 `role="radio"`、`aria-checked` 与漫游 `TabIndex`（当前项为 `0`，其余为 `-1`）。

### 键盘操作

| 按键 | 操作 |
| --- | --- |
| `ArrowRight` / `ArrowUp` | 在旋转舞台上向前转动一帧；在材质单选组中选中并聚焦下一个材质（循环）。 |
| `ArrowLeft` / `ArrowDown` | 在旋转舞台上向后转动一帧；在材质单选组中选中并聚焦上一个材质（循环）。 |
| `PageUp` / `PageDown` | 将舞台向前或向后旋转四分之一圈（90°）。 |
| `Home` | 将舞台重置到 `0°`（`Front`），或在材质组中跳至第一个材质。 |
| `End` | 将舞台旋转到 `180°`（`Back`），或在材质组中跳至最后一个材质。 |

## API 参考

`TurntableViewer` 的公开属性与方法（继承自 `AwAUI.UI.Component`）：

| 属性 / 方法 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Product` | `TurntableProduct` | `Halden One` | 商品标题、价格、描述以及最多三项规格参数。 |
| `Materials` | `IReadOnlyList<TurntableMaterial>` | `3 项` | 可选材质列表（默认为 `Frosted`、`Clear`、`Smoked`）及其帧序列。 |
| `Material` | `string?` | `null` | 受控模式下当前选中的材质 ID。 |
| `DefaultMaterial` | `string?` | `null` | 非受控模式下的初始材质 ID（默认取第一项）。 |
| `Intro` | `bool` | `true` | 首次挂载时是否播放 2.4 秒的开场 360° 展示旋转（受减弱动效与用户交互限制）。 |
| `OnMaterialChange` | `Action<string>?` | `null` | 用户切换材质时触发，参数为新材质 ID。 |
| `OnAddToBag` | `Action<string>?` | `null` | 点击 `"Add to bag"` 时触发，参数为当前激活的材质 ID。 |
| `Class` | `string?` | `null` | 合并到外层居中包装器上的额外 CSS 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `TurntableFrames(id, basePath, count)` | `static TurntableFrameSet` | `count = 48` | 辅助方法，生成 `{basePath}/light-{id}-00.webp`..`-47.webp` 及 `dark-{id}-...` 帧路径集合。 |

## 配套类型

### `TurntableProduct`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 与价格并排展示的商品名称。 |
| `Price` | `string` | `—` | 采用 `tabular-nums` 对齐展示的价格文本。 |
| `Description` | `string` | `—` | 显示在名称行下方的简短商品介绍。 |
| `Specs` | `IReadOnlyList<TurntableSpec>?` | `null` | 可选的规格参数列表，最多在三栏网格中展示三项。 |

### `TurntableSpec`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 弱化显示的规格名称（例如 `"Output"`）。 |
| `Value` | `string` | `—` | 采用 `tabular-nums` 渲染的规格数值（例如 `"120 W"`）。 |

### `TurntableMaterial`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 材质唯一标识，用于 `Material`、`OnMaterialChange` 与 `OnAddToBag`。 |
| `Name` | `string` | `—` | 显示在单选按钮上的材质名称。 |
| `Alt` | `string` | `—` | 暴露给 `role="img"` 节点的无障碍图像说明文本。 |
| `Frames` | `TurntableFrameSet?` | `null` | 该材质在浅色与深色主题下的帧资源路径或预解码 `Bitmap` 列表。 |
| `Swatch` | `TurntableSwatch?` | `null` | 该材质在浅色与深色主题下的色卡资源路径或预解码 `Bitmap`。 |

### `TurntableFrameSet`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Light` | `IReadOnlyList<string>` | `—` | 浅色主题下按顺序排列的帧图片路径或 URL 列表。 |
| `Dark` | `IReadOnlyList<string>` | `—` | 深色主题下按顺序排列的帧图片路径或 URL 列表。 |
| `LightBitmaps` | `IReadOnlyList<Bitmap>?` | `null` | 可选的预解码浅色主题 `Bitmap` 帧序列，提供后直接在舞台上混合绘制。 |
| `DarkBitmaps` | `IReadOnlyList<Bitmap>?` | `null` | 可选的预解码深色主题 `Bitmap` 帧序列，提供后直接在舞台上混合绘制。 |

### `TurntableSwatch`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Light` | `string` | `—` | 浅色主题色卡图片路径或 URL。 |
| `Dark` | `string` | `—` | 深色主题色卡图片路径或 URL。 |
| `LightBitmap` | `Bitmap?` | `null` | 可选的预解码浅色主题色卡位图。 |
| `DarkBitmap` | `Bitmap?` | `null` | 可选的预解码深色主题色卡位图。 |

## 相关组件

- [Product gallery](/arc/product-gallery)：带缩略图切换和放大查看的多角度商品图库。
- [Exploded view](/arc/exploded-view)：交互式硬件爆炸视图，用于拆解展示内部结构。
- [Carousel](/arc/carousel)：带前后翻页控制与指示器的幻灯片媒体轮播。
- [Wallet card](/arc/wallet-card)：支付卡组件，支持冻结结霜、卡号显隐复制与月度消费额度。
- [Seat map](/arc/seat-map)：交互式场馆选座图，带价格档位图例与费用明细。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/TurntableViewer.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
