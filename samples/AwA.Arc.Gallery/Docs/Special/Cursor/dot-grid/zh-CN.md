---
title: "Dot grid"
summary: "带光学透镜凸起效果与点击冲击波涟漪的弹簧点阵背景：指针经过时点阵向外推开并点亮强调色，前景内容交互不受影响。"
---

<Demo name="DotGrid" />

## 何时使用

`DotGrid` 在容器内部铺满安静的几何点阵，并实时响应指针移动与点击。指针附近的圆点像透过光学透镜一样沿欠阻尼弹簧向外推开、放大并染上强调色；每次点击或轻触还会以 620 px/s 向外辐射一圈高斯冲击波涟漪。放入 `Children` 或 `Child` 中的前景内容浮在点阵之上并保持完全可交互，同时底层画布通过捕获事件被动感知整个区域内的指针轨迹。

- **落地页首屏主视觉**：无需视频或厚重插画，为居中标题和主操作按钮增添克制的空间动态质感。
- **登录面板、空状态与等待页面**：提供可随手把玩的轻量互动背景。
- **长页面区块分隔带**：在关键内容模块之间形成有触觉反馈的呼吸过渡区。

## 何时不用

- **密集表格、图表或长篇正文背后**：晃动的圆点会分散阅读注意力；请仅用于标题与少量按钮之后。
- **无需交互反馈的纯装饰底纹**：静态点阵图案零帧开销，更适合无互动页面。
- **同一屏幕同时摆放多个实例**：每个视图保留一处响应式背景即可。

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

<DotGrid Height="420" Gap="22" Radius="150" Strength="16" Class="w-full">
    <div class="flex flex-col items-center gap-3 text-center">
        <text class="text-2xl font-semibold">Built to be poked at</text>
        <Button Variant="ButtonVariant.Primary">开始体验</Button>
    </div>
</DotGrid>
```

### C# 代码用法与代码触发涟漪

可在本地坐标系下调用 `Ripple(Point)` 主动发射一圈冲击波（例如表单提交成功时从画布中心扩散）。

```csharp
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;

var grid = new DotGrid
{
    Height = 320f,
    Gap = 18.0,
    DotSize = 1.6,
    Radius = 200.0,
    Strength = 24.0,
    IsFadeEnabled = true,
    IsRippleEnabled = true,
    Class = "w-full",
    Child = new Text("移动指针或点击触发涟漪")
    {
        Class = "text-lg font-medium text-foreground",
    },
};

