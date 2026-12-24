---
title: "Cursor trail draw"
summary: "交互式草图白板：墨迹随笔压或速度变细并两端收尖，激光笔轨迹自动淡出，手绘的方框、圆、三角形与直线在抬笔时沿弹簧吸附成规整图形。"
---

<Demo name="CursorTrailDraw" />

## 何时使用

`CursorTrailDraw` 是一块带有浮动工具栏的小型交互式草图白板。墨迹通过子步进指数平滑跟随指针，宽度取自手写笔压或指针移动速度（快速扫画线条更细，起笔与收笔自动收尖）。开启图形吸附时，抬笔瞬间手绘的圆、椭圆、矩形、正方形、三角形、四边形和直线会沿弹簧弹成规整图形，同时画板顶部浮出 `"Keep original"` 标签支持一键退回原笔迹；切换为激光笔后则会留下一道自细渐隐的演示轨迹，不会在白板上留下永久元素。

- **设计评审、架构规划与教学讲解**：快速勾勒框图、连线与圆圈并自动整理齐整。
- **实时演示与产品导览**：用激光笔边讲边圈画重点，轨迹讲完即自动消失。
- **交互式落地页与功能体验区**：让访客无需打开完整绘图软件即可即刻试画图形识别效果。

## 何时不用

- **采集正式签名**：请使用[签名板 (Signature pad)](/arc/signature-pad)，它专为流畅签字与图像导出设计。
- **在截图或设计稿上固定批注评论**：应将评论锚定在媒体图层上。
- **需要多选、图层、文本框或无限缩放画布的完整矢量编辑器**：请使用专用画布编辑工具。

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

<CursorTrailDraw Label="发布计划草图"
                 PlaysIntro="true"
                 PenSize="4"
                 Smoothing="0.5"
                 OnItemsChanged="@HandleItemsChanged" />
```

### C# 代码用法与保存草图

`OnItemsChanged` 会在每次落笔、吸附成形、恢复原笔迹（`KeepAsDrawn`）、撤销或清空时触发。每条 `CursorTrailDrawItem` 的中心线点集均以固定 1000 单位宽的白板坐标系（`UnitsWide = 1000.0`）存储，因此草图可在任意尺寸白板间等比还原。通过 `OnReady` 拿到实例后，可调用 `SetItems(...)` 加载已有草图（不会重复触发 `OnItemsChanged`），或调用 `Undo()`、`Clear()`、`KeepAsDrawn()` 与 `PlayIntro()`。

```csharp
using AwA.Arc.Special;

