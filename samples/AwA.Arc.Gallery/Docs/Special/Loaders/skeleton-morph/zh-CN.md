---
title: "骨架变形"
summary: "同频呼吸的加载占位块：数据到达后按阅读顺序逐块弹性伸展为真实内容，同时外层卡片高度平滑缓动至新尺寸。"
---

<Demo name="SkeletonMorph" />

## 何时使用

`SkeletonMorph` 取代了从灰色方块到正式界面的生硬跳变。只需将布局中每个可见元素包裹进 `MorphBlock`：当 `IsLoading` 为 `true` 时，每个块均以严格匹配的尺寸绘制骨架（圆形头像、胶囊按钮或按行高排列的文本横条），并在同一时钟下同步呼吸；加载结束时，各块按阅读顺序（默认 `Stagger = 40 ms`）依次解析——骨架在 `ArcSpring.Smooth` 弹簧上从占位盒伸展至真实内容测得的尺寸并淡出，下方挂载的真实内容同时从 `4 px` 柔和模糊中逐渐清晰。外层容器外壳在同一弹簧上缓动高度且仅在运动期间裁剪，使卡片边框永不跳动、焦点环在静止时完整可见。

- **几秒内加载完成的资料卡片、动态流与汇总磁贴**：首帧即建立稳固视觉结构，过渡自然无闪烁。
- **数据到达前布局结构已确定的仪表板**：磁贴保持原有位置，仅内部信息平滑浮现。
- **内容加载后行数或高度略有浮动的卡片**：边框高度顺滑过渡而非突兀撑开。

## 何时不用

- **数百行规模的虚拟化长列表**：每个 `MorphBlock` 都会参与尺寸测量与动画，长列表请改用 [骨架屏](/arc/skeleton)。
- **耗时十数秒以上的长时加载**：请通过 [进度条](/arc/progress) 或 [点阵加载器](/arc/dot-matrix-loader) 给出明确进度预期。
- **数据返回前结构完全未知的视图**：若占位与实际布局差异过大，请改用 [骨架屏](/arc/skeleton) 或 [空状态](/arc/empty-state)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与特殊动效控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

将加载后的布局放入 `<SkeletonMorph>`（设置 `Card="true"` 或 `Class="card"` 即可获得卡片外观），并用 `<MorphBlock>` 包裹每个可见元素。为文本块匹配实际的 `Lines` 与 `LineHeight`，并将 `SkeletonWidth` 设为接近典型文本宽度。不设置 `IsLoading` 时工作在非受控模式（配合 `DefaultLoading` 与 `ShowToggle`），传入 `IsLoading` 则由业务状态直接驱动。

### 声明式 `.awaui`

```xml
@using AwA.Arc.Special

<SkeletonMorph Card="true"
               IsLoading="@_isLoading"
               LoadingLabel="Loading profile"
               OnResolved="@HandleProfileResolved">
    <div class="flex flex-col gap-4">
        <div class="flex items-center gap-3">
            <MorphBlock IsCircle="true" SkeletonWidth="40">
                <Avatar DisplayName="@_name" />
            </MorphBlock>
            <MorphBlock SkeletonWidth="124" Lines="1" LineHeight="20">
                <span class="text-base font-medium leading-5">@_name</span>
            </MorphBlock>
        </div>
        <MorphBlock Lines="3" LineHeight="20">
            <p class="text-sm leading-5 text-secondary">@_bio</p>
        </MorphBlock>
    </div>
</SkeletonMorph>
```

