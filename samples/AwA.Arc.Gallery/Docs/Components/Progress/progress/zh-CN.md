---
title: "进度条"
summary: "支持确定与不确定模式的线性进度轨道，提供语义色调、多尺寸预设与可选百分比标题行。"
---

<Demo name="Preview" />

## 何时使用

`Progress` 用于展示总量已知任务的推进程度（例如文件上传、数据导入、批量导出或后台同步），或在总耗时未知时通过不确定模式指示正在运行。它位于所描述内容的上方或旁边，将圆角胶囊轨道与可选的标题行（`Label` 与 `ShowLabel`）组合在一起。

- **文件上传与批量导出**：配置 `Label="Uploading 4 files"` 与 `ShowLabel="true"`，让用户随着分块完成直观看到精确百分比。
- **按业务总数计量的导入任务**：将 `Max` 设为总行数（例如 `2400`），将 `Value` 设为已处理行数，组件会自动按同单位计算完成比例。
- **总时长未知的后台同步**：在索引重建或远程任务等待阶段设置 `Indeterminate="true"`，向用户反馈系统仍在处理中。
- **多任务迁移面板**：为并行任务分别渲染进度条，并结合 `ProgressTone.Success`、`ProgressTone.Warning` 与 `ProgressTone.Danger` 区分已完成、缓慢或接近上限的状态。

## 何时不用

- **内容加载期间的版面占位**：尚未拿到数据时，请使用 [Skeleton](/arc/skeleton) 预留头像、标题与段落的几何轮廓。
- **相对配额上限的资源用量**：需要随阈值自动从正常切换为警告和危险色的存储、席位或 API 用量，请使用 [Usage meter](/arc/usage-meter)。
- **紧凑空间内的圆形状态指示**：在工具栏、表格单元格或空状态中需要更小占地面积时，请使用 [Progress ring](/arc/progress-ring)。
- **仪表板核心单一指标**：准时率或可用性等指标盘请使用 [Gauge](/arc/gauge) 或 [Metric card](/arc/metric-card)。
- **固定步骤序列**：由命名步骤组成的多步流程请使用 [Stepper](/arc/stepper) 或 [Wizard](/arc/wizard)。
- **距固定时刻的剩余时间**：以倒数时间为核心信息的场景请使用 [Countdown](/arc/countdown)。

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

