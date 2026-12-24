---
title: "状态切换按钮"
summary: "在多个相关状态之间切换的变形胶囊按钮（如“关注 / 已关注”“发送 / 已发送”），支持弹簧宽度、逐字变形与异步折叠加载环。"
---

<Demo name="Follow & Send Cycles" />

## 何时使用

`ActionSwap` 是按顺序在多个 `ActionSwapItem` 状态之间循环切换的胶囊按钮，例如“关注 ↔ 已关注”、“发送邀请 → 发送中 → 已发送”或“加入资料库 ↔ 已加入”，到达末尾后自动回绕。点击时控件留在原位，借助 `ArcSpringWidth`、`TextMorph`、`ArcBlurSwap` 与 `ArcStrokeDraw` 同步过渡宽度、色调、图标和文字，让用户明确感知到是同一个操作进入了新状态，而不是被另一个按钮替换。

- **关注用户、频道或话题**：“Follow”平滑切换为 `Quiet` 边框外观的“Following”，再次点击即可取消，在请求发出期间稳住视觉占位。
- **发送邀请或测试请求**：“发送邀请”在 `OnActionAsync` 运行期间显示 `PendingLabel`（“发送中...”），完成后落入 `Success` 态的“已发送”并绘制对勾，随后通过 `HoldForMs`（如 `2000` ms）自动回到“发送邀请”，方便连续邀请下一位成员。
- **无等待文案的折叠加载**：如果目标状态省略了 `PendingLabel`，异步任务运行期间整颗胶囊会自动折叠为圆形 `ArcSpinner`（至少保持 `450` ms），完成后再舒展为新状态。
- **可恢复的失败提示**：当 `OnActionAsync` 抛出异常时，胶囊播放轻微抖动并显示 `FailureLabel`（默认 `"Try again"`）`1800` ms，然后回到切换前的状态而不提交变更。

## 何时不用

- **以成功对勾收尾的单次保存或发布**：请使用 [操作按钮](/arc/action-button)，它专为单次异步提交与自动复位设计。
- **标签与色调从不变化的普通操作**：请使用 [按钮](/arc/button)。
- **切换应用的浅色/深色外观**：请使用 [主题切换](/arc/theme-switcher)。
- **需要事先二次确认的破坏性操作**：请使用 [确认变形](/arc/confirm-morph)，它在执行前于原位提出确认问题。
- **每行都有按钮的密集数据表格**：`TextMorph` 会为每个字符做动画，若一屏内有数十行按钮，请使用紧凑的 [按钮](/arc/button)。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册 Arc 主题令牌与控件：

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

<ActionSwap States="@_followStates"
            DefaultValue="follow"
            Size="ControlSize.Medium"
            OnActionAsync="HandleFollowAsync" />

@code {
    readonly ActionSwapItem[] _followStates =
    [
        new("follow", "关注", ArcIcons.UserPlus, ActionSwapTone.Neutral, PendingLabel: "处理中..."),
        new("following", "已关注", ArcIcons.Check, ActionSwapTone.Quiet, PendingLabel: "取消中..."),
    ];

    Task HandleFollowAsync(ActionSwapItem next, ActionSwapItem current) => Task.Delay(500);
}
```

### 命令式 C# 用法

```csharp
var sendSwap = new ActionSwap
{
    Size = ControlSize.Medium,
    FailureLabel = "重试",
    States =
    [
        new ActionSwapItem("idle", "发送邀请", ArcIcons.Send, ActionSwapTone.Accent),
        new ActionSwapItem("sent", "已发送", ArcIcons.Check, ActionSwapTone.Success, PendingLabel: "发送中...", HoldForMs: 2000),
    ],
    OnActionAsync = async (next, current) => await inviteService.SendAsync(),
    ValueChanged = (id, item) => statusText = item.Label,
};
```

## 结构与状态

### 结构组成

1. **胶囊外壳**：底层渲染为 `rounded-pill` 的 Arc [按钮](/arc/button)，填充色、边框与文字色由当前 `ActionSwapTone` 决定。
2. **图标槽（`ArcBlurSwap`）**：`Working` 阶段显示 `ArcSpinner`，`Failed` 阶段显示 `ArcIcons.CircleAlert`，`Success` 色调（当 `Icon` 为 `null` 或 `ArcIcons.Check` 时）显示自绘 `ArcStrokeDraw` 对勾，否则显示当前 `ActionSwapItem.Icon`。
3. **变形标签（`TextMorph`）**：使用 `TextMorphMatching.PrefixSuffix` 对齐前后文字并做字符级过渡；当无 `PendingLabel` 且折叠为圆形加载器时隐藏文字。
4. **宽度弹簧（`ArcSpringWidth`）**：使用 `ArcSpring.Morph` 平滑过渡不同状态以及折叠加载环之间的宽度。

### 状态、色调与尺寸

- **`ActionSwapItem` 字段**：包含 `Id`、`Label`、可选 `Icon`、`Tone`（`ActionSwapTone`）、可选 `PendingLabel`（省略时异步阶段折叠为圆形加载器）以及 `HoldForMs`（停留指定毫秒后自动推进到下一状态）。
- **`ActionSwapTone`**：`Neutral`（前景色填充）、`Accent`（强调色填充）、`Success`（成功浅底配自绘对勾）、`Warning`（警告浅底）与 `Quiet`（带边框浅色表面，适合“已关注”等已激活状态）。
- **`ControlSize`**：`Small`、`Medium`（默认）与 `Large`；折叠为纯加载环时，胶囊宽度会收拢为对应高度的正圆（`--arc-control-sm` / `--arc-control-md` / `--arc-control-lg`）。
- **受控与非受控**：传入 `Value` + `ValueChanged` 可由外部掌控状态，或通过 `DefaultValue` 让控件自行轮换。`States` 少于两项时点击不触发切换。

### 组合与通用属性

`Class` 将额外的 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-lg`、`--arc-control-md`、`--arc-control-sm`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **可中断变形**：`ArcSpringWidth`（`ArcSpring.Morph`）、`TextMorph`、`ArcBlurSwap`（`ArcSwapMode.Pop`）与 `ArcStrokeDraw`（`ArcSpring.Snappy`）在每次阶段切换时协同运行。
- **最短工作展示时长**：当 `OnActionAsync` 返回非空 `Task` 时，`Working` 阶段至少保持 `450` ms，避免快速响应造成视觉闪烁。
- **失败反馈**：若 `OnActionAsync` 抛出异常，胶囊触发 `animate-arc-limit-shake` 并显示 `FailureLabel` 共 `1800` ms，随后回到操作前的状态。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放完整弹簧与过渡动效，**Reduced** 退化为短时交叉淡化并取消位移，**Off** 立即跳转至目标状态。

