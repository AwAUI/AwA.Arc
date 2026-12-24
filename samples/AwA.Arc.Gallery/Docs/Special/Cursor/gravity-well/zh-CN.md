---
title: "Gravity well"
summary: "随指针产生引力坍缩弯曲的正方形图块网格：靠近指针的图块向中心倾斜、缩小并下沉，点击或按键可激发 900 px/s 向外扩散的冲击波。"
---

<Demo name="GravityWell" />

## 何时使用

`GravityWell` 将一组正方形图块排布为响应式网格，并在指针经过时像大质量天体弯曲时空一样扭曲周围图块。靠近引力中心（well）的图块会沿欠阻尼弹簧向内倾斜、缩小至约 `0.56×`、略微变暗并沉到外围图块下方；点击、轻触或按 `Space`/`Enter` 会以 900 px/s 向外发射一道冲击波，波前经过每个图块时将其推离震源并点亮 2 px 强调色边框环。未传 `Children` 时渲染带 `"Pulse"` 按钮的独立画布网格；传入 `Children` 时每个子节点都会被裁剪成圆角为 `TileCornerRadius` 的正方形图块。

- **团队成员墙、客户墙与合作伙伴墙**：以趣味互动的形式集中展示数十个头像、徽标或品牌块。
- **落地页灵感板与色卡展示**：用紧凑而富有生命力的区块体现作品集的丰富度。
- **轻量化交互贴纸或图标集合**：鼓励访客移动指针并点击激发波纹反馈。

## 何时不用

- **需要精确扫描与稳定点击目标的网格**（如文件选择器或操作面板）：图块会在指针接近时产生位移躲闪，请改用静态网格或[图片网格 (Photo grid)](/arc/photo-grid)。
- **包含数百条记录的大型画廊**：每个图块均维护独立弹簧仿真，建议控制在 30–60 个以内或使用虚拟化列表。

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

<GravityWell Label="团队成员" Columns="6" Gap="8" Radius="150" Strength="1">
    <div class="w-full h-full" style="background: #d9c2a5;" />
    <div class="w-full h-full" style="background: #b8c7a3;" />
    <div class="w-full h-full" style="background: #a9bcd6;" />
    <div class="w-full h-full" style="background: #d9b4be;" />
    <div class="w-full h-full" style="background: #c7c1d9;" />
    <div class="w-full h-full" style="background: #b9d4cf;" />
</GravityWell>
```

### C# 代码用法与响应冲击波

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var well = new GravityWell
{
    Label = "客户墙",
    Columns = 0, // 自动按最小图块宽度 MinTileSize (56 px) 尽可能多列填充
    MinTileSize = 56.0,
    Gap = 8.0,
    Radius = 150.0,
    Strength = 1.0,
    TileCornerRadius = 12f,
    Children = [.. BuildCustomerTiles()],
    OnPulse = e => ShuffleCustomers(e.Origin),
};

// 代码主动发射一道冲击波：
well.Pulse(new Point(180f, 120f));
```

### 列数自适应、作用半径与引力强度

- **自适应列数**：当传入 `Children` 且 `Columns` 保持为 `0`（默认）时，网格会在保证每个图块不窄于 `MinTileSize`（默认 56 px）的前提下自动填充最大列数，并扣除 `Gap`（默认 8 px）后均分宽度；仅当必须在所有视口保持固定列数时才显式指定 `Columns`。
- **作用半径与强度**：`Radius`（默认 150 px）决定引力井波及范围；`Strength`（默认 `1.0`，常见范围 `0`–`1.5`）调节向内倾斜与缩小的深度。
- **冲击波回调**：无论是点击、轻触、按 `Space`/`Enter` 还是调用 `Pulse(Point)`，均会触发 `OnPulsed`（`Point`）与 `OnPulse`（携带网格局部像素起点 `Origin` 的 `GravityWellPulseEventArgs`）。

## 结构与状态

1. **网格容器**：采用 CSS Grid（`repeat(auto-fill, minmax(MinTileSize, 1fr))` 或固定列数），每个图块槽位保持 `aspect-ratio: 1 / 1` 且永不改变 DOM 顺序，保证读屏遍历顺序稳定。
2. **图块裁剪壳与强调环**：按 `TileCornerRadius`（默认 12 px）裁剪子节点并垫以 `bg-surface-muted` 占位底色，外层包裹 2 px 强调色闪光环（圆角 `TileCornerRadius + 2px`）。
3. **独立画布模式**（未传 `Children` 时）：渲染 `Width × Height`（默认 `440 × 268`）的 `DrawingSurface` 示例网格（`Columns × Rows`），并附带 `"Pulse"` 按钮与提示页脚。

### 内容准则

