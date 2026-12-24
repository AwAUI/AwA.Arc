---
title: "状态点"
summary: "带几何形状编码的实时状态标记，支持 online、busy、away、degraded、offline 与自定义状态，具备单画布原地形状变形、2.8 秒同步呼吸光晕与宽度弹性标签切换。"
---

<Demo name="Live status morphing" />

## 何时使用

`StatusDot` 用于传达服务运行状况或成员可用状态，且不单纯依赖颜色区分。每个内置预设都将独特的几何图形（`Dot`、`Bar`、`Moon`、`Diamond`、`Ring`）与语义色调和可读标签配对；当 `Status` 或 `Label` 变化时，标记在单个 `DrawingSurface` 上原地平滑变形（零逐帧 DOM 重建），右侧标签则通过 `ArcSpringWidth` 弹性调整容器宽度，避免周围排版突然跳动。

- **系统总览与运行状态横幅**：在汇总状态条上保留 `Pulse="true"`（`"online"` 的默认行为）并开启 `Announce="true"`，而在下方各服务明细行上设为 `Pulse="false"`，让列表保持沉稳可读。
- **实时任务、服务节点与智能体状态**：在 `"online"`（正常）、`"degraded"`（警告菱形）、`"busy"`（危险横杠）、`"away"`（离开月牙）和 `"offline"`（中性圆环）之间实时平滑变形切换。
- **头像角标状态指示**：设置 `ShowLabel="false"` 仅显示紧凑几何标记，同时把状态文本保留在 `sr-only` 节点中供读屏器读取。
- **自定义业务状态**：传入任意自定义 `Status` 键并搭配 `Label`、`Tone`、`Shape` 与 `Color` 覆写（例如使用 `StatusDotTone.Info` 和 `StatusDotShape.Ring` 表示 `"maintenance"`）。

## 何时不用

- **分类标签或带背景边框的多词状态牌**：请使用 [徽标](/arc/badge)（如 `Beta`、`Paid`、`v2.4`）。
- **展示多天历史可用率柱状条**：请使用 [可用率状态](/arc/uptime-status)。
- **包含姓名首字母或照片的完整人物头像**：请使用带 `PresenceStatus` 的 [头像](/arc/avatar) 或面向实时协作的 [在线成员堆叠](/arc/presence-stack)。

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

<div class="flex flex-wrap items-center gap-4">
    <StatusDot Status="online" Announce="true" />
    <StatusDot Status="busy" />
    <StatusDot Status="away" />
    <StatusDot Status="degraded" />
    <StatusDot Status="offline" />
</div>
```

### 编程式 C# 用法

```csharp
using AwA.Arc;

var summary = new StatusDot
{
    Status = "online",
    Label = "All systems operational",
    Size = StatusDotSize.Lg,
    Announce = true,
};

