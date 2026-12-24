---
title: "文字闪光"
summary: "用斜向柔和高光带持续扫过简短状态文案，克制传达正在进行的后台任务。"
---

<Demo name="Interactive shimmer & agent status" />

## 何时使用

`TextShimmer` 用于在单行状态文案上表达“仍在进行中”的开放式任务，避免在界面中堆叠刺眼的旋转加载器。一条 7 段钟形线性渐变高光带（默认 `BandSpreadEm = 2.2em`、`BandAngleDeg = 15°`）会在 OKLab 色彩空间混合出的柔和底色（`BaseMix = 12%`）上滑过，每次扫过后短暂停顿，并在 `IsActive` 变为 `false` 时平顺滑出沉淀为实色文字。

- **AI 助手推理与生成中**：在流式输出或规划阶段展示 `"思考中..."`、`"正在读取 14 个文件..."` 或 `"正在生成摘要..."`。
- **后台导入与批量同步**：在批处理期间显示 `"正在导入 2,340 个订单"`，任务完成后切换为 `"导入完成"` 并将 `IsActive` 设为 `false`，让状态文字原地停稳。
- **无法估算百分比的多步骤任务**：依次经过 `"正在读取文件"`、`"正在起草计划"` 和 `"正在撰写摘要"`，每次更新文案都会伴随模糊升起与 `ArcSpring.Morph` 容器宽度弹簧过渡。
- **构建与部署顶栏状态**：在工具栏中展示 `"正在编译 212 个模块"`，编译结束后光带平滑退场而不造成布局跳动。

## 何时不用

- **内容尚未载入时的形状占位**：需要模拟卡片、列表或头像几何轮廓时，请使用 [骨架屏](/arc/skeleton)。
- **已知完成比例或明确步骤的进度展示**：当进度百分比或步骤序号明确时，请使用 [进度条](/arc/progress) 或 [步骤条](/arc/stepper)。
- **离散状态之间无进行中含义的标签切换**：如 `"草稿"` 变为 `"已付款"` 这类静止状态转换，请使用 [文字变形](/arc/text-morph)。
- **需要用户立即处理的错误或失败提示**：请使用 [警告提示](/arc/alert) 并停止扫光（`IsActive="false"`），不要让失败任务继续显示“仍在运行”的扫光。
- **多行段落或静态标题**：`TextShimmer` 专为单行状态设计；首屏大标题请使用 [文字呈现](/arc/text-reveal) 或普通 `Text`。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<div class="inline-flex items-center gap-2.5 rounded-pill border border-border bg-surface px-4 py-2">
    <TextShimmer Text="@_status.Value"
                 IsActive="@_isBusy.Value"
                 IsPaused="@_isPaused.Value"
                 SweepDurationMs="1800"
                 BandAngleDeg="15"
                 Class="text-base font-medium tracking-tight" />
</div>

@code {
    readonly State<string> _status = new("正在读取 14 个文件...");
    readonly State<bool> _isBusy = new(true);
    readonly State<bool> _isPaused = new(false);
}
```

### 命令式 C# 用法

```csharp
using System;
using AwA.Arc;

var agentStatus = new TextShimmer
{
    Text = "正在起草计划...",
    IsActive = true,
    SweepDuration = TimeSpan.FromMilliseconds(1800),
    BandSpreadEm = 2.2,
    BandAngleDeg = 15.0,
    HighlightIntensity = 1.0,
};