### 编程式 C#

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var profileRegion = new SkeletonMorph
{
    Card = true,
    IsLoading = _isLoading.Value,
    LoadingLabel = "Loading profile",
    Stagger = TimeSpan.FromMilliseconds(40),
    OnResolved = () => Log("All profile blocks settled"),
    Content = new Div
    {
        Class = "flex flex-col gap-4",
        Children =
        [
            new MorphBlock
            {
                IsCircle = true,
                SkeletonWidth = 40,
                Content = new AwA.Arc.Avatar { DisplayName = _name },
            },
            new MorphBlock
            {
                Lines = 3,
                LineHeight = 20,
                Content = new Text(_bio) { Class = "text-sm leading-5 text-secondary" },
            },
        ],
    },
};
```

### 骨架形状与错开顺序

- **实心形状（默认 `Lines = 0`）**：通过 `SkeletonWidth` 与 `SkeletonHeight` 指定像素宽高，圆角为 `SkeletonRadius`（默认 `6 px`）。设置 `IsCircle = true` 可绘制圆形头像或胶囊占位（仅设宽度时以 `SkeletonWidth` 为直径）。
- **文本横条（`Lines > 0`）**：在每行 `LineHeight`（默认 `20 px`）行框内居中绘制圆角横条，条高 `12 px`（`BarMaxHeight`，行高较小时为 `LineHeight - BarInset`），多行文本末行宽度比例为 `LastLineRatio`（`0.62`，即 62%）。
- **弹性宽度**：省略 `SkeletonWidth`（`double.NaN`）即自动填满容器宽度，或设置 `SkeletonWidthRatio`（如 `0.6`）按比例绘制骨架并在加载后占满可用宽。
- **阅读顺序错开**：`SkeletonMorph` 按可视树前序深度优先收集直属 `MorphBlock`（自动跳过嵌套的 `SkeletonMorph` 区域），以 `Stagger`（默认 `40 ms`，设为 `0` 时全部同时解析）逐块依次触发解析。

### 结构与状态

1. **区域容器（`SkeletonMorph`）**：统筹 `IsLoading`、共享呼吸脉冲时钟、外壳高度弹簧与 `OnResolved` 回调。
2. **高度外壳**：包裹内容区，在高度变化时通过 `ArcSpring.Smooth` 平滑过渡 `height` 并临时开启 `overflow: hidden`。
3. **状态播报节点**：隐藏的 `role="status"` / `aria-live="polite"` 节点，加载期间播报 `LoadingLabel`。
4. **内容块（`MorphBlock`）**：加载期将真实内容设为 `display: none` 与 `aria-hidden="true"`，解析时挂载内容并在上层用 `DrawingSurface` 骨架伸展淡出。

| 状态 | 区域 | 内容块 |
| --- | --- | --- |
| 加载中 | `aria-busy="true"`，`data-loading="true"` | 按配置尺寸绘制同步呼吸骨架；真实内容隐藏 |
| 解析中 | `data-resolving="true"`，`IsResolving = true` | 按阅读顺序依次挂载内容，骨架伸展淡出同时内容去模糊浮现 |
| 已加载 | `aria-busy="false"`，`data-resolving="false"` | 仅展示真实内容；最后一块落定后触发 `OnResolved` |
| 重新加载 | 再次变为 `data-loading="true"` | 所有块在同帧切回骨架，同时外壳高度平滑缓动 |

### 最佳实践

- 将卡片样式（`Card = true` 或 `Class="card"`）施加在 `SkeletonMorph` 上，使卡片外框跟随外壳高度同步缓动。
- 包裹区域内每一个可见组件；未放进 `MorphBlock` 的元素会早于邻居无过渡提前出现。
- 重新加载时直接将 `IsLoading` 设回 `true`（或非受控下调用 `SetLoading(true)`），避免禁用触发刷新的按钮而丢失键盘焦点。

## 动效

- 加载期间所有骨架在同一脉冲时钟下于 `1.0` 与 `PulseMinOpacity`（`0.55`）之间以 `1.4 s` 缓入缓出周期同频呼吸。
- 解析时每个块在错开延迟后挂载，内容在 `330 ms` 内从 `RevealBlur`（`4 px`）模糊逐渐锐利，同时 `DrawingSurface` 骨架在 `ArcSpring.Smooth` 上伸展至实测内容尺寸并在停顿 `50 ms` 后于 `380 ms` 内淡出。
- 外壳高度同步沿 `ArcSpring.Smooth` 过渡，静止后自动清除内联 `height` 与 `overflow` 覆盖样式。
- 遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevel`）：**Full** 播放同步呼吸、错开去模糊显现、骨架伸展与外壳高度弹簧；**Reduced** 在加载期间保留透明度呼吸，取消伸展与模糊并在 `120 ms` 内同时交叉淡变所有块且高度立即切换；**Off** 关闭呼吸脉冲并立即切换。

## 无障碍与键盘

- 加载期间区域标记 `aria-busy="true"`，并通过隐藏的 `role="status"` / `aria-live="polite"` 节点播报 `LoadingLabel`，加载结束后清空。
- 块未解析前，内容宿主带有 `display: none` 与 `aria-hidden="true"`，确保屏幕阅读器与 `Tab` 键绝不会聚焦到未就绪内容。
- 严格按 DOM 阅读顺序解析，保证加载前后键盘焦点顺序完全一致。

## 响应式与性能说明

- 未设固定宽度的填充块（`SkeletonWidth = NaN`）自动随容器宽度重排，`SkeletonWidthRatio` 按比例适应不同断点。
- 所有动画均通过 `DrawingSurfaceElement.InvalidatePaint()` 与命令式 `SetStyleOverride` 驱动，全程零每帧 DOM 重建；静止或卸载后自动停止脉冲与外壳计时器。

## API 参考

