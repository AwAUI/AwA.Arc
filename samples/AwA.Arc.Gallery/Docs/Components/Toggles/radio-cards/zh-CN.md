---
title: "单选卡片"
summary: "带标题、描述、徽标与强调色选中边框的富交互单选卡片网格。"
---

<Demo name="Preview" />

## 何时使用

`RadioCards` 将互斥单选项呈现为结构化的带边框卡片，适合在纯文字标签不足以支撑决策时提供更丰富的对比信息。每个 `RadioCardOption` 都可以在响应式网格中展示图标、标题、胶囊徽标与多行描述，方便用户横向对比后做出选择。

- **订阅套餐选择**：对比 Starter、Pro 与 Enterprise 方案，通过图标、`"Popular"` 徽标和特性摘要直观呈现差异。
- **结账配送方式**：对比标准配送、加急配送与次日达的时效说明与适用条件。
- **部署区域或模型规格选择**：为计算节点或 AI 模型层级附上低延迟标签与能力简介。
- **展示不可选的受限方案**：在 `RadioCardOption` 中设置 `IsEnabled: false`，让用户了解高阶方案存在但当前不可直接选择。

## 何时不用

- **紧凑的纯文字单选列表**：仅需标题与简短说明时，请使用 [单选组](/arc/radio-group)。
- **在内容上方即时切换视图**：请使用 [分段控件](/arc/segmented-control) 来切换图表、列表或面板视图。
- **允许同时勾选多个附加项**：请使用 [复选框](/arc/checkbox)。
- **选项数量较多（超过 6 项）**：请使用 [选择器](/arc/select) 或 [组合框](/arc/combobox)，避免大面积卡片占满页面。
- **按月/按年计费周期切换**：请使用 [计费切换](/arc/billing-toggle) 搭配 [计费价格](/arc/billing-price)。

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

<RadioCards Columns="3"
            Options="_plans"
            Value="@_plan.Value"
            ValueChanged="v => _plan.Value = v" />