## 无障碍与键盘

- 基于 Arc [按钮](/arc/button)（`type="button"`），支持键盘聚焦、`Enter` / `Space` 激活以及标准 `focus-visible` 焦点环。
- 自动将当前显示文案（或状态 `Label`）设为 `aria-label`；在 `Working` 阶段设置 `aria-busy="true"` 与 `aria-disabled="true"`，同时保持键盘焦点停留在控件上。
- 提供 `data-action-swap`、`data-state-id`、`data-phase`（`idle`、`working`、`failed`）、`data-tone` 与 `data-folded` 属性以便状态检查与样式定制。

## API 参考

`ActionSwap` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultValue` | `string?` | `null` | 非受控模式下初始激活状态的 `Id`（默认取 `States` 首项）。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘交互并降低视觉对比度。 |
| `FailureLabel` | `string` | `"Try again"` | `OnActionAsync` 抛出异常时以危险样式展示 `1800` ms 的提示文案。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 控件高度与间距预设（`Small`、`Medium`、`Large`）。 |
| `States` | `IReadOnlyList<ActionSwapItem>` | `[]` | 按顺序循环切换的状态列表（至少需要 2 项才可切换）。 |
| `Value` | `string?` | `null` | 受控模式下当前激活状态的 `Id`。 |
| `OnActionAsync` | `Func<ActionSwapItem, ActionSwapItem, Task?>?` | `null` | 可选异步处理函数，接收 `(nextItem, currentItem)`；返回 `Task` 时展示至少 `450` ms 的工作阶段。 |
| `ValueChanged` | `Action<string, ActionSwapItem>?` | `null` | 新状态提交后触发，传入更新后的 `Id` 与 `ActionSwapItem`。 |
| `Class` | `string?` | `null` | 合并到胶囊根元素的额外 Tailwind/Arc 工具类。 |
| `Ref` | `Ref<Element>?` | `null` | 获取底层已挂载根元素的引用。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 配套类型

### `ActionSwapItem`（记录类型）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 与 `Value` 和 `DefaultValue` 对应的稳定状态标识。 |
| `Label` | `string` | `—` | 当前状态显示的文字及无障碍标签。 |
| `Icon` | `SvgDocument?` | `null` | 可选前置图标，按 `Size` 渲染为 14–18 px。 |
| `Tone` | `ActionSwapTone` | `ActionSwapTone.Neutral` | 当前状态使用的表面与文字色调。 |
| `PendingLabel` | `string?` | `null` | 进入该状态前异步阶段显示的文字；省略时胶囊折叠为圆形加载圈。 |
| `HoldForMs` | `int` | `0` | 停留该状态后自动推进至下一状态的毫秒数（`0` 表示不自动推进）。 |

### `ActionSwapTone`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Neutral` | `0` | 前景色填充搭配背景色文字（默认主胶囊样式）。 |
| `Accent` | `1` | 强调色填充搭配强调前景色文字。 |
| `Success` | `2` | 成功浅底配色搭配成功色文字与自绘 `ArcStrokeDraw` 对勾。 |
| `Warning` | `3` | 警告浅底配色搭配警告色文字。 |
| `Quiet` | `4` | 带边框的柔和表面，适合“已关注”等已激活状态。 |

### `ActionSwapPhase`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 空闲状态，等待点击或 `HoldForMs` 自动推进。 |
| `Working` | `1` | `OnActionAsync` 正在执行（至少 `450` ms），忽略点击并标记 `aria-busy`。 |
| `Failed` | `2` | `OnActionAsync` 失败，展示 `FailureLabel` 共 `1800` ms 后回到上一状态。 |

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 36 px 紧凑胶囊高度与 14 px 图标框。 |
| `Medium` | `1` | 44 px 标准胶囊高度与 16 px 图标框。 |
| `Large` | `2` | 50 px 醒目胶囊高度与 18 px 图标框。 |

## 相关组件

- [按钮](/arc/button)：支持主/次/幽灵/危险/文本五种变体、按压缩放与加载状态的通用按钮。
- [操作按钮](/arc/action-button)：在按钮自身经历空闲、加载、成功与失败状态的单次异步提交按钮。
- [确认变形](/arc/confirm-morph)：支持点击、长按与倒计时模式及撤销功能的原地确认胶囊。
- [主题切换](/arc/theme-switcher)：专用于浅色/深色外观切换并带全屏过渡效果的按钮。
- [飞入购物车](/arc/cart-fly)：将商品缩略图沿抛物线飞入购物袋并带弹簧接住反馈的加购按钮。

## 源码

- `src/AwA.Arc.Primitives/Buttons/ActionSwap.cs`
- NuGet 包：`AwAUI.Arc`