// 从画布中心主动发射一圈涟漪：
grid.Ripple(new Point(210f, 160f));
```

### 点阵密度、透镜几何与颜色

- **密度（`Gap` 与 `DotSize`）**：`Gap` 控制点心间距（默认 22 px，最小限制 6 px）；`DotSize` 控制静止圆点半径（默认 1.4 px）。间距越小点数呈平方级增加，全宽横幅或低功耗设备建议使用 26–32 px。
- **透镜（`Radius` 与 `Strength`）**：`Radius`（默认 150 px）决定透镜作用半径；`Strength`（默认 16 px）为三分之一半径处的最大径向推力。避免将 `Strength` 设得远大于 `Gap`，以免相邻圆点互相穿插。
- **边缘渐隐与配色**：`IsFadeEnabled`（默认 `true`）沿椭圆径向遮罩使边缘圆点平滑淡出；`DotColor` 默认跟随 `BorderStrong`，`ActiveDotColor` 默认跟随主题 `Accent`。

## 结构与状态

1. **点阵画布**（`DrawingSurface`）：不可点击拦截（`pointer-events-none`、`aria-hidden="true"`），分两遍依次绘制静止圆点与高亮膨胀圆点。
2. **前景内容层**（`Children` / `Child` / `Content`）：居中叠放在画布上方（`z-10`），按钮、链接与输入框保持完整交互能力。
3. **根容器**：挂载捕获阶段指针监听（`OnPointerMoveCapture`、`OnPointerDownCapture`），确保指针经过前景按钮时透镜与点击涟漪依然连贯不断。

### 内容准则

保持前景内容简短居中——一个主标题、一句副标题和一两个按钮——为点阵留下充足四周空间。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **欠阻尼圆点弹簧**：每个圆点各自沿轻阻尼弹簧追踪透镜与涟漪的叠加偏移，快速扫过时形成自然的弹性尾迹。
- **冲击波涟漪**：点击或轻触以 620 px/s 向外扩散波纹并在 1.5 秒内淡出（最多叠加 6 圈，第 7 圈替换最早一圈）。触屏上仅在手指按住时激活透镜，确保页面上下滚动顺畅。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用弹簧推开与冲击波扩散；**Reduced** 下圆点原地不动，仅点亮指针附近圆点且不产生涟漪；**Off** 停止帧循环并渲染静态点阵。全程零每帧 DOM 重建。

## 无障碍与键盘

- 当 `Label` 为 `null` 或空白（默认）时，点阵完全作为纯装饰背景存在，前景 `Children` 保留自身的语义角色、焦点顺序与读屏标签。
- 当整块区域需要作为具名区块暴露给辅助技术时，传入非空 `Label` 即可在根容器上启用 `role="group"` 与 `aria-label`。

## API 参考

`DotGrid` 公开属性与方法：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActiveDotColor` | `Color?` | `null` | 指针透镜与涟漪波峰处圆点的高亮颜色；默认跟随主题 `Accent`。 |
| `DotColor` | `Color?` | `null` | 静止圆点颜色；默认跟随 `BorderStrong`。 |
| `DotSize` | `double` | `1.4` | 静止圆点半径（逻辑像素）。 |
| `Gap` | `double` | `22` | 相邻圆点中心距（逻辑像素，最小限制为 6）。 |
| `Height` | `float?` | `null` | 可选固定高度（逻辑像素）；为 `null` 时按 `MinHeight` 与内容自适应。 |
| `IsFadeEnabled` | `bool` | `true` | 是否通过椭圆径向遮罩在边缘平滑淡出圆点。 |
| `IsRippleEnabled` | `bool` | `true` | 点击、轻触或调用 `Ripple()` 时是否向外发射 620 px/s 冲击波。 |
| `Label` | `string?` | `null` | 可选容器无障碍分组名称；留空时仅作纯装饰层。 |
| `MaxWidth` | `float?` | `null` | 可选最大宽度（逻辑像素）。 |
| `MinHeight` | `float?` | `240` | 最小高度（逻辑像素）。 |
| `Radius` | `double` | `150` | 指针透镜的作用半径（逻辑像素）。 |
| `Strength` | `double` | `16` | 距指针三分之一 `Radius` 处的最大径向推力（逻辑像素）。 |
| `Width` | `float?` | `null` | 可选固定宽度（逻辑像素）；为 `null` 时自适应容器宽度。 |
| `Child` | `Node?` | `null` | 当 `Children` 为空时渲染的单个前景子元素。 |
| `Content` | `Node?` | `null` | `Child` 的别名属性。 |
| `Children` | `NodeList?` | `null` | 叠放在点阵画布之上的前景子元素集合。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `Style` | `string?` | `null` | 附加到根容器的内联 CSS 样式。 |

命令式方法：

- `void Ripple(Point origin)`：在 `IsRippleEnabled` 为 `true` 且动效等级为 `Full` 时，从本地坐标 `origin` 发射一圈冲击波。

## 相关组件

- [引力井 (Gravity well)](/arc/gravity-well)：随指针弯曲吸拢并触发冲击波环闪的方块网格。
- [墨水流体 (Ink fluid)](/arc/ink-fluid)：随指针搅动的柔和实时流体墨水背景。
- [图片轨迹 (Image trail)](/arc/image-trail)：跟随指针移动留下图片轨迹的交互平面。
- [轨迹画板 (Cursor trail draw)](/arc/cursor-trail-draw)：支持激光笔与图形吸附的交互式草图白板。

## 源码

- `src/AwA.Arc.Special.Motion/Cursor/DotGrid.cs`
- NuGet 包：`AwAUI.Arc.Special`