### `SkeletonMorph` 属性与回调

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsLoading` | `bool?` | `null` | 受控加载开关；为 `null` 时从 `DefaultLoading` 开始自管理状态。 |
| `DefaultLoading` | `bool` | `true` | 当 `IsLoading` 为 `null` 时的初始加载状态。 |
| `LoadingLabel` | `string` | `"Loading"` | 加载期间向辅助技术播报的状态文本。 |
| `Stagger` | `TimeSpan?` | `null` | 按阅读顺序逐块解析的时间间隔（为 `null` 时使用 `StaggerMs`）。 |
| `StaggerMs` | `int` | `40` | `Stagger` 为 `null` 时的毫秒级错开间隔。 |
| `ShowToggle` | `bool` | `true` | 非受控模式（`IsLoading == null`）下是否显示内置切换栏。 |
| `Card` | `bool` | `false` | 是否应用 Arc 卡片外观（`Surface` 背景、1 px 边框、26 px 圆角、20 px 内边距）。 |
| `PulseMinOpacity` | `double` | `0.55` | 同步呼吸脉冲的最低不透明度（`0.55..1.0`）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选区域级动效等级覆盖（取主题与实例中更严格者）。 |
| `Content` | `Node?` | `null` | 单个子内容节点（内部通常包含 `MorphBlock`）。 |
| `Children` | `NodeList?` | `null` | 多个子内容节点（`Content` 的集合替代）。 |
| `OnResolved` | `Action?` | `null` | 所有块均完成解析落定后触发。 |
| `OnLoadingChanged` | `Action<bool>?` | `null` | 非受控模式下通过内置按钮或 `SetLoading()` 切换加载状态时触发。 |
| `OnReady` | `Action<SkeletonMorph>?` | `null` | 组件挂载时触发，传入当前区域实例。 |
| `Class` | `string?` | `null` | 合并到根元素的 CSS/Tailwind 类（包含 `card` 类名时同样启用卡片样式）。 |
| `Style` | `string?` | `null` | 应用于根元素的附加内联样式。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `IsResolving` | `bool` | `false` | 只读状态：从加载结束到最后一个块完成解析期间为 `true`。 |

### `MorphBlock` 属性与回调

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SkeletonWidth` | `double` | `double.NaN` | 骨架固定像素宽度；`NaN` 表示填满容器可用宽度。 |
| `SkeletonWidthRatio` | `double` | `1.0` | 填充型骨架占可用宽度的比例（`0..1`）。 |
| `SkeletonHeight` | `double` | `double.NaN` | 骨架固定像素高度；`NaN` 时按 `Lines × LineHeight`、圆直径或 `12` 计算。 |
| `SkeletonRadius` | `double` | `6.0` | 实心形状骨架的圆角半径（像素）。 |
| `IsCircle` | `bool` | `false` | 绘制圆形或胶囊形骨架，圆角取短边的一半。 |
| `Lines` | `int` | `0` | 文本骨架行数（`0` 绘制实心块；`>= 1` 绘制圆角文本横条）。 |
| `LineHeight` | `double` | `20.0` | 与目标文本匹配的像素行高。 |
| `RevealBlur` | `double` | `4.0` | 内容显现时的初始模糊半径（像素）。 |
| `BarMaxHeight` | `double` | `12.0` | 单条文本骨架横条的最大像素厚度。 |
| `BarInset` | `double` | `6.0` | 较矮行高下从 `LineHeight` 中扣减的纵向内边距。 |
| `LastLineRatio` | `double` | `0.62` | 多行文本骨架最后一行的宽度比例。 |
| `Content` | `Node?` | `null` | 解析完成后显现的单个子内容节点。 |
| `Children` | `NodeList?` | `null` | 解析完成后显现的多个子内容节点。 |
| `OnReady` | `Action<MorphBlock>?` | `null` | 组件挂载时触发，传入当前内容块实例。 |
| `Class` | `string?` | `null` | 合并到内容块容器的 CSS/Tailwind 类。 |
| `Style` | `string?` | `null` | 应用于内容块容器的内联样式。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到内容块根元素的其余未匹配属性。 |
| `IsResolved` | `bool` | `false` | 只读标记：当前内容块是否已挂载显现。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 同步呼吸脉冲、错开去模糊显现、平滑骨架伸展与卡片高度弹簧。 |
| `Reduced` | `1` | 减弱动效：加载期保留呼吸脉冲，随后 120 ms 同时交叉淡变且无伸展模糊。 |
| `Off` | `2` | 关闭动效：静态骨架不呼吸，内容立即切换。 |

## 相关组件

- [骨架屏](/arc/skeleton)：适用于虚拟化长列表或简单加载场景的轻量占位条。
- [变形加载器](/arc/morph-loader)：适用于按钮与行内的 16–32 px 紧凑笔画加载器。
- [空状态](/arc/empty-state)：加载结果为空时提供引导与下一步操作。
- [进度条](/arc/progress)：适用于长时间加载的线性确定进度条。

## 源码

- `src/AwA.Arc.Special.Motion/Loaders/SkeletonMorph.cs`
- NuGet 包：`AwAUI.Arc.Special`
