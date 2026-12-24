---
title: "计费切换"
summary: "带有内联优惠徽标的按月/按年计费周期切换器。"
---

<Demo name="Preview" />

## 何时使用

`BillingToggle` 是专用于切换按月或按年计费周期的胶囊型分段开关，常置于定价页顶部或工作区账单设置卡片中。配合 [计费价格](/arc/billing-price) 使用时，切换周期会同步触发金额滚动、展示折前原价并切换周期后缀。

- **定价页周期切换**：让潜在客户在按月与按年计费之间快速对比，并通过年付选项旁的内联 `"Save 20%"` 徽标直观突出折扣。
- **工作区套餐升级或续费**：管理员在确认变更前即可预览月付和年付的账单差异。
- **结账摘要周期确认**：在付款确认页中让用户最后核对并切换订阅周期。

## 何时不用

- **切换与价格无关的视图或筛选**：用于切换列表/看板、时间范围或状态筛选时，请使用 [分段控件](/arc/segmented-control)。
- **超过两个选项或需要详细说明**：当每个选项需要多行解释或存在三个以上互斥方案时，请使用 [单选组](/arc/radio-group) 或 [单选卡片](/arc/radio-cards)。
- **单一布尔开关设置**：例如“到期自动续费”，请使用即时生效的 [开关](/arc/switch)。
- **较长的币种或地区列表**：请使用 [选择器](/arc/select) 或 [组合框](/arc/combobox)。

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

<BillingToggle Period="@_period.Value"
               PeriodChanged="p => _period.Value = p"
               MonthlyLabel="Monthly"
               AnnualLabel="Annual"
               SavingsBadge="Save 20%" />

@code {
    readonly State<BillingPeriod> _period = new(BillingPeriod.Annual);
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var period = new State<BillingPeriod>(BillingPeriod.Annual);

new BillingToggle
{
    Period = period.Value,
    PeriodChanged = p => period.Value = p,
    MonthlyLabel = "Monthly",
    AnnualLabel = "Annual",
    SavingsBadge = "Save 20%",
};
```

### 与 `BillingPrice` 联动

在同一个 `PeriodChanged` 回调中更新状态（或让两者共享同一个 `State<BillingPeriod>`），确保金额、`WasAmount` 与 `Period` 文案始终保持同步。

### 文案建议

- **选项标签保持简短**：使用 `"按月"` / `"按年"` 或 `"Monthly"` / `"Annual"` 等简短词语，避免“按月支付账单”等长句，防止胶囊过宽。
- **徽标直白明确**：如 `"省 20%"` 或 `"Save 20%"`；若年付无折扣，可将 `SavingsBadge` 设为 `null` 或 `""` 隐藏徽标。

## 结构与状态

### 结构

1. **胶囊轨道**：带 `rounded-pill border border-border bg-surface-muted p-[3px]` 的外框，水平容纳两个周期按钮。
2. **滑动滑块（`arc-billing-thumb`）**：位于激活选项下方的凸起胶囊（`bg-surface-raised shadow-thumb`），通过 `ArcLayoutWatch` 测量并平滑定位。
3. **周期按钮（`arc-billing-option`）**：两个 `Role.Radio` 按钮（`min-h-[34px] px-3.5`），分别渲染 `MonthlyLabel` 与 `AnnualLabel`。
4. **优惠徽标（`arc-billing-savings`）**：位于 `AnnualLabel` 旁的可选胶囊徽标；选中 `BillingPeriod.Annual` 时，色彩由静默灰（`bg-foreground/[0.06] text-secondary`）转为成功绿（`bg-success-subtle text-success`）。

### 受控与非受控状态

- 传入 `Period` + `PeriodChanged` 由外部状态完全接管。
- 省略 `Period` 并设置 `DefaultPeriod`（默认为 `BillingPeriod.Monthly`）即可作为非受控组件使用。

### 交互状态

- **禁用态（`Disabled`）**：同时禁用内部两个单选按钮，降低不透明度（`disabled:opacity-45`）并拦截指针与键盘激活。
- **键盘焦点环**：获得键盘焦点时在当前选项周围绘制 `2px` 焦点环（`focus-visible:ring-2 focus-visible:ring-focus-ring`）。

### 组合与通用属性

支持 `Class`（合并到根容器）以及 `Rest`（向根元素透传额外属性，例如自定义 `aria-label`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-surface-muted`, `--arc-surface-raised`, `--arc-surface`, `--arc-border`, `--arc-border-subtle`, `--arc-foreground`, `--arc-secondary`, `--arc-muted`, `--arc-success`, `--arc-success-subtle`, `--arc-focus-ring`

## 动效

- **滑块测量位移动效**：`BillingToggle` 在布局完成后测量激活按钮的几何位置，并将凸起滑块 `arc-billing-thumb` 平滑平移至目标选项下方。
- **徽标色彩过渡**：切换至 `BillingPeriod.Annual` 时，优惠徽标在 `240ms` 内柔和过渡为成功提示色调。
- **动效等级**：遵循 `ArcThemeManager.MotionLevel`：**Full** 播放滑块位移与色彩过渡，**Reduced** 减弱动画幅度，**Off** 立即到位。

## 无障碍与键盘

- **语义角色**：根元素为 `role="radiogroup"`，默认 `aria-label="Billing period"`（可通过 `Rest` 覆盖）；两个选项均使用 `Role.Radio`。
- **ARIA 属性**：每个选项实时维护 `aria-checked="true"|"false"` 与 `data-state="active"|"inactive"`；装饰性滑块标记 `aria-hidden="true"`。
- **键盘交互**：使用 `Tab` / `Shift+Tab` 在按月和按年按钮之间移动焦点，按 `Space` 或 `Enter` 激活聚焦的周期选项。

## API 参考

`BillingToggle` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AnnualLabel` | `string` | `"Annual"` | 按年选项的显示文本。 |
| `DefaultPeriod` | `BillingPeriod` | `Monthly` | 非受控模式下的初始计费周期。 |
| `Disabled` | `bool` | `false` | 禁用用户交互并置灰两个选项。 |
| `MonthlyLabel` | `string` | `"Monthly"` | 按月选项的显示文本。 |
| `Period` | `BillingPeriod?` | `null` | 受控计费周期（`BillingPeriod.Monthly` 或 `BillingPeriod.Annual`）。 |
| `SavingsBadge` | `string?` | `"Save 20%"` | 显示在按年标签旁的可选优惠胶囊文本；设为 `null` 可隐藏。 |
| `PeriodChanged` | `Action<BillingPeriod>?` | `null` | 用户切换计费周期时触发的回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |

## 配套类型

### `BillingPeriod`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Monthly` | `0` | 按月计费周期。 |
| `Annual` | `1` | 按年计费周期，激活时会高亮显示 `SavingsBadge`。 |

## 相关组件

- [计费价格](/arc/billing-price)：支持数字滚动、原价划线和周期切换的价格展示组件。
- [分段控件](/arc/segmented-control)：带凸起滑块的紧凑模式切换器。
- [单选组](/arc/radio-group)：带清晰强调色圆点指示器的互斥选项列表。
- [单选卡片](/arc/radio-cards)：带标题、描述、徽标与强调色选中边框的选项卡片。
- [开关](/arc/switch)：42x24 / 34x20 胶囊开关，具备弹簧滑块位移动效。

## 源码

- `src/AwA.Arc.Primitives/Toggles/BillingToggle.cs`
- NuGet 包：`AwAUI.Arc`