<div class="flex w-full max-w-lg flex-col gap-3">
    <Progress Label="正在上传 4 个文件"
              Value="64"
              Max="100"
              ShowLabel="true"
              Tone="@ProgressTone.Accent" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var uploadBar = new Progress
{
    Label = "正在导入联系人",
    Value = 1392,
    Max = 2400,
    ShowLabel = true,
    Tone = ProgressTone.Accent,
    Size = ControlSize.Medium,
};
```

### 计数进度示例

将 `Value` 绑定到响应式状态 `State<double>` 或在每个批次完成时更新。`Progress` 会自动将 `Value` 限制在 `[0, Max]` 区间内（当 `Max <= 0` 时回退为 `100`），并使用 `tabular-nums` 等宽数字避免百分比跳位。

<Demo name="Counted Value" />

### 语义色调、尺寸与不确定模式

支持 `ControlSize.Small`（`h-1.5`）、`ControlSize.Medium`（`h-[7px]`，默认）与 `ControlSize.Large`（`h-3`）三种轨道高度，搭配 `ProgressTone`（`Accent`、`Success`、`Warning`、`Danger`），或开启 `Indeterminate="true"` 显示 40% 宽度的呼吸进度块。

<Demo name="Tones, Sizes & Indeterminate" />

### 结构与状态

1. **标题行**（当 `ShowLabel` 为 `true` 或 `Label` 非空时渲染）：左侧显示 `Label`（`text-xs font-medium text-foreground`），右侧在确定模式且 `ShowLabel="true"` 时显示右对齐的等宽百分比读数（`{0:0}%`）。
2. **轨道（`arc-progress-track`）**：全宽胶囊容器（`rounded-pill border border-border bg-surface-muted overflow-hidden`），挂载 `role="progressbar"` 与 ARIA 范围属性。
3. **填充条（`arc-progress-fill`）**：确定模式下按百分比平滑过渡宽度；不确定模式下以 `w-2/5`（40%）宽度运行环境呼吸动效 `ArcAmbientEffect.Breathe`。
4. **根节点属性**：输出 `data-slot="arc-progress"`、`data-tone="<tone>"`，不确定模式下附加 `data-indeterminate="true"`。

### 组合与设计令牌

`Progress` 支持通过 `Class` 与 `Rest`（`[CaptureUnmatchedAttributes]`）向根元素传入自定义样式或属性，内部引用 `--arc-accent`、`--arc-success`、`--arc-warning`、`--arc-danger`、`--arc-border`、`--arc-surface-muted`、`--arc-foreground` 与 `--arc-secondary`。

### 最佳实践

- **按批次或按文件更新 `Value`**：避免按每个字节高频更新，让宽度平滑过渡保持稳定可读。
- **在 `Label` 中写明任务名称**：使用“动词+对象”的短语（例如 `"Uploading 4 files"`），避免只写 `"Progress"` 或在标题文本中重复写百分比。
- **保持 `Value` 与 `Max` 单位一致**：统计 2,400 行数据时直接设置 `Max="2400"` 并传入已处理行数，由组件统一计算百分比。

## 动效

- **确定填充过渡**：当 `Value` 或 `Tone` 改变时，`width` 与 `background-color` 使用 `--ease-arc-smooth` 在 `717 ms` 内平滑过渡。
- **不确定呼吸动效**：不确定模式下通过 `ArcAmbientMotion` 为 40% 宽度填充条附加 `ArcAmbientEffect.Breathe`，并在关闭不确定模式或卸载时自动清理。
- **主题动效等级**：自动遵循 `ArcThemeManager.MotionLevel`，在 `Reduced` 与 `Off` 模式下减弱或立即完成过渡。

## 无障碍与键盘

- **进度条语义**：轨道元素声明 `role="progressbar"`、`aria-valuemin="0"`、`aria-valuemax`（解析后的 `Max`），确定模式下设置 `aria-valuenow`（不确定模式下自动省略）。
- **无障碍名称**：设置 `Label` 时自动将其作为轨道的 `aria-label`；当省略可见 `Label`（例如嵌入表格行）时，请通过 `Rest` 传入 `aria-label`。
- **只读非聚焦**：`Progress` 不获取键盘焦点。暂停或取消任务的按钮应放在进度条旁的常规 `Tab` 顺序中。

## API 参考

`Progress` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | 当前进度值，限制在 `[0, Max]` 范围内。 |
| `Max` | `double` | `100` | 最大进度上限；当设为零或负数时回退为 `100`。 |
| `Indeterminate` | `bool` | `false` | 当总工作量未知时显示 40% 宽度的呼吸进度条。 |
| `Tone` | `ProgressTone` | `ProgressTone.Accent` | 填充语义色调：`Accent`、`Success`、`Warning` 或 `Danger`。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 轨道高度预设：`Small`（`6 px`）、`Medium`（`7 px`）或 `Large`（`12 px`）。 |
| `ShowLabel` | `bool` | `false` | 确定模式下是否在标题行右侧显示百分比读数。 |
| `Label` | `string?` | `null` | 显示在轨道上方的描述性标签，同时用作 `aria-label`。 |
| `Class` | `string?` | `null` | 合并到根包装容器上的附加 Tailwind/Arc 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根节点的未匹配属性字典。 |

## 配套类型

### `ControlSize`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑高度（`6 px` / `h-1.5`），适合密集列表行与行内槽位。 |
| `Medium` | `1` | 默认高度（`7 px` / `h-[7px]`），适合表单与常规卡片。 |
| `Large` | `2` | 醒目高度（`12 px` / `h-3`），适合顶部总览与数据迁移面板。 |

### `ProgressTone`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Accent` | `0` | 默认品牌强调色填充（`bg-accent`）。 |
| `Success` | `1` | 语义绿色填充（`bg-success`），表示已完成或健康进度。 |
| `Warning` | `2` | 语义琥珀色填充（`bg-warning`），表示警告或接近阈值。 |
| `Danger` | `3` | 语义红色填充（`bg-danger`），表示危险阈值或异常任务。 |

## 相关组件

- [Progress ring](/arc/progress-ring)：带弹簧圆弧扫描与不确定旋转模式的环形进度指示器。
- [Usage meter](/arc/usage-meter)：基于 `Progress` 构建的配额用量表，支持自动警告与危险变色。
- [Skeleton](/arc/skeleton)：矩形、圆形与多行文本骨架屏占位符。
- [Stepper](/arc/stepper)：支持已完成、进行中与错误状态的步骤条。
- [Onboarding checklist](/arc/onboarding-checklist)：集成 `ProgressRing` 与交互步骤的新手引导清单。
- [Countdown](/arc/countdown)：由 `UIClock` 驱动的等宽数字倒计时器。

## 源码

- `src/AwA.Arc.Primitives/Progress/Progress.cs`
- NuGet 包：`AwAUI.Arc`