建议使用约 30–60 张风格协调的正方形图片或色块，并用 `Label` 明确说明集合主题（如 `"团队"`、`"客户"`）。切勿在会位移躲避的图块内部放置需要精确点击的按钮或超链接。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **临界阻尼引力井与欠阻尼图块尾迹**：引力中心沿临界阻尼弹簧平滑跟随指针不冲过头，每个图块则沿各自轻阻尼弹簧响应——陷得越深倾斜越大、缩至约 `0.56×`、亮度降低并让出层叠顺序。
- **900 px/s 冲击波**：点击或按 `Space`/`Enter` 后扩散出的波前经过图块时将其推离震源、短暂收缩并闪亮 2 px 强调色描边环。
- **零 DOM 重建刷新**：每帧仅通过 `SetStyleOverride` 更新变换、透明度与 `z-index`（或重绘 `DrawingSurface`），所有弹簧静止后自动停帧省电。
- 遵循 `ArcThemeManager.MotionLevel`（及 `MotionLevelOverride`）：**Full** 播放完整引力坍缩与冲击波位移；**Reduced** 下图块原地不动，仅在冲击波经过时闪亮强调色边框环；**Off** 立即停止所有动效。

## 无障碍与键盘

- 渲染为由 `Label` 命名的可聚焦 `role="group"` 并设置 `aria-roledescription="gravity well"`；子图块内容保留各自语义名称与稳定的 DOM 阅读顺序。
- 键盘聚焦时引力井自动定位在当前图块上并显示 2 px 焦点环；鼠标点击聚焦不显示焦点环。

| 按键 | 操作 |
| --- | --- |
| `Tab` | 聚焦网格并将引力井定位到当前图块（`CurrentIndex`） |
| `ArrowLeft` / `ArrowRight` | 将键盘引力井移至上一个或下一个图块 |
| `ArrowUp` / `ArrowDown` | 将键盘引力井上移或下移一行 |
| `Home` / `End` | 将键盘引力井跳到第一个或最后一个图块 |
| `Space` / `Enter` | 以当前图块为中心发出一道冲击波 |

## API 参考

`GravityWell` 公开属性、回调与方法：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Columns` | `int` | `0` | 固定列数；传入 `Children` 时设为 `0` 表示按 `MinTileSize` 自动填充列数（独立画布默认 6 列）。 |
| `Gap` | `double` | `8` | 相邻图块之间的逻辑像素间距。 |
| `Height` | `float` | `268` | 独立画布模式的逻辑像素高度；富内容模式按正方形图块行数自然撑开。 |
| `Label` | `string` | `"Gravity well"` | 引力井网格分组的无障碍名称。 |
| `MinTileSize` | `double` | `56` | `Columns` 为 `0` 时允许的最小单个图块宽度（逻辑像素）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选实例级动效等级覆盖。 |
| `Radius` | `double` | `150` | 引力井作用半径（逻辑像素）。 |
| `Rows` | `int` | `4` | 未传入 `Children` 的独立画布模式下的行数。 |
| `Strength` | `double` | `1` | 引力吸力倍率（通常 `0` 到 `~1.5`）。 |
| `TileCornerRadius` | `float` | `12` | 每个正方形图块的圆角半径（逻辑像素）。 |
| `Width` | `float` | `440` | 显式逻辑像素宽度（独立模式默认 `440`；富内容模式未设置时自动填满容器宽度）。 |
| `OnPulse` | `Action<GravityWellPulseEventArgs>?` | `null` | 网格中发出冲击波时触发的强类型回调。 |
| `OnPulsed` | `Action<Point>?` | `null` | 网格中发出冲击波时触发，传入震源坐标 `Point`。 |
| `Children` | `NodeList?` | `null` | 任意子元素列表，每个子节点成为网格中的一个正方形图块。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `Style` | `string?` | `null` | 附加到根容器的内联 CSS 样式。 |
| `ColumnCount` | `int` | `只读` | 当前布局下实际的网格列数。 |
| `CurrentIndex` | `int` | `只读` | 当前键盘焦点所在图块的索引。 |
| `TileSize` | `double` | `只读` | 单个正方形图块的边长（逻辑像素）。 |

命令式方法：

- `void Pulse(Point origin)`：从网格局部坐标 `origin` 发射一道冲击波，并触发 `OnPulsed` 与 `OnPulse`。

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整引力弹簧形变、图块缩放/透明度/层级变化与冲击波闪环。 |
| `Reduced` | `1` | 图块保持静止，冲击波仅点亮 2 px 强调色边框环。 |
| `Off` | `2` | 关闭所有动效，图块静止且不绘制冲击波闪环。 |

### `GravityWellPulseEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Origin` | `Point` | `—` | 冲击波起点相对于网格左上角的逻辑像素坐标。 |

## 相关组件

- [点阵网格 (Dot grid)](/arc/dot-grid)：带光学透镜效果与点击涟漪的弹簧点阵背景。
- [图片轨迹 (Image trail)](/arc/image-trail)：随指针移动逐张弹出的图片轨迹平面。
- [轮播 (Carousel)](/arc/carousel)：适合逐张细看的媒体轮播视图。
- [卡片堆叠 (Card stack)](/arc/card-stack)：支持拖拽翻阅的层叠卡片组件。

## 源码

- `src/AwA.Arc.Special.Motion/Cursor/GravityWell.cs`
- NuGet 包：`AwAUI.Arc.Special`