var maintenance = new StatusDot
{
    Status = "maintenance",
    Label = "Scheduled maintenance",
    Tone = StatusDotTone.Info,
    Shape = StatusDotShape.Ring,
    Size = StatusDotSize.Sm,
    Pulse = false,
};
```

## 示例

### 服务健康列表

在顶部汇总指标保留 `Pulse`，而在各个服务行中将 `Pulse` 设为 `false`，防止多行脉冲同时闪烁分散注意力。

<Demo name="Service health list" />

### 头像状态角标、尺寸与自定义状态

在头像角标或高密度表格中使用 `ShowLabel="false"`，界面只显示紧凑几何图形，状态文案保留在 `sr-only` 无障碍文本中。

<Demo name="Presence on avatars, sizes & custom status" />

## 结构与状态

1. **矢量图形绘制面**（`data-slot="arc-status-dot-mark"`）：单个 `DrawingSurface`（`8×8`、`10×10` 或 `12×12` px），绘制带形状编码的几何图形、可选镂空底色（`CutoutColor`，用于非默认表面背景）以及 2.8 秒周期的同步实时光晕脉冲（`PulseCycleSeconds`）。
2. **宽度弹性标签槽**（`data-slot="arc-status-dot-label"`）：使用 `ArcSpringWidth`（`ArcSpring.Morph`）包裹标签文字（`Sm` 为 `12 px`，`Md`/`Lg` 为 `14 px`），当 `Label` 文本长度变化时平滑过渡宽度而不让相邻元素跳变。
3. **无障碍隐藏文本**（`data-slot="arc-status-dot-sr-label"`）：当 `ShowLabel` 为 `false` 时，将解析后的状态文本渲染进 `sr-only` `<span>`。

### 内置预设与几何图形映射

| 预设 `Status` | 默认 `Label` | 默认 `Tone` | 默认 `Shape` | 默认 `Pulse` |
| --- | --- | --- | --- | --- |
| `"online"` | `"Online"` | `StatusDotTone.Success` | `StatusDotShape.Dot` | `true` |
| `"busy"` | `"Busy"` | `StatusDotTone.Danger` | `StatusDotShape.Bar` | `false` |
| `"away"` | `"Away"` | `StatusDotTone.Warning` | `StatusDotShape.Moon` | `false` |
| `"degraded"` | `"Degraded"` | `StatusDotTone.Warning` | `StatusDotShape.Diamond` | `false` |
| `"offline"` | `"Offline"` | `StatusDotTone.Neutral` | `StatusDotShape.Ring` | `false` |
| 自定义键值（如 `"maintenance"`） | 首字母大写 `Status` | `StatusDotTone.Neutral` | `StatusDotShape.Dot` | `false` |

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 类名合并到根 `<span>`（`inline-flex items-center whitespace-nowrap align-middle`），`Rest` 通过 `[CaptureUnmatchedAttributes]` 透传未匹配属性。

### 设计令牌

本组件及其图形绘制引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

切换 `Status` 时，组件通过弹簧标量（`stiffness: 310`、`damping: 26`，约 380–460 ms 收敛）平滑插值圆角比例、45° 菱形旋转、圆环内孔比例、水平横杠镂空及月牙切角，同时伴随 `240 ms` 颜色交叉淡化与 `ArcSpringWidth` 宽度弹簧过渡；`Pulse` 启用时环绕圆点播放 `2.8 s` 同步呼吸光晕。遵循 `ArcThemeManager.MotionLevel`（及 `MotionLevelOverride`）：**Reduced** 立即切换几何形状、关闭脉冲并将颜色淡入缩短至 `120 ms`；**Off** 禁用全部弹簧、宽度动画与脉冲定时器。

## 无障碍与键盘

- **非颜色依赖识别**：每种内置状态均同时使用独特几何图形（`Dot`、`Bar`、`Moon`、`Diamond`、`Ring`）、语义颜色和明确文本标签（可见或 `sr-only`）表达。
- **实时状态播报**：设置 `Announce="true"` 会在根 `<span>` 上添加 `role="status"` 与 `aria-live="polite"`，状态切换时温和播报给辅助技术。
- **非聚焦状态原语**：`StatusDot` 仅作状态展示，不参与键盘焦点顺序。

## 响应式与性能说明

- **零逐帧 DOM 重建**：弹簧形状变形、颜色插值与光晕脉冲均直接更新内部标量并重绘 `DrawingSurface`，不会触发组件 `Build()` 重建。

## API 参考

`StatusDot` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Announce` | `bool` | `false` | 添加 `role="status"` 与 `aria-live="polite"` 以支持实时状态更新播报。 |
| `Color` | `string?` | `null` | 可选自定义十六进制/CSS 颜色覆写，替代语义 `Tone` 颜色。 |
| `CutoutColor` | `string?` | `null` | 当状态点位于非默认表面背景上时指定镂空背景色（十六进制）。 |
| `Label` | `string?` | `预设 / 首字母大写` | 自定义可见及读屏标签文本（如 `"Operational"` 或 `"Busy until 3 pm"`）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 用于演示与确定性测试的实例级动效级别覆写。 |
| `Pulse` | `bool?` | `"online"` 时为 `true` | 同步的 2.8 秒实时呼吸光晕脉冲（`null` 时仅 `"online"` 开启）。 |
| `Shape` | `StatusDotShape?` | `跟随预设` | 覆盖默认几何形状：`Dot`、`Ring`、`Bar`、`Moon` 或 `Diamond`。 |
| `ShowLabel` | `bool` | `true` | 是否在标记旁显示文本标签；为 `false` 时保留在 `sr-only` 元素中。 |
| `Size` | `StatusDotSize` | `StatusDotSize.Md` | 标记尺寸（`Sm` 8 px、`Md` 10 px、`Lg` 12 px）及对应字号（`Sm` 12 px，其余 14 px）。 |
| `Status` | `string` | `"online"` | 状态预设键（`"online"`、`"busy"`、`"away"`、`"degraded"`、`"offline"`）或自定义状态键。 |
| `Tone` | `StatusDotTone?` | `跟随预设` | 语义色彩角色覆写：`Success`、`Info`、`Warning`、`Danger` 或 `Neutral`。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用弹簧形态变形、2.8 秒脉冲光晕与宽度弹性标签过渡。 |
| `Reduced` | `1` | 立即切换几何形状、关闭脉冲光晕并将颜色渐变缩短为 120 ms。 |
| `Off` | `2` | 禁用全部变形、宽度弹性与脉冲定时器，状态更新立即生效。 |

### `StatusDotShape`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Dot` | `0` | 实心填充圆点（`online` 默认）。 |
| `Ring` | `1` | 空心环形圆圈（`offline` 默认）。 |
| `Bar` | `2` | 带居中水平减号镂空的实心圆点（`busy` 默认）。 |
| `Moon` | `3` | 左上角镂空的新月形（`away` 默认）。 |
| `Diamond` | `4` | 旋转 45° 的圆角菱形（`degraded` 默认）。 |

### `StatusDotSize`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Sm` | `0` | 8 px 小号标记，搭配 12 px 标签与 6 px 间距（`gap-1.5`）。 |
| `Md` | `1` | 10 px 中号标记，搭配 14 px 标签与 8 px 间距（`gap-2`，默认）。 |
| `Lg` | `2` | 12 px 大号标记，搭配 14 px 标签与 8 px 间距（`gap-2`）。 |

### `StatusDotTone`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Success` | `0` | 正向绿色语义色调（`online` 默认）。 |
| `Info` | `1` | 品牌/信息强调色调，适合维护中等自定义状态。 |
| `Warning` | `2` | 警示琥珀色调（`away` 与 `degraded` 默认）。 |
| `Danger` | `3` | 严重/忙碌红色调（`busy` 默认）。 |
| `Neutral` | `4` | 弱化中性色调（`offline` 与未识别自定义键默认）。 |

## 相关组件

- [徽标](/arc/badge)：支持 7 种语义变体与可选状态圆点的紧凑药丸标签。
- [头像](/arc/avatar)：带确定性 OKLCH 色彩映射、首字母回退与状态圆点的圆形身份标识。
- [可用率状态](/arc/uptime-status)：多时段服务历史可用率时间条。
- [在线成员堆叠](/arc/presence-stack)：带活动状态光环与可展开花名册弹窗的实时协作头像堆叠。

## 源码

- `src/AwA.Arc.Primitives/Avatars/StatusDot.cs`
- NuGet 包：`AwAUI.Arc`
