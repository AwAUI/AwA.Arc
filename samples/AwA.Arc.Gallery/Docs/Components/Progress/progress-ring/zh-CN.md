---
title: "环形进度"
summary: "基于保留式 DrawingSurface 的圆形进度与加载指示器，支持平滑弹簧圆弧、100% 完成对勾与彗星旋转模式。"
---

<Demo name="Overview" />

## 何时使用

`ProgressRing` 在紧凑的圆形区域内直接通过 AwAUI 保留式 `DrawingSurface` 绘制正在进行的操作或可度量的完成进度。当水平进度条过宽、表格或空状态旁更适合圆形读数，或需要顺滑的彗星加载环指示后台任务时，使用该组件。

- **不确定加载状态**：在卡片、工具栏或对话框中等待数据获取或刷新时，设置 `IsIndeterminate="true"`（或 `Indeterminate="true"`）。
- **紧凑的确定进度**：适用于上传、导出或同步任务，当直径至少为 `40 px` 时自动居中显示百分比，并在达到 100% 时切换为完成对勾。
- **行内状态标记**：在表格单元格或状态标签旁放置 `SizePreset="ControlSize.Small"`（常规 `20 px` / 紧凑 `16 px`）表示后台正在处理。
- **自定义中心内容**：通过 `Content`（或 `CenterContent`）或 `ValueFormatter` 在圆环中心放置分数（如 `"3/5"`）、自定义单位或图标。

## 何时不用

- **表单或列表中的整行进度任务**：有充足水平空间且需要左侧标题行时，请使用 [Progress](/arc/progress)。
- **页面或卡片内容占位**：加载数据前希望保留头像和文字结构时，请使用 [Skeleton](/arc/skeleton)。
- **相对配额上限的资源消耗**：需要带警告与危险阈值分档的配额条时，请使用 [Usage meter](/arc/usage-meter)。
- **带刻度与阈值区间的仪表盘**：需要 270° 刻度盘展示 KPI 指标时，请使用 [Gauge](/arc/gauge)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<div class="flex flex-row items-center gap-7">
    <ProgressRing IsIndeterminate="true" Label="加载中" />
    <ProgressRing Value="68" IsValueVisible="true" Label="正在上传" />
    <ProgressRing Value="100" IsValueVisible="true" Label="已完成" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc;
using UIText = AwAUI.UI.Text;

