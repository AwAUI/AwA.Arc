---
title: "评分"
summary: "带悬停预览与方向键步进交互的星级评分控件。"
---

<Demo name="Preview" />

## 何时使用

`Rating` 用于在紧凑的星级刻度（`1` 到 `Max`）上收集整数评分，支持零重绘的指针悬停预览与键盘方向键步进，也可通过 `ReadOnly` 模式展示不可修改的既有评分。

- **评价与满意度表单**：在评价弹窗、工单回访或 AI 回答反馈卡片中收集 1 至 5 星评分。
- **只读商品或列表评分**：在商品卡片、搜索结果行或用户评价中设置 `ReadOnly="true"` 展示已计算的星级分值。
- **自定义星级上限**：根据业务量表通过 `Max` 将总星数调整为 `3`、`5` 或 `10`。
- **适配不同版面密度**：在 `Small`（`16px`）、`Medium`（`20px`）与 `Large`（`24px`）尺寸间切换，兼顾紧凑表格与大号反馈入口。

## 何时不用

- **连续数值或大跨度百分比**：需要精细拖动连续数值时，请使用 [滑块](/arc/slider)。
- **轻量表情互动或赞踩反馈**：多用户表情计数或点赞/踩请使用 [表情回应](/arc/reactions) 或 [回复反馈](/arc/response-feedback)。
- **带文字描述的互斥选项**：每个分档都需要明确语义标签时，请使用 [单选组](/arc/radio-group)。
- **视图或筛选模式切换**：请使用 [分段控件](/arc/segmented-control)。

## 用法

安装 `AwAUI.Arc`，并确保在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<div class="flex items-center gap-3">
    <Rating Value="@_score.Value"
            ValueChanged="v => _score.Value = v"
            Max="5"
            Size="ControlSize.Large" />
    <Badge>@_score.Value / 5</Badge>
</div>

@code {
    readonly State<int> _score = new(4);
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var score = new State<int>(4);

new Rating
{
    Value = score.Value,
    ValueChanged = v => score.Value = v,
    Max = 5,
    Size = ControlSize.Large,
};
```

## 示例

### 尺寸与只读模式

对比 `Small`、`Medium`、`Large` 三种星标尺度以及不可交互的 `ReadOnly="true"` 只读展示。

<Demo name="Sizes & Read-only" />

## 结构与状态

### 结构

1. **分组容器（`arc-rating`）**：内联弹性行（`inline-flex w-fit items-center gap-1`），在指针移出容器时自动清除悬停预览。
2. **星标按钮（`arc-rating-star`）**：共 `Max` 个（至少 `1` 个）`Role.Radio` 按钮，渲染 `ArcIcons.Star`，并通过 `data-filled="true"|"false"` 反映已选及悬停预览状态。

### 变体与尺寸

- **`ControlSize.Small`**：`16px`（`size-4`）星标，适合表格单元格或紧凑元信息行。
- **`ControlSize.Medium`**（默认）：`20px`（`size-5`）星标，适合常规表单与卡片。
- **`ControlSize.Large`**：`24px`（`size-6`）星标，适合反馈弹窗与触控优先界面。

### 交互状态

- **零重建悬停预览**：指针掠过星标时直接通过 `SetAttributeOverride` 更新底层星标元素的 `data-filled` 属性，不触发组件树重建。
- **只读态（`ReadOnly`）**：保留已填充星标显示（`data-readonly="true"`），屏蔽悬停预览、点击修改与方向键步进。
- **禁用态（`Disabled`）**：禁用全部星标按钮（`disabled:opacity-45 disabled:pointer-events-none`）并写入 `data-disabled`。
- **受控与非受控**：传入 `Value` + `ValueChanged` 由外部控制状态，或通过 `DefaultValue` 自管理（分值自动钳制在 `0..Max`）。

### 组合与通用属性

`Rating` 支持 `Class`（合并到根容器）以及 `Rest`（向 `radiogroup` 根节点透传属性，如自定义 `aria-label`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-border`, `--arc-focus-ring`, `--ease-arc-snappy`

## 动效

- **灵敏缩放与填色过渡**：可交互的星标按钮采用 `467ms` `--ease-arc-snappy` 缓动，悬停时轻微放大（`hover:scale-[1.12]`），按下时缩小反馈（`active:scale-[0.86]`）。
- **动效等级**：遵循 `ArcThemeManager.MotionLevel`：**Full** 播放缩放与填色过渡，**Reduced** 减弱动画，**Off** 立即跳变。

## 无障碍与键盘

- **语义角色**：根容器设置 `role="radiogroup"` 与默认 `aria-label="Rating"`（可通过 `Rest` 覆盖），每颗星渲染为 `Role.Radio` 按钮。
- **ARIA 属性**：每颗星暴露 `aria-checked="true"|"false"` 与 `aria-label="{star} of {max}"`（如 `"4 of 5"`）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在星标按钮间移动焦点（显示 `focus-visible:ring-2 focus-visible:ring-focus-ring`）。 |
| `ArrowRight` / `ArrowUp` | 评分增加 `1` 星，最高至 `Max`（`ReadOnly` 或 `Disabled` 时不响应）。 |
| `ArrowLeft` / `ArrowDown` | 评分减少 `1` 星，最低至 `1`（`ReadOnly` 或 `Disabled` 时不响应）。 |
| `Space` / `Enter` | 激活并确认当前聚焦的星级分值。 |

## API 参考

`Rating` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultValue` | `int` | `0` | 非受控模式下的初始评分。 |
| `Disabled` | `bool` | `false` | 禁用用户交互并置灰星标。 |
| `Max` | `int` | `5` | 渲染的星星总数（自动钳制为 `>= 1`）。 |
| `ReadOnly` | `bool` | `false` | 只读展示已填充星星，屏蔽悬停、点击和键盘编辑。 |
| `Size` | `ControlSize` | `Medium` | 星标尺寸（`Small`、`Medium` 或 `Large`）。 |
| `Value` | `int?` | `null` | 受控评分值，范围在 `0` 到 `Max` 之间。 |
| `ValueChanged` | `Action<int>?` | `null` | 点击星标或通过键盘方向键步进时触发的回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |

## 配套类型

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑 `16px`（`size-4`）星标尺寸。 |
| `Medium` | `1` | 默认 `20px`（`size-5`）星标尺寸。 |
| `Large` | `2` | 大号 `24px`（`size-6`）星标尺寸，适合醒目提示与触控交互。 |

## 相关组件

- [滑块](/arc/slider)：适合连续或细粒度数值区间的滑动选择器。
- [表情回应](/arc/reactions)：适合消息或内容的表情计数互动条。
- [单选组](/arc/radio-group)：带清晰强调色圆点指示器的互斥选项列表。
- [分段控件](/arc/segmented-control)：带凸起滑块的紧凑模式切换器。
- [开关](/arc/switch)：42x24 / 34x20 胶囊开关，具备弹簧滑块位移动效。

## 源码

- `src/AwA.Arc.Primitives/Toggles/Rating.cs`
- NuGet 包：`AwAUI.Arc`
