---
title: "Infinite moodboard 无限灵感画板"
summary: "支持惯性滑行、景深视差、围绕指针滚轮缩放与共享元素弹簧灯箱的无限二维环形灵感画布。"
---

<Demo name="InfiniteMoodboard" />

## 何时使用

`InfiniteMoodboard` 将摄影作品与视觉参考铺展在一张四向无缝循环的无限二维平面上，采用确定性的环形平铺算法，保证卡片零重叠且相邻不重复。拖拽松手后画布带着指数衰减的惯性继续滑行，每张卡片随景深呈现微妙的视差尾随与速度倾角；点击或激活任意卡片，它会以连续的共享元素弹簧形变展开占满画框、虚化背景，并支持下拉关闭或飞回原位。

- **创意参考与情绪板**：适合以自由漫游的方式浏览摄影、材质、配色与草图，而非自上而下线性阅读。
- **作品集与编辑式展陈**：让访客在空间画布中探索作品，并随时原地放大检视细节。
- **设计方向评审**：即使尚未传入外部图片或仍在加载，内置的 OKLCH 几何构图也会根据 `AccentColor` 立即呈现完整视觉。

## 何时不用

- **有严格顺序或需要检索的目录**：无限循环画布没有固定起点与终点；若需要阅读顺序或实时筛选，请使用 [Photo grid](/arc/photo-grid)。
- **需要高倍缩放与旋转工具的单图检视**：请改用 [Lightbox gallery](/arc/lightbox-gallery)。
- **单件商品的固定多角度缩略图**：请改用 [Product gallery](/arc/product-gallery)。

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

<InfiniteMoodboard Label="Studio reference board"
                   Height="420"
                   CellWidth="188"
                   CellHeight="208"
                   Gap="18"
                   ShowZoomControls="true"
                   ShowCaptions="true"
                   Items="@studies" />
```

### C# 示例

```csharp
using AwA.Arc.Special;
using AwAUI;

var studies = new[]
{
    new MoodboardItem
    {
        Id = "kiln-glaze",
        Title = "Kiln glaze No. 4",
        Caption = "Stoneware test tile fired in reduction at 1,280 °C.",
        AccentColor = Color.FromRgb(0xC9, 0x6A, 0x4B),
        AspectRatio = 0.78,
    },
    new MoodboardItem
    {
        Id = "harbour-dusk",
        Title = "Harbour dusk",
        Caption = "Sodium streetlamps reflecting across slack tide.",
        AccentColor = Color.FromRgb(0x2E, 0x4A, 0x7D),
        AspectRatio = 1.48,
    },
};