@code {
    readonly State<string> _plan = new("pro");
    readonly RadioCardOption[] _plans =
    [
        new("starter", "Starter", "Core primitives, OKLCH palette, and light/dark appearance.", Icon: ArcIcons.Zap),
        new("pro", "Pro", "All 67 Arc components, interactive charts, and corner presets.", Badge: "Popular", Icon: ArcIcons.Sparkles),
        new("enterprise", "Enterprise", "Custom design-token pipelines and priority engineering support.", Icon: ArcIcons.ShieldCheck),
    ];
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var plan = new State<string>("pro");

new RadioCards
{
    Columns = 3,
    Value = plan.Value,
    ValueChanged = v => plan.Value = v,
    Options =
    [
        new RadioCardOption("starter", "Starter", "Core primitives, OKLCH palette, and light/dark appearance.", Icon: ArcIcons.Zap),
        new RadioCardOption("pro", "Pro", "All 67 Arc components, interactive charts, and corner presets.", Badge: "Popular", Icon: ArcIcons.Sparkles),
        new RadioCardOption("enterprise", "Enterprise", "Custom design-token pipelines and priority engineering support.", Icon: ArcIcons.ShieldCheck, IsEnabled: false),
    ],
};
```

### 文案建议

- **标题**：使用简短名词（如 `"Starter"`、`"Pro"`、`"Express"`），避免标题与徽标、单选圆点挤在同一行导致截断。
- **徽标**：仅用于 `"Popular"` 或 `"推荐"` 等简短提示。
- **描述**：控制在一到两行短句内，保证同一行各张卡片的视觉高度均衡。

## 结构与状态

### 结构

1. **网格容器（`arc-radio-cards`）**：CSS Grid 容器（`grid w-full gap-3`），`Columns` 为 `1`–`4` 时映射到对应 `grid-cols-*` 类名，超过 `4` 列时动态设置 `grid-template-columns: repeat(n, minmax(0, 1fr))`。
2. **卡片按钮（`arc-radio-card`）**：`Role.Radio` 按钮，带有 `rounded-[20px] border border-border bg-surface p-4` 与 `arc-press-97` 按压反馈。
3. **头部行**：左侧包含可选 `16px` `Icon`、单行截断 `Title` 与可选胶囊 `Badge`；右侧为 `18px` 圆形单选指示器。
4. **单选圆点**：选中时填充 `border-control-on bg-control-on`，并通过 `animate-arc-dot-pop` 弹出内部 `6px` `bg-control-glyph` 圆点。
5. **描述文本**：位于头部行下方的可选 `13px` 次要说明文字（`text-secondary leading-snug`）。

### 交互状态

- **选中态（`data-state="checked"`）**：应用 `border-control-on bg-control-on-subtle ring-1 ring-control-on` 高亮边框与浅色底纹，并填充单选圆点。
- **未选中态（`data-state="unchecked"`）**：悬停时加深边框（`hover:border-border-strong`），按下时呈现柔和底色（`active:bg-surface-muted`）。
- **禁用态（`Disabled` 或 `option.IsEnabled == false`）**：降低卡片不透明度（`opacity-50 cursor-not-allowed`），写入 `data-disabled` 并阻止点击选中。
- **受控与非受控**：传入 `Value` + `ValueChanged`（或 `OnValueChange`）由外部控制状态；省略 `Value` 并设置 `DefaultValue` 可自管理状态。

### 组合与通用属性

支持 `Class`（合并到外层网格容器）与 `Rest`（将未匹配属性透传至 `radiogroup` 根节点，如 `aria-label`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-control-on`, `--arc-control-on-subtle`, `--arc-control-glyph`, `--arc-surface`, `--arc-surface-muted`, `--arc-border`, `--arc-border-strong`, `--arc-foreground`, `--arc-secondary`, `--arc-focus-ring`, `--arc-background`

## 动效

- **指示圆点弹出**：选中卡片时，内部 `6px` 圆点通过 `animate-arc-dot-pop` 弹性弹出。
- **按压缩放反馈**：`arc-press-97` 在指针按下时轻微缩放卡片并在松手时回弹。
- **动效等级**：遵循 `ArcThemeManager.MotionLevel`：**Full** 播放圆点弹出与按压回弹，**Reduced** 减弱动效，**Off** 立即到位。

## 无障碍与键盘

- **语义角色**：根容器设置 `role="radiogroup"`，每张卡片为 `Role.Radio` 按钮。
- **ARIA 属性**：每张卡片暴露 `aria-checked="true"|"false"` 与 `data-state="checked"|"unchecked"`；单选圆点装饰元素标记 `aria-hidden="true"`。若分组上方无可见标题，建议通过 `Rest` 补充 `aria-label`。
- **键盘交互**：使用 `Tab` / `Shift+Tab` 在卡片之间移动焦点（显示 `focus-visible:ring-2 focus-visible:ring-focus-ring`），按 `Space` 或 `Enter` 选中聚焦的卡片。

## API 参考

`RadioCards` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Columns` | `int` | `2` | 卡片网格列数（自动钳制为 `>= 1`）。 |
| `DefaultValue` | `string` | `""` | 非受控模式下的初始激活卡片值。 |
| `Disabled` | `bool` | `false` | 禁用组内所有卡片。 |
| `Value` | `string?` | `null` | 受控激活卡片值。 |
| `Options` | `IReadOnlyList<RadioCardOption>?` | `null` | 卡片选项记录集合（`Value`、`Title`、`Description`、`Badge`、`Icon`、`IsEnabled`）。 |
| `OnValueChange` | `Action<string>?` | `null` | 激活卡片值变化后触发的别名回调。 |
| `ValueChanged` | `Action<string>?` | `null` | 选中不同卡片时触发的回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |

## 配套类型

### `RadioCardOption`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 该卡片被选中时返回的唯一值标识。 |
| `Title` | `string` | `—` | 显示在卡片头部行的主标题。 |
| `Description` | `string?` | `null` | 显示在头部行下方的可选次要描述文本。 |
| `Badge` | `string?` | `null` | 显示在标题旁的可选胶囊徽标文本（如 `"Popular"`）。 |
| `Icon` | `SvgDocument?` | `null` | 显示在头部行前端的可选 `16px` 图标。 |
| `IsEnabled` | `bool` | `true` | 控制该卡片是否允许被选中。 |

## 相关组件

- [单选组](/arc/radio-group)：带清晰强调色圆点指示器的互斥选项列表。
- [计费切换](/arc/billing-toggle)：按月与按年计费周期切换器，附带内联节省徽标。
- [复选框](/arc/checkbox)：支持勾选、未勾选与半选状态的圆角复选框。
- [分段控件](/arc/segmented-control)：带凸起滑块的紧凑模式切换器。
- [切换按钮组](/arc/toggle-group)：支持单选滑动高亮与多选融合胶囊的扁平切换行。

## 源码

- `src/AwA.Arc.Primitives/Toggles/RadioCards.cs`
- NuGet 包：`AwAUI.Arc`