var board = new CursorTrailDraw
{
    Label = "引导页评审白板",
    PlaysIntro = false,
    Inks =
    [
        new CursorTrailDrawInk("ink", "墨黑"),
        new CursorTrailDrawInk("accent", "强调色"),
    ],
    OnItemsChanged = (change, item, allItems) =>
    {
        savedSketch = allItems;
    },
};
```

### 墨水色板、工具与手感调优

- **墨水色板**：未设置 `Inks` 时默认提供 Ink、Accent 与 Red 三种；`Color` 为 `null` 时会自动映射主题令牌（`"accent"` 使用 `AccentColor` 或主题强调色，`"red"` 使用危险色，其余使用主题前景色）。
- **受控与非受控**：可通过 `Tool`、`SelectedInkId` 和 `IsSnapEnabled` 进行外部受控，也可交由底部浮动工具栏自行管理。
- **参数调节**：`PenSize` 设置半压基准线宽（默认 4 px）；`Smoothing`（0..1，默认 0.5）控制笔尖平滑滞后（0.5 时约 21.2 ms）；`LaserFade`（默认 700 ms）控制激光尾迹留存时长；`Speed` 等比缩放吸附弹簧、激光淡出与开场动画速度。

## 结构与状态

1. **标题栏**：左侧为 `Label` 标题（`aria-level="3"`），右侧为等宽数字显示的实时元素计数。
2. **白板画布**：按 1000 单位宽缩放的 `DrawingSurface`（宽屏 16:10，560 px 以下自动切换为 4:5），自带点阵底纹、空板提示 `Hint` 与礼貌型 `aria-live` 状态播报。
3. **浮动吸附提示条**：图形吸附完成后在顶部居中淡入，点击 `"Keep original"` 按钮即可沿同一弹簧恢复原始手绘笔画（`KeepAsDrawn()`）。
4. **浮动工具栏**：集中放置钢笔/激光笔切换、墨水色板、图形吸附开关、撤销与清空按钮。

### 内容准则

为每块白板设置清晰的 `Label`（如 `"发布计划草图"`），它同时作为可见标题与区域无障碍名称；保留 2–4 个高辨识度墨水即可，并在承载已保存用户数据时关闭 `PlaysIntro`。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **开场自动草图**（`PlaysIntro="true"`）：空板首次亮相时自动画出方框与圆圈并吸附规整、连上强调色线段，随后由激光笔扫过圆下方；任何指针或键盘输入会立即接管画板。
- **图形吸附弹簧**：识别出的图形（7° 内对齐 0°/45°/90° 的直线、圆、椭圆、10° 内摆正的矩形/正方形、三角形及四边形）会重采样为 96 个点并沿略带 ~10% 过冲的弹簧弹成精准几何形；点击 `"Keep original"` 则沿同弹簧还原。
- **激光尾迹**：激光束从头到尾逐渐收细，并在 `LaserFade` 内淡隐。
- 遵循 `ArcThemeManager.MotionLevel`（及 `MotionLevelOverride`）与 `IsPaused`：**Full** 播放全部弹簧、平滑笔尖与渐隐；**Reduced** 或 `IsPaused="true"` 时图形立即落定且激光笔仅显示光标点；**Off** 所有操作瞬时完成。全程在 `DrawingSurface` 上重绘，零每帧 DOM 重建。

## 无障碍与键盘

- 白板 `DrawingSurface` 可通过键盘聚焦（`TabIndex = 0`、`role="region"`），提供描述性 `aria-label` 与包含键盘绘图说明及当前图形摘要的 `aria-description`。
- 工具栏按钮维护 `aria-pressed` 与键盘焦点导航；礼貌型实时区域自动播报落笔、图形吸附、撤销、清空以及工具/墨水切换。

| 按键 | 操作 |
| --- | --- |
| 方向键（同时按住两个可斜向移动） | 在白板上移动键盘绘图光标（`Shift+方向键` 为慢速精细移动） |
| `Space` / `Enter` | 落笔或抬笔结束当前笔画 |
| `Escape` | 取消正在绘制中的笔画 |
| `P` / `L` | 切换钢笔（`Pen`）与激光笔（`Laser`） |
| `S` | 开启或关闭图形吸附 |
| `Ctrl+Z` / `Cmd+Z` | 撤销白板上最后一个条目 |

## API 参考

`CursorTrailDraw` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | 覆盖强调色墨水、激光笔与激活工具指示色的自定义颜色。 |
| `Height` | `float` | `0` | 固定画布逻辑像素高度；为 `0` 时按 16:10（宽度低于 560 px 时按 4:5）自适应。 |
| `Hint` | `string` | `"Sketch a rough circle, box or line and it tidies itself up."` | 空画板居中显示的引导提示文案；设为空字符串可隐藏。 |
| `IsPaused` | `bool` | `false` | 暂停所有动画（图形直接到位、激光仅显圆点），但绘图交互保持可用。 |
| `IsSnapEnabled` | `bool?` | `null` | 可选受控图形吸附开关状态。 |
| `Label` | `string` | `"Whiteboard"` | 白板标题与无障碍区域名称。 |
| `LaserFade` | `TimeSpan` | `700ms` | 激光尾迹在自动淡出前的留存时长。 |
| `MaxWidth` | `float?` | `904` | 卡片最大逻辑像素宽度。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选实例级动效等级覆盖。 |
| `PenSize` | `double` | `4` | 半压时的基础笔宽（随速度变细并在两端收尖）。 |
| `PlaysIntro` | `bool` | `true` | 空画板首次挂载时是否自动播放简短开场草图演示。 |
| `SelectedInkId` | `string?` | `null` | 可选受控当前墨水 ID。 |
| `Smoothing` | `double` | `0.5` | 笔尖跟随指针的平滑度（`0` 原始轨迹到 `1` 极平滑，默认 `0.5` 约 21.2 ms）。 |
| `Speed` | `double` | `1` | 吸附弹簧、激光淡出与开场草图的速度倍率。 |
| `Tool` | `CursorTrailDrawTool?` | `null` | 可选受控当前绘图工具（`Pen` 或 `Laser`）。 |
| `Width` | `float` | `0` | 固定画布逻辑像素宽度；为 `0` 时按容器自适应（上限 `MaxWidth`）。 |
| `Inks` | `IReadOnlyList<CursorTrailDrawInk>?` | `null` | 可选墨水色板集合；默认提供 Ink、Accent 与 Red。 |
| `OnItemsChanged` | `Action<CursorTrailDrawChange, CursorTrailDrawItem?, IReadOnlyList<CursorTrailDrawItem>>?` | `null` | 每次新增笔画、吸附成形、还原手绘、撤销或清空时触发。 |
| `OnReady` | `Action<CursorTrailDraw>?` | `null` | 挂载完成时触发，便于调用 `Undo()`、`Clear()`、`KeepAsDrawn()`、`SetItems()` 或 `PlayIntro()`。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `Items` | `IReadOnlyList<CursorTrailDrawItem>` | `只读` | 当前白板上的有效条目列表（按时间从旧到新）。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整吸附弹簧、开场演示、提示标签弹簧与激光渐隐轨迹。 |
| `Reduced` | `1` | 图形立即落定、激光仅显圆点、界面提示不做空间位移动效。 |
| `Off` | `2` | 关闭所有动效，落笔、吸附与清空均瞬时完成。 |

### `CursorTrailDrawChange` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Added` | `0` | 落下一笔自由手绘笔画。 |
| `Snapped` | `1` | 手绘笔画被识别并吸附为规整几何图形。 |
| `KeptAsDrawn` | `2` | 已吸附图形退回为原始手绘笔画。 |
| `Undone` | `3` | 通过撤销移除了最后一个条目。 |
| `Cleared` | `4` | 清空了白板上的全部条目。 |