InfiniteMoodboard? boardRef = null;
var board = new InfiniteMoodboard
{
    Label = "Studio reference board",
    Height = 420f,
    CellWidth = 188f,
    CellHeight = 208f,
    Gap = 18f,
    Friction = 0.94,
    Items = studies,
    OnReady = instance => boardRef = instance,
    OnSelectionChanged = (_, next) => Console.WriteLine(next is null ? "画板视图" : $"正在查看 {next.Title}"),
    OnItemInvoked = (item, index) => Console.WriteLine($"激活 #{index}: {item.Title}"),
};
```

### 网格参数、惯性与缩放控制

- `CellWidth`（默认 `200`，范围 `48..800`）与 `CellHeight`（默认 `220`，范围 `48..800`）定义环形网格单个槽位尺寸，`Gap`（默认 `18`，范围 `0..160`）保证相邻卡片间的最小间距。
- `Friction`（默认 `0.94`，范围 `0.5..0.995`）控制 60Hz 基准帧下惯性滑行的速度保留系数。
- `ShowZoomControls`（默认 `true`）在右上角显示缩放与重置悬浮胶囊；`IsZoomEnabled` 为 `true` 时支持围绕光标位置的滚轮缩放及点击卡片全框展开。
- 通过 `OnReady` 获取组件实例后，可调用 `Open(item)`、`Close()`、`PanBy(dx, dy)`、`SetZoom(nextZoom, viewportPivot)` 与 `ResetView()` 进行命令式控制。

### 最佳实践

- 建议至少提供 8–12 个不同的 `MoodboardItem`，在宽视口下也能拉大环形平铺的重复间隔。
- 混搭竖版、方形与横版的 `AspectRatio`，赋予网格自然错落的编辑节奏。
- 为每张卡片填写 `Title`（可选 `Caption`），以便在展开底栏和无障碍朗读中提供清晰说明。
- 为自由漫游画布配套一个显式的 `Reset view` 按钮调用 `ResetView()`，方便用户随时平滑回到原点。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **惯性滑行与景深视差**：拖拽直接跟随指针，松手后按帧率无关的指数衰减（`Friction`）滑行；卡片带有确定的视差深度与微幅速度倾角，全程直接在 `DrawingSurface` 上重绘，零节点重建。
- **共享元素弹簧形变**：点击展开时卡片从当前实时槽位形变飞至全画幅，同时世界坐标点阵背景退后并虚化；向下拉过阈值或按 `Escape` 会沿原路径飞回槽位。
- **动效等级支持**：遵循 `ArcThemeManager.MotionLevel` — **Full** 启用惯性滑行、视差倾斜与共享元素弹簧；**Reduced** 改为原地快速交叉淡入淡出，取消滑行与倾角；**Off** 立即切换。

## 无障碍与键盘

- 画布视口暴露 `role="region"` 与取自 `Label` 的 `aria-label`。
- 右上角缩放 HUD 按钮均带有清晰的 `aria-label`（放大、缩小、重置视角）。
- 设为 `IsVisible = false` 的项目不会参与平铺，设为 `IsEnabled = false` 的项目不可被激活或展开。

### 键盘操作

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | 画板状态下平移画布；展开状态下 `ArrowLeft` / `ArrowRight` 切换上一张或下一张卡片。 |
| `Home` / `End` | 画板状态下重置视角或跳转末端；展开状态下跳至第一张或最后一张。 |
| `+` / `0` | 在画板上放大画布或重置缩放比例。 |
| `Enter` / `Space` | 激活/展开当前卡片，或在已展开状态下关闭。 |
| `Escape` | 关闭展开的大图并返回画布视角。 |

## API 参考

`InfiniteMoodboard` 的公开属性、方法与回调：

| 属性 / 方法 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<MoodboardItem>?` | `null` | 平铺在无限画布上的视觉项列表；为 `null` 时默认使用内置 12 组编辑研究卡片。 |
| `SelectedItem` | `MoodboardItem?` | `null` | 受控或初始展开的卡片项（为 `null` 时显示画板）。 |
| `Width` | `float?` | `null` | 可选显式视口宽度（像素）；为 `null` 时占满容器宽度（`w-full`）。 |
| `Height` | `float` | `420` | 视口高度（像素，最小钳制为 `240`）。 |
| `CellWidth` | `float` | `200` | 环形平铺网格单个槽位宽度（像素，范围 `48..800`）。 |
| `CellHeight` | `float` | `220` | 环形平铺网格单个槽位高度（像素，范围 `48..800`）。 |
| `Gap` | `float` | `18` | 相邻卡片槽位之间的最小间距（像素，范围 `0..160`）。 |
| `Friction` | `double` | `0.94` | 60Hz 基准帧下惯性滑行的速度保留系数（范围 `0.5..0.995`）。 |
| `IsZoomEnabled` | `bool` | `true` | 是否允许点击卡片全框展开及滚轮缩放。 |
| `ShowCaptions` | `bool` | `true` | 展开大图中是否在底部显示标题与说明胶囊。 |
| `ShowZoomControls` | `bool` | `true` | 是否在画布右上角显示缩放与重置视角 HUD 悬浮胶囊。 |
| `Label` | `string` | `"Moodboard"` | 灵感画板区域的无障碍名称（`aria-label`）。 |
| `OnSelectionChanged` | `Action<MoodboardItem, MoodboardItem>?` | `null` | 展开选中项打开、切换或关闭时触发，参数为 `(oldItem, newItem)`。 |
| `OnItemInvoked` | `Action<MoodboardItem, int>?` | `null` | 点击卡片或按 `Enter` / `Space` 激活时触发。 |
| `OnReady` | `Action<InfiniteMoodboard>?` | `null` | 挂载完成时回传组件实例，便于调用命令式接口。 |
| `IsExpanded` | `bool` | `false` | 只读属性，表示当前是否有卡片处于全框展开状态。 |
| `Class` | `string?` | `null` | 合并到外层容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性字典。 |
| `Open(item)` / `Close()` | `void` | `—` | 命令式展开指定卡片或关闭当前展开视图。 |
| `PanBy(dx, dy)` / `ResetView()` | `void` | `—` | 按像素偏移平移画布，或重置视角与缩放到原点 `(0, 0)`。 |
| `SetZoom(nextZoom, viewportPivot)` | `void` | `—` | 命令式设置画布缩放倍率，并可选指定视口锚点。 |

## 配套类型

### `MoodboardItem`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 可选稳定标识符，用于生成确定性的程序化构图与比例种子。 |
| `Title` | `string` | `""` | 卡片标题，显示在展开底栏中并供辅助技术朗读。 |
| `Caption` | `string?` | `null` | 展开视图底部显示的可选副标题或说明文案。 |
| `Image` | `Bitmap?` | `null` | 可选位图，采用 `UniformToFill` 裁切；为空时绘制 OKLCH 程序化构图。 |
| `Painter` | `Action<DrawingContext, Rect>?` | `null` | `Image` 为空时在裁切边界内执行的自定义矢量绘制委托。 |
| `AspectRatio` | `double` | `0` | 宽高比；保持 `0` 时采用图像自然比例或确定的编辑预设比例。 |
| `AccentColor` | `Color?` | `null` | 内置 OKLCH 程序化艺术构图使用的可选强调色种子。 |
| `IsEnabled` | `bool` | `true` | 该卡片是否允许聚焦、点击激活与展开。 |
| `IsVisible` | `bool` | `true` | 该卡片是否参与画布平铺及键盘导航。 |

## 相关组件

- [Lightbox gallery](/arc/lightbox-gallery)：从等大缩略图网格全屏打开可缩放的灯箱查看器。
- [Photo grid](/arc/photo-grid)：保留各自比例的等高行或瀑布流照片网格。
- [Cover flow](/arc/cover-flow)：带地面倒影的 3D 透视封面轮播。
- [Gradient mesh](/arc/gradient-mesh)：交互式网格渐变画布与动态氛围背景组件。

## 源码

- `src/AwA.Arc.Special.Visuals/Galleries/InfiniteMoodboard.cs`
- NuGet 包：`AwAUI.Arc.Special`
