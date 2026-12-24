---
title: "爆炸视图"
summary: "在三维空间中层层拆解的屏幕：五个图层向后倾倒并拉开景深，引出标注线与标题轮流聚焦，最后再收拢合成为完整屏幕。"
---

<Demo name="Exploded view" />

## 何时使用

`ExplodedView` 把界面结构或系统分层拆解呈现为可交互的三维透视舞台。初始为合拢的平面屏幕（`Stop 0`）；随着进度推进，堆栈向后倾倒（`perspective 2400` 下 `rotateX 60°·tilt`、`rotateZ −40°·tilt`），各图层沿景深拉开（`136px·spread`），标注圆点与引线自下而上生长展开，随后轮流高亮聚焦每一层（其余图层暗化至 `32%`），并在终点站重新合拢为完整界面。用户可以在舞台上滚动滚轮、拖动或点选可选进度条预设、直接点击透视图层或标注牌，或点击右侧故事停靠点。

- **设计系统与令牌剖析**：演示基础底板、布局网格、数据层、交互控件与浮层通知如何各司其职、协同组成安静清晰的界面。
- **产品发布叙事**：按从底到顶的顺序逐层讲解新版移动端或桌面界面，展开时倾角先动、收拢时间距先合。
- **软件或硬件架构图解**：传入自定义 `ExplodedLayer` 集合（如存储层、网关层、数据图、动效信号与 UI 壳层），直观展示多层架构。
- **交互式案例研究**：用可滚动、可点击隔离的活体三维拆解舞台替代静态标注截图。

## 何时不用

- **需要用户在图层内部填写或操作控件**：三维舞台基于 `DrawingSurface` 绘制，仅支持点击聚焦图层，实际表单或编辑操作请放置在页面上或使用 [Card](/arc/card)。
- **需要分步完成的线性流程**：如果用户必须按顺序完成任务，请使用 [Stepper](/arc/stepper)。
- **浏览多张照片或幻灯片**：每次只需展示单张内容并支持翻页时，请使用 [Carousel](/arc/carousel)。
- **超过八个图层**：标注牌与侧栏停靠点会变得拥挤，建议拆分为多段或改用 [Tree view](/arc/tree-view)。

## 用法

安装 `AwAUI.Arc.Blocks.Analytics`，并在应用启动时注册 Arc 主题令牌与分析区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<ExplodedView Title="Made of layers"
              Subtitle="Lift the training screen apart. Every layer does one job, and together they stay quiet."
              InitialStop="3"
              ShowSlider="true" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var exploded = new ExplodedView
{
    Title = "Runtime architecture stack",
    Subtitle = "Inspect how storage, transport, data, motion, and chrome stack together.",
    Layers =
    [
        new("storage", "Storage & Cache", "Indexed local store", "WAL-backed snapshots and deterministic replay logs.", 0),
        new("edge", "API Edge", "Low-latency gateway", "Typed transport with source-generated serializers.", 1),
        new("graph", "Data Graph", "Typed projections", "Incremental reactive selectors with zero reflection.", 2),
        new("motion", "State & Motion", "Signals & springs", "Fine-grained signals paired with spring visual overrides.", 3),
        new("chrome", "UI Chrome", "Design tokens & shells", "OKLCH semantic surfaces and GPU display lists.", 4),
    ],
    InitialStop = 2,
    OnStopChange = stop => Console.WriteLine($"Active stop: {stop}"),
};
```

### 示例

#### 滑块进度控制

设置 `ShowSlider="true"` 可将底部的停靠点读数替换为连续的 `0–100%` 进度条与快速百分比预设（`0%`、`28%`、`54%`、`78%`、`100%`）。

<Demo name="Slider progress" />

#### 自定义图层 · 架构栈

通过 `Layers` 传入自定义 `IReadOnlyList<ExplodedLayer>`，即可自动生成带 `LAYER 01`–`LAYER 08` 标签、标题、子系统示意块以及同步停靠列表的架构堆叠图。

<Demo name="Custom layers · Architecture stack" />

#### 减弱动效

在 `ArcMotionLevel.Reduced`（或 `Off`）下，中间倾斜与展开姿态会离散化：起止两站保持平面合拢，每个图层停靠点直接切换为完全展开姿态。

<Demo name="Reduced motion" />

#### 窄容器适配

启用 `CompactLayout="true"` 时，舞台高度设为 `380px` 并采用更竖向的构图参数（`rotateX 62°`、`rotateZ −20°`、`150px` 层距），同时将故事停靠点堆叠在舞台下方。

<Demo name="Narrow container" />

### 结构与状态

1. **头部标题区**：在区块顶部显示 `Title` 与 `Subtitle`。
2. **三维舞台（`DrawingSurface`）**：通过真实 3D 投影矩阵（`PushPerspectiveLayer` 搭配自适应密度离屏缓存）渲染 `280 × 620` 逻辑平面；当停在 `0` 与 `N+1` 平面状态时走零离屏开销的 2D 仿射快速路径，各层静态内容按主题缓存在保留式 `DisplayList` 中。
3. **自下而上的标注线**：当展开程度超过标注阈值后，锚点圆点、水平引线、标题与副标签从底层向上依次展开；点击任意标注牌或透视图层都会调用 `SetStop(i + 1)`。
4. **底部进度或停靠读数**：默认显示 `"Stop X / Y · Z%"` 与滚轮操作提示；开启 `ShowSlider = true` 时显示 `Progress · Z%` 进度条和快捷按钮。
5. **故事停靠边栏**：列出 `0`（`"A single screen"`）、`1..N`（`"0i · Title"` 与 `Description`）以及 `N+1`（`"Together again"`），点击即可平滑弹簧过渡至对应进度。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **过阻尼 `ScrollFollow` 弹簧（`k=330, c=60`）**：无论是滚轮滑动还是调用 `SetStop`、`SetExplodePercent`、`SelectLayer`，进度 `0..1` 都会无过冲地平滑收敛。
- **开合编排**：展开时先倾倒视角再拉开层距；合拢时先聚拢图层再立正屏幕，避免视觉穿插。
- **聚焦与暗化**：非焦点图层淡化至 `0.32` 不透明度，焦点图层以强调色边框、加粗锚点和强调色标注标题高亮。
- **减弱与关闭模式**：遵循 `MotionLevel` 与 `ArcThemeManager.MotionLevel`，直接离散切换平面合拢与展开姿态，不启动帧循环插值。

## 无障碍与键盘

- 三维 `DrawingSurface` 舞台可接收键盘焦点（`tabindex="0"`），边栏中的所有故事停靠项与滑块百分比预设均为标准 `<button type="button">` 按钮。
- 用户既可通过鼠标点击标注或图层，也可使用键盘在舞台上直接切换停靠点或通过 `Tab` 遍历右侧说明列表。
- 每层的职责描述均在故事停靠栏中以完整文本（`Title` + `Description`）呈现，确保所有说明信息对屏幕阅读器完全可读。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` / `ArrowRight` | 前进到下一个故事停靠点（`SetStop(cur + 1)`）。 |
| `ArrowUp` / `ArrowLeft` | 回退到上一个故事停靠点（`SetStop(cur - 1)`）。 |
| `Home` | 跳回第 `0` 站（`"A single screen"`，平面合拢状态）。 |
| `End` | 跳至最后一站（`"Together again"`，重新合拢状态）。 |
| `Tab` / `Enter` / `Space` | 在侧边停靠按钮与滑块预设间导航并激活。 |