### `CursorTrailDrawInk` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 墨水色板唯一标识（如 `"ink"`、`"accent"`、`"red"` 或自定义 ID）。 |
| `Label` | `string` | `—` | 色板按钮显示标签及无障碍名称。 |
| `Color` | `Color?` | `null` | 可选显式墨水颜色；为 `null` 时按名称从主题令牌自动解析。 |
| `IsEnabled` | `bool` | `true` | 是否允许在工具栏中选中该墨水。 |
| `IsVisible` | `bool` | `true` | 是否在工具栏中显示该墨水（隐藏不影响已绘制条目颜色）。 |

### `CursorTrailDrawItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 条目稳定唯一标识。 |
| `Shape` | `CursorTrailDrawShape` | `—` | 识别后的几何形状类型，未吸附时为 `Stroke`。 |
| `InkId` | `string` | `—` | 绘制该条目所用的墨水 ID。 |
| `Width` | `double` | `—` | 白板单位下的笔画基准宽度。 |
| `Points` | `IReadOnlyList<Point>` | `—` | 以 1000 单位宽白板坐标记录的中心线点集。 |

### `CursorTrailDrawShape` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Stroke` | `0` | 保持原始笔迹的自由手绘笔画。 |
| `Line` | `1` | 识别出的直线段（两个端点）。 |
| `Circle` | `2` | 识别出的正圆轮廓。 |
| `Ellipse` | `3` | 识别出的椭圆轮廓。 |
| `Rectangle` | `4` | 识别出的矩形（四个顶点）。 |
| `Square` | `5` | 识别出的正方形（四个等边顶点）。 |
| `Triangle` | `6` | 识别出的三角形（三个顶点）。 |
| `Quad` | `7` | 识别出的一般四边形（四个顶点）。 |

### `CursorTrailDrawTool` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Pen` | `0` | 在白板上留下永久墨迹的绘图笔（开启吸附时自动整理图形）。 |
| `Laser` | `1` | 留下自动变细并淡出的临时指示轨迹，不修改白板条目。 |

## 相关组件

- [签名板 (Signature pad)](/arc/signature-pad)：专注于流畅签名采集与导出的专用画板。
- [点阵网格 (Dot grid)](/arc/dot-grid)：带径向透镜高光与点击冲击波涟漪的弹簧点阵背景。
- [墨水流体 (Ink fluid)](/arc/ink-fluid)：随指针搅动的多层水彩墨水扩散表面。
- [图片轨迹 (Image trail)](/arc/image-trail)：随指针移动逐张弹出并沉隐的图片轨迹平面。

## 源码

- `src/AwA.Arc.Special.Motion/Cursor/CursorTrailDraw.cs`
- NuGet 包：`AwAUI.Arc.Special`