var syncRing = new ProgressRing
{
    Value = 3,
    Maximum = 5,
    SizePreset = ControlSize.Large,
    Label = "文件同步",
    Content = new UIText("3/5") { Class = "text-[13px] font-medium text-foreground tabular-nums" },
};
```

### 尺寸预设

提供 `ControlSize.Small`（`20 px` / `2 px` 描边）、`ControlSize.Medium`（`40 px` / `3 px` 描边，默认）与 `ControlSize.Large`（`64 px` / `4 px` 描边），并在 `ArcDensity.Compact` 密度下自动缩放到 `16 / 32 / 52 px`；也可通过 `Size` 与 `Thickness`（`StrokeWidth`）显式指定像素尺寸。

<Demo name="Sizes" />

### 确定进度

单一 `ArcSpring.Smooth` 弹簧同时驱动顺时针圆角弧线与中心等宽百分比文本。当 `Value` 达到 `Maximum`（默认 `100`）且启用完成标记时（`Accent`、`Success` 与 `Neutral` 色调在未设置 `ValueFormatter` 时默认开启），圆环会在 `200 ms` 后过渡为 `Success` 颜色并弹入完成对勾。

<Demo name="Determinate progress" />

### 自定义内容

设置 `Content`（或 `CenterContent`）可在圆环中心渲染自定义文本、计数或图标，且优先级高于内置百分比读数；也可传入 `ValueFormatter` 保留保留式绘制缓存的同时自定义数字格式。

<Demo name="Custom content" />

### 语义色调

将 `ProgressRingTone`（`Accent`、`Success`、`Warning`、`Danger`、`Neutral`）与确定或不确定圆环组合，一眼传达运行状态。

<Demo name="Semantic tones" />

### 结构与插槽属性

1. **保留式绘制表面（`arc-progress-ring-surface`）**：在 `DrawingSurface` 上直接绘制圆形底轨、进度弧、中心百分比与完成对勾，动画期间零 DOM 重建。
2. **自定义内容宿主（`arc-progress-ring-content`）**：仅在提供 `Content`/`CenterContent` 时挂载居中覆盖层（`pointer-events-none`）。
3. **可选底部标签（`arc-progress-ring-label`）**：居中显示在圆环下方，同时作为无障碍名称。
4. **根节点属性**：输出 `data-slot="arc-progress-ring"`、`data-indeterminate`、`data-complete`、`data-size`（`small`/`medium`/`large`）与 `data-tone`，并支持 `Class` 与 `Rest`。

## 动效

- **确定模式**：`ArcSpring.Smooth` 同步驱动圆弧扫描与百分比数字；到达 100% 后延迟 `200 ms` 开始 `240 ms` 的 `Success` 变色，并以 `ArcSpring.Snappy` 弹入完成对勾（`0.6 -> 1.0`）。
- **不确定模式**：在 `ArcMotionLevel.Full` 下，彗星弧段以 `1.65 s` 周期在 `22%` 至 `72%` 弧长间呼吸并每 `1.1 s` 旋转一圈；`Reduced` 模式下停留在 `75%` 弧长并以 `1.8 s` 周期做透明度呼吸（最低 `0.45`）；`Off` 模式下静止显示。
- **零 DOM 抖动**：每一帧直接通过 `UIClock` 触发 `DrawingSurface` 重绘，不产生任何组件树重建开销。

## 无障碍与键盘

- **进度条语义**：根节点声明 `role="progressbar"`、`aria-label`（省略 `Label` 时不确定模式默认 `"Loading"`，确定模式默认 `"Progress"`）以及 `aria-valuetext`（`"Loading"` 或 `"{Percentage}%"`）。
- **范围属性**：确定模式下输出 `aria-valuemin`、`aria-valuemax` 与 `aria-valuenow`；不确定模式下省略数值范围属性。
- **非聚焦指示器**：`ProgressRing` 为只读展示控件，不会进入键盘 Tab 焦点顺序；相关的取消或重试按钮应放在邻近的 Tab 顺序中。

## API 参考

`ProgressRing` 的公开属性与只读状态：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | 当前进度值，限制在 `[Minimum, Maximum]` 区间。 |
| `Min` / `Minimum` | `double` | `0` | 确定进度范围下限。 |
| `Max` / `Maximum` | `double` | `100` | 确定进度范围上限（若小于等于 `Min` 则回退为 `Min + 100`）。 |
| `Indeterminate` / `IsIndeterminate` | `bool` | `false` | 是否显示连续旋转的彗星加载环。 |
| `SizePreset` | `ControlSize` | `ControlSize.Medium` | 预设尺寸（`Small` `20 px`、`Medium` `40 px`、`Large` `64 px`；自动适配 `Compact` 密度）。 |
| `Size` | `float` | `40`（来自预设） | 显式覆盖外径（逻辑像素）。 |
| `StrokeWidth` / `Thickness` | `float` / `double` | `3`（来自预设） | 轨道与进度弧描边粗细（预设对应 `2 / 3 / 4 px`）。 |
| `Tone` | `ProgressRingTone` | `ProgressRingTone.Accent` | 语义色调：`Accent`、`Success`、`Warning`、`Danger` 或 `Neutral`。 |
| `ShowValue` / `IsValueVisible` | `bool?` / `bool` | 直径 `>= 40 px` 时为 `true` | 确定模式下是否在圆环中心显示百分比（及 100% 完成对勾）。 |
| `ShowCompleteCheck` | `bool?` | `auto` | 控制达到 100% 时是否变色为 `Success` 并绘制完成对勾。 |
| `Label` | `string?` | `null` | 显示在圆环下方的可见标签，同时提供无障碍名称。 |
| `ValueFormatter` | `Func<double, string>?` | `null` | 可选的中心数字自定义格式化委托。 |
| `CenterContent` / `Content` | `Node?` | `null` | 居中渲染在圆环内部的自定义节点，优先级高于内置百分比读数。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind/Arc 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根节点的未匹配属性字典。 |
| `Percentage` | `int` | `0..100` | 只读属性，返回按范围计算并取整的百分比（0–100）。 |
| `IsComplete` | `bool` | `false` | 只读属性，确定模式下 `Percentage >= 100` 时为 `true`。 |

## 配套类型

### `ControlSize`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸 `20 px`（Compact 密度 `16 px`），`2 px` 描边，适合行内状态标记。 |
| `Medium` | `1` | 默认尺寸 `40 px`（Compact 密度 `32 px`），`3 px` 描边并默认显示中心百分比。 |
| `Large` | `2` | 醒目尺寸 `64 px`（Compact 密度 `52 px`），`4 px` 描边，适合卡片与空状态。 |

### `ProgressRingTone`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Accent` | `0` | 默认品牌强调色圆弧；开启完成对勾时在 100% 自动过渡为 `Success`。 |
| `Success` | `1` | 语义绿色圆弧，表示成功或健康状态。 |
| `Warning` | `2` | 语义琥珀色圆弧，表示预警阈值或处理偏慢。 |
| `Danger` | `3` | 语义红色圆弧，表示临界状态或错误告警。 |
| `Neutral` | `4` | 中性弱化圆弧，适合低视觉强调的后台进度指示。 |

## 相关组件

- [Progress](/arc/progress)：带标签行与语义色调的水平进度条。
- [Onboarding checklist](/arc/onboarding-checklist)：将保留式 `ProgressRing` 与可交互步骤结合的引导卡片。
- [Skeleton](/arc/skeleton)：数据加载期间保留内容版面的骨架屏。
- [Gauge](/arc/gauge)：带阈值分档的仪表板指针/刻度盘。
- [Usage meter](/arc/usage-meter)：支持自动警告与危险变色的配额用量条。

## 源码

- `src/AwA.Arc.Primitives/Progress/ProgressRing.cs`
- NuGet 包：`AwAUI.Arc`