## API 参考

`ExplodedView` 的公开属性与方法（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Made of layers"` | 显示在区块顶部的主标题。 |
| `Subtitle` | `string` | `"Lift the training screen apart. Every layer does one job, and together they stay quiet."` | 显示在主标题下方的说明文字。 |
| `Layers` | `IReadOnlyList<ExplodedLayer>` | `DefaultLayers (5)` | 按从底到顶排列的图层列表（默认包含 Base、Grid、Data、Controls、Overlay）。 |
| `InitialStop` | `int` | `3` | 初始故事停靠点（`0` 合拢、`1..N` 聚焦图层、`N+1` 重新合拢）。 |
| `ShowSlider` | `bool` | `false` | 是否在舞台下方显示 `0–100%` 连续进度条及百分比快捷预设按钮。 |
| `CompactLayout` | `bool` | `false` | 开启紧凑布局：舞台高度 `380px` 并将停靠列表堆叠在舞台下方。 |
| `OnStopChange` | `Action<int>?` | `null` | 停靠点变化时触发的回调，参数为新的停靠索引。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 为当前组件实例覆盖全局 `ArcThemeManager.MotionLevel`。 |
| `OnReady` | `Action<ExplodedView>?` | `null` | 挂载就绪回调，便于宿主获取实例引用并调用命令式方法。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `ActiveStop` | `int` | `3` | 只读属性，返回当前激活的故事停靠点索引（`0..N+1`）。 |
| `ActiveExplodePercent` | `int` | `54` | 只读属性，返回四舍五入后的展开进度百分比（`0..100`）。 |
| `ActiveLayerId` | `string?` | `"data"` | 只读属性，返回当前聚焦图层的 `Id`；处于两端合拢状态时为 `null`。 |

### 命令式方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| `SetStop` | `void SetStop(int stop)` | 平滑弹簧过渡到指定停靠点（`0` 至 `Layers.Count + 1`）。 |
| `SetExplodePercent` | `void SetExplodePercent(int percent)` | 通过 `ScrollFollow` 弹簧将展开进度平滑调整至 `0..100%` 并同步停靠点。 |
| `SelectLayer` | `void SelectLayer(string id)` | 聚焦匹配 `id` 的图层；若当前展开度低于 `28%`，会自动展开至 `75%`。 |

## 配套类型

### `ExplodedLayer`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 图层唯一标识符，供 `SelectLayer` 与 `ActiveLayerId` 使用。 |
| `Title` | `string` | `—` | 显示在标注牌、自定义层级卡片及侧边停靠列表中的图层名称。 |
| `Badge` | `string` | `—` | 显示在标注标题下方与自定义层级中的简短副标签。 |
| `Description` | `string` | `—` | 在故事停靠列表中展示该图层职责的说明文案。 |
| `Index` | `int` | `—` | 从底（`0`）到顶的零基图层序号。 |

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 `ScrollFollow` 弹簧物理、倾角与层距编排及标注渐显动画。 |
| `Reduced` | `1` | 减弱动效：起止停靠点保持平面，各图层停靠点直接切换为完全展开姿态。 |
| `Off` | `2` | 关闭动效：所有停靠点与进度变化立即跳变就位。 |

## 相关组件

- [Activity terrain](/arc/activity-terrain)：一周 7×24 小时三维活动地形图与俯视热力图。
- [Revenue globe](/arc/revenue-globe)：带有大圆支付弧线与 24 小时 UTC 回放的全球营收地球。
- [Customer galaxy](/arc/customer-galaxy)：按 MRR 缩放、按健康度着色的 2,400 客户星系浏览器。
- [Semantic zoom](/arc/semantic-zoom)：支持 1×–53× 连续缩放的组织架构地图与任务清单。
- [Layout morph](/arc/layout-morph)：同一组卡片在网格、瀑布流、列表、扇形堆叠、三维轮播与螺旋间切换。
- [Stepper](/arc/stepper)：用于分步任务流程的线性步骤指示器。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/ExplodedView.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`