// 零 DOM 重建地以代码切换文案、暂停、恢复或结束扫光：
agentStatus.SetText("正在撰写摘要...");
agentStatus.Pause();
agentStatus.Play();
agentStatus.SetActive(false);
```

### 结构

1. **无障碍状态桥接**（`data-part="text"`）：视觉隐藏的 `sr-only` 节点，保持 DOM `TextContent` 同步并采样首端高光颜色用于渲染对齐校验。
2. **保留式扫光绘制表面**（`data-part="shimmer-surface"`）：标记为 `aria-hidden="true"` 的 `DrawingSurface`，缓存 `TextLayout` 并直接绘制 7 段钟形线性渐变高光，全程零 DOM 重建。
3. **OKLab 混合静止底色**（`BaseColor`、`BaseMix`）：未显式设置 `BaseColor` 时，在 OKLab 空间将 `BaseMix`（默认 `12%`）的高光色混入 `TextMuted`，使底色在浅色与深色主题下都保持清晰柔和的对比度。
4. **倾斜钟形高光带**（`BandSpreadEm`、`BandAngleDeg`、`HighlightColor`、`HighlightIntensity`）：平滑钟形衰减光带（`BellStrength`），默认倾斜 `15°`（设为 `0°` 时为严格垂直扫光）。

### 运行、暂停与收敛状态

- **运行中**（`IsActive="true"` 且 `IsPaused="false"`）：高光带按 `SweepDurationMs`（默认 `1800ms`）从左向右扫过，每次扫过后停顿 32% 时长，并在根节点标注 `data-status="busy"`。
- **已暂停**（`IsPaused="true"` 或调用 `Pause()`）：原地冻结当前 `Sweep` 相位并立即停止 `UIClock`；调用 `Play()` 可从冻结位置继续扫光。
- **已收敛**（`IsActive="false"` 或调用 `SetActive(false)`）：飞行中的光带会平稳滑出文字末端，随后 `Settle` 过渡到 `1` 呈现纯正前景色并停止时钟。

### 文案切换与节奏调节

在挂载状态下更新 `Text` 或调用 `SetText(...)` 时，新文案会触发带有模糊升起的切换动效，同时容器宽度沿 `ArcSpring.Morph` 平滑缩放。可通过 `SweepDuration`（`TimeSpan`）或 `SweepDurationMs`（默认 `1800`）调整扫光节奏：长时间后台同步建议设为 `2600`–`3200ms`，即时 AI 交互建议保持 `1100`–`1800ms`。

### 组合属性与设计令牌

`TextShimmer` 支持通过 `Class` 向根 `Span` 合并样式类，并通过 `Rest` 透传其余未匹配属性。

组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### 最佳实践

- 使用明确描述当前动作的文案（如 `"正在读取 14 个文件..."`、`"正在编译 212 个模块"`），确保在 `Reduced` 或 `Off` 动效模式下仅凭文字也能准确传达状态。
- 保持单行简短文案（建议不超过约 40 个字符），并在同一视野中尽量只保留一到两处活跃扫光，避免分散注意力。
- 任务完成或失败时优先通过 `SetActive(false)` 或 `IsActive="false"` 让光带自然滑出收敛，而不是直接销毁组件造成布局突跳。

## 示例

### 光带倾角、宽度与节奏对比

对比严格垂直扫光（`0°`）、精致倾斜高光（`15°`）、宽幅柔和扩散（`3.4em`）与轻快节奏（`1100ms`）。

<Demo name="Band angle, spread & cadence" />

### 排版字号与对比度标尺

OKLab `12%` 前景色与弱化色混合算法在浅色与深色主题及各种字号下均能保持舒适可读性与清晰的扫光层次。

<Demo name="Typography & contrast scale" />

## 动效

- 默认以 `15°` 倾角和 `2.2em` 半宽的 7 段钟形线性渐变光带在 `SweepDurationMs`（`1800ms`）内扫过文字，两次扫光间留有 32% 时长的静止间隙。
- 挂载后更改 `Text` 会触发模糊升起切换与 `ArcSpring.Morph` 宽度弹簧；将 `IsActive` 设为 `false` 时，当前光带会先平稳滑出再过渡为实色文字。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 模式在 `UIClock` 上运行扫光与文本切换动画；**Reduced** 与 **Off** 模式下停止扫光，直接稳态切换文本并立即停止 `UIClock`。

## 无障碍与键盘

- **ARIA 属性**：根 `Span` 将 `aria-label` 设为当前 `Text`，并在 `sr-only` 元素（`data-part="text"`）中保存完整状态文案；`DrawingSurface` 标记为 `aria-hidden="true"`，避免装饰性光带干扰读屏器逐字朗读。
- **状态属性**：根节点提供 `data-active`、`data-paused` 与 `data-status`（激活时为 `"busy"`，收敛后为空字符串）。如需自动播报步骤变更或完成状态，请在外层包裹 `aria-live="polite"` 区域。
- **键盘交互**：纯展示型状态提示组件，不接收焦点，也不占用 Tab 停靠点。

## 响应式与性能

- **单行度量**：组件以 `inline-flex items-baseline` 单行呈现并按文本自身宽度测量；在窄栏状态条或移动端页头中请控制文字长度以防裁切。
- **零重建渲染**：`TextShimmerRenderer` 在 `DrawingSurface` 上缓存 `TextLayout`，动画帧期间 `BuildCount` 严格恒定，并在暂停、收敛、`Reduced`/`Off` 模式或组件卸载时立即停止 `UIClock`。

## API 参考

`TextShimmer` 的公开属性、方法与诊断指标：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `BandAngleDeg` | `double` | `15` | 线性渐变光带的倾斜角度（度，`0°` 表示严格垂直）。 |
| `BandSpreadEm` | `double` | `2.2` | 7 段钟形高光带的半宽（单位 `em`）。 |
| `BaseColor` | `Color?` | `null` | 可选的显式静止底色，设置后覆盖 OKLab `BaseMix` 计算值。 |
| `BaseMix` | `double` | `0.12` | 静止底色在 OKLab 空间中将高光色混入 `TextMuted` 的比例。 |
| `HighlightColor` | `Color?` | `null` | 可选的显式峰值高光颜色，设置后覆盖继承的前景色。 |
| `HighlightIntensity` | `double` | `1.0` | `[0, 1]` 区间内的峰值高光强度倍率。 |
| `IsActive` | `bool` | `true` | 为 `true` 时持续扫光；设为 `false` 后飞行中的光带滑出并稳定为实色文字。 |
| `IsPaused` | `bool` | `false` | 就地暂停扫光而不重置 `Sweep` 相位，并立即停止 `UIClock`。 |
| `SweepDuration` | `TimeSpan?` | `null` | 可选的 `TimeSpan` 单次扫光时长，设置后覆盖 `SweepDurationMs`。 |
| `SweepDurationMs` | `int` | `1800` | 单次从左向右扫光的时长（毫秒，随后附带 32% 时长的停顿）。 |
| `Text` | `string` | `""` | 显示的状态文案；挂载后更新会触发模糊升起与 `Morph` 宽度弹簧过渡。 |
| `Class` | `string?` | `null` | 合并到根元素上的附加样式类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `BuildCount` | `int` | `0`（只读） | `Build` 执行次数（动画全过程中严格保持不变）。 |
| `EffectiveSweepDurationSeconds` | `double` | `1.8`（只读） | 当前生效的单次扫光时长（秒）。 |
| `IsAnimating` | `bool` | `false`（只读） | `UIClock` 是否正在调度扫光、滑出、收敛或文案切换动画。 |
| `IsSweeping` | `bool` | `false`（只读） | 持续高光扫光是否正在积极运行中。 |
| `MeasureCount` | `int` | `0`（只读） | 保留式 `DrawingSurface` 测量固有尺寸的次数。 |
| `PaintCount` | `int` | `0`（只读） | 保留式 `DrawingSurface` 绘制的次数。 |
| `Settle` | `double` | `0.0`（只读） | 收敛系数（`0` = 闪光底色态，`1` = 实色前景文字）。 |
| `Sweep` | `double` | `0.0`（只读） | 归一化扫光位置（`0` 在文本左侧，`1` 在文本右侧）。 |

命令式方法：`Pause()`、`Play()`、`SetActive(bool active)`、`SetText(string text)`，以及静态辅助方法 `BandCenter(...)` 与 `BellStrength(double)`。

## 相关组件

- [骨架屏](/arc/skeleton)：内容尚未返回时匹配布局形状的占位骨架。
- [进度条](/arc/progress)：已知明确完成比例或百分比时的确定性进度条。
- [步骤条](/arc/stepper)：展示具有固定名称阶段的多步骤流程指示器。
- [文字变形](/arc/text-morph)：离散状态标签更新时的逐字或逐词平滑变形。
- [文字呈现](/arc/text-reveal)：适合首屏主标题的一次性羽化模糊入场。
- [警告提示](/arc/alert)：任务失败或需要用户立即介入时的静态提示框。

## 源码

- `src/AwA.Arc.Primitives/TextEffects/TextShimmer.cs`
- NuGet 包：`AwAUI.Arc`
