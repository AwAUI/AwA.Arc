---
title: "徽标"
summary: "紧凑型药丸标签，支持七种 CVA 语义样式变体（Default、Accent、Secondary、Outline、Success、Warning、Danger）以及可选的同色调前置状态圆点。"
---

<Demo name="Tones" />

## 何时使用

`Badge` 是高度紧凑的药丸形标签（`min-h-[24px]`、`rounded-pill`），用于在标题旁或表格单元格内呈现状态、类别、环境标识或简短计数。其语义化设计令牌可让读者一眼分辨状态，同时控制文案长度不发生折行或挤压邻近单元格。

- **账单、构建与部署状态**：在表格行中标示 `Paid`（`Success`）、`Pending`（`Warning`）、`Failed`（`Danger`）、`Beta`（`Secondary`）或 `Queued`（`Default`）。
- **版本与环境标签**：搭配 `Accent` 或 `Outline` 在页面标题旁标注 `v2.4.0`、`Production`、`Preview` 等事实信息。
- **带前置圆点的实时状态标签**：开启 `ShowDot="true"`，在文字前添加 6 px 的同色调圆形指示点（如 `Operational`、`Degraded`、`Outage`）。
- **卡片内元数据标牌**：在卡片或列表项内突出套餐等级、区域或类别，而不引入按钮交互外观。

## 何时不用

- **完整句子的反馈提示或跨行通知**：常驻页面的说明横幅请使用 [警告提示](/arc/alert)，自动消失的短暂反馈请使用 [轻提示](/arc/toast)。
- **可点击选中、取消或删除的筛选标签**：请使用 [标签组](/arc/chip-group)。
- **带趋势说明的重点统计大数字**：请使用 [指标卡片](/arc/metric-card)。
- **人员头像上的在线状态或服务状态变形指示**：人员在线请使用 [头像](/arc/avatar) 的 `Status`，服务健康列表与状态变形动画请使用 [状态点](/arc/status-dot)。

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

<div class="flex flex-wrap items-center gap-2.5">
    <Badge Variant="@BadgeVariant.Default">Default</Badge>
    <Badge Variant="@BadgeVariant.Accent">Accent</Badge>
    <Badge Variant="@BadgeVariant.Secondary">Secondary</Badge>
    <Badge Variant="@BadgeVariant.Outline">Outline</Badge>
    <Badge Variant="@BadgeVariant.Success" ShowDot="true">Operational</Badge>
    <Badge Variant="@BadgeVariant.Warning" ShowDot="true">Degraded</Badge>
    <Badge Variant="@BadgeVariant.Danger" ShowDot="true">Outage</Badge>
</div>
```

### 编程式 C# 用法

```csharp
using AwA.Arc;

var operational = new Badge
{
    Variant = BadgeVariant.Success,
    ShowDot = true,
    Children = ["Operational"],
};

var beta = new Badge
{
    Variant = BadgeVariant.Secondary,
    Children = ["Beta"],
};
```

## 示例

### 状态圆点

设置 `ShowDot = true` 可在 `Children` 前添加一个 6 px 的同色调圆形状态点（带有 `aria-hidden="true"`），适合呈现实时运行状态。

<Demo name="Status Dots" />

## 结构与状态

1. **药丸容器**（`data-variant`）：使用 `inline-flex min-h-[24px] items-center gap-1.5 rounded-pill border px-2.5 py-0.5 text-xs font-medium leading-tight whitespace-nowrap`。
2. **可选状态圆点**（`ShowDot`）：6 px（`size-1.5`）圆点，颜色与当前 `BadgeVariant` 一致，并对辅助技术隐藏。
3. **内容插槽**（`Children`）：简短标签文本或行内图标与文字组合。

### 变体与尺寸

| 变体 | 背景与边框 | 文字颜色 | 典型场景 |
| --- | --- | --- | --- |
| `BadgeVariant.Default` | `bg-surface-muted border-border` | `text-secondary` | 中性元数据、草稿、计数 |
| `BadgeVariant.Accent` | `bg-accent border-transparent` | `text-accent-foreground` | 高对比度主强调标签 |
| `BadgeVariant.Secondary` | `bg-accent-subtle border-accent/25` | `text-accent` | Beta 标记、同步中、浅强调标签 |
| `BadgeVariant.Outline` | `bg-transparent border-border-strong` | `text-foreground` | 描边版本号与轻量分类标签 |
| `BadgeVariant.Success` | `bg-success-subtle border-success/25` | `text-success` | 已付款、正常、通过 |
| `BadgeVariant.Warning` | `bg-warning-subtle border-warning/25` | `text-warning` | 待处理、降级、即将到期 |
| `BadgeVariant.Danger` | `bg-danger-subtle border-danger/25` | `text-danger` | 失败、故障、已阻塞 |

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到药丸根节点，`Rest` 通过 `[CaptureUnmatchedAttributes]` 透传未匹配属性，`Children` 接收 `NodeList`。

### 设计令牌

本组件及其 CVA 变体引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 无障碍与键盘

- `Badge` 作为自然阅读流中的行内文本渲染；请确保文案本身能说明含义（例如写明 `"Failed"`，避免只靠红色传达错误）。
- 开启 `ShowDot` 时，装饰性圆点带有 `aria-hidden="true"`，读屏器仅朗读文字内容。
- `Badge` 不可聚焦且无点击交互；若状态需要点击打开详情，请改用 [按钮](/arc/button)。

## 响应式与性能说明

- `Badge` 默认强制 `whitespace-nowrap` 保持单行显示；在狭窄表格列中使用时，请将标签文案控制在 1–2 个简短词以内。

## API 参考

`Badge` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ShowDot` | `bool` | `false` | 在 `Children` 前方显示一个同色调小圆点指示器。 |
| `Variant` | `BadgeVariant` | `BadgeVariant.Default` | 语义样式变体：`Default`、`Accent`、`Secondary`、`Outline`、`Success`、`Warning` 或 `Danger`。 |
| `Children` | `NodeList?` | `null` | 徽标文本或行内图标与文字内容。 |
| `Class` | `string?` | `null` | 合并到药丸容器上的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |

## 配套类型

### `BadgeVariant`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Default` | `0` | 中性弱化表面样式，适合常规元数据与计数。 |
| `Accent` | `1` | 实心强调色药丸，用于高关注度标签。 |
| `Secondary` | `2` | 淡强调色药丸，适合 Beta、New 等辅助标签。 |
| `Outline` | `3` | 透明底高对比边框药丸，适合版本号与次级标注。 |
| `Success` | `4` | 正向语义样式，表示健康、已付款或通过。 |
| `Warning` | `5` | 警示语义样式，表示待处理、降级或临期。 |
| `Danger` | `6` | 危险语义样式，表示失败、阻塞或中断。 |

## 相关组件

- [状态点](/arc/status-dot)：带区分度几何形状、同步脉冲光晕与宽度弹性文字切换的状态标记。
- [头像](/arc/avatar)：带确定性 OKLCH 色彩映射、首字母回退与状态圆点的圆形身份标识。
- [标签组](/arc/chip-group)：支持交互选择与关闭的筛选标签组。
- [警告提示](/arc/alert)：适合完整句子解释与操作按钮的内联横幅。
- [指标卡片](/arc/metric-card)：带趋势变化与辅助说明的结构化 KPI 卡片。

## 源码

- `src/AwA.Arc.Primitives/Avatars/Badge.cs`
- NuGet 包：`AwAUI.Arc`
