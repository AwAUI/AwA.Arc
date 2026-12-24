---
title: "剧透星尘"
summary: "以闪烁漂浮粒子星尘遮盖文本或媒体的剧透遮罩：指针划过会拨开微粒，轻点即可从触点释放冲击波吹散星尘并揭晓内容。"
---

<Demo name="SpoilerDust" />

## 何时使用

`SpoilerDust` 将任意行内短语、段落、图片或卡片包裹在数百颗细腻漂浮且微光闪烁的尘粒之下。鼠标或手写笔划过时，附近尘粒如细沙般向两侧让开并回弹；点击或轻触后，一道径向冲击波从触点向外扩散，将星尘吹散至边界之外并显露隐藏内容，再次轻点则会落回新的星尘。内容在隐藏与显露两种状态下占用完全一致的布局尺寸，绝不会造成周围文字或卡片跳动。

- **聊天消息、社区与书影音评论**：遮盖剧情剧透、谜底或包袱，等待读者主动点开。
- **防窥屏敏感片段**：在用户轻点前遮挡门禁密码、一次性令牌、邀请链接或账号尾号。
- **图片与卡片媒体遮罩（`SpoilerDustMode.Media`）**：结合静态模糊、半透明磨砂面纱、高光星尘与可选 `Hint` 提示胶囊遮蔽视觉媒体。

## 何时不用

- **真正的权限控制或数据鉴权**：`SpoilerDust` 仅提供视觉遮挡，切勿把无权查看的机密数据下发给客户端。
- **需要收起并释放页面高度的折叠区块**：请使用 [Accordion](/arc/accordion)。
- **供用户输入口令的密码输入框**：请使用 [Password field](/arc/password-field)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Motion 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special
@using AwAUI.UI

<SpoilerDust Label="door code" Mode="SpoilerDustMode.Text">
    <Text>4829#</Text>
</SpoilerDust>

<SpoilerDust Mode="SpoilerDustMode.Media"
             Label="episode still"
             Hint="Tap to reveal"
             BlurRadius="12">
    <Div Class="flex h-40 w-72 items-center justify-center rounded-panel bg-surface-raised">
        <Text>Finale preview</Text>
    </Div>
</SpoilerDust>
```

### C# 示例

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var spoiler = new SpoilerDust
{
    Label = "door code",
    Mode = SpoilerDustMode.Inline,
    IsToggleable = false,
    Child = new Text("4829#") { Class = "font-mono font-semibold" },
    OnRevealedStateChanged = args =>
    {
        log.Add($"Revealed={args.IsRevealed}, Origin={args.Origin}");
    },
};
```

### 模式、粒子调校与可交互子内容

- **`SpoilerDustMode` 模式**：`Text`（默认）以淡色星尘遮蔽文字并在揭开时径向去模糊；`Media` 为图片和卡片叠加静态模糊、磨砂面纱并从触点打开柔边圆形视口；`Inline` 适合嵌入正文的行内片段；`Card` 提供带内边距的块级卡片容器。
- **粒子调校**：`Density`（`0.25..2.0`，默认 `1.0`）按面积缩放粒子数量（`24..1,400` 颗，亦可通过 `ParticleCount` 显式指定）。`Speed`（`>= 0`）与 `IsPaused` / `AutoPlay` 控制待机漂移，同时保留显隐冲击波与指针拨动。`ParticleColor`、`ParticleSparkleColor`、`ParticleDepthColor` 和 `MaskTint` 可覆盖颜色。
- **可交互内部控件**：当揭开后的内容包含链接、复制按钮或可选中文字时，请设置 `IsToggleable = false` 防止再次点击时误重新遮盖（仍可通过代码调用 `Hide()`）；借助 `ControllerRef` 获取实例以命令式调用 `Reveal(origin)`、`Hide(origin)` 与 `Toggle(origin)`。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **零分配粒子场**：尘粒存储在预分配数组中并在 `DrawingSurface` 上绘制，动画过程零 DOM 重建；当内容已显露、暂停且无拨动或脱离可视区时，帧循环自动休眠。
- **指针拨动与径向冲击波**：鼠标与手写笔移动会带速度耦合地拨开邻近尘粒并弹簧回位；触摸滑动直接透传以便正常滚动外层页面，而 `8px` 容差内的轻点将触发径向冲击波。
- **动效等级**：遵循 `ArcThemeManager.MotionLevel`。**Full** 启用待机漂移、指针拨散与冲击波动画；**Reduced** 与 **Off** 保持尘粒静止并立即切换显隐状态。

## 无障碍与键盘

- 组件暴露 `role="button"` 与 `aria-pressed`，隐藏期间 `aria-label` 为 `"Reveal <Label>"`（切勿在 `Label` 中写入被隐藏的秘密文本本身）。
- 隐藏状态下内部节点被屏蔽点击与读屏穿透，星尘绘制层标记为 `aria-hidden`；状态切换通过 `aria-live="polite"` 区域播报，可选 `Hint` 映射为 `aria-description`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 聚焦剧透遮罩容器（显露后可继续 Tab 进入内部可交互子元素）。 |
| `Enter` / `Space` | 从中心释放波纹揭开内容；当 `IsToggleable` 为 `true` 时再次按键重新遮盖。 |

## API 参考

`SpoilerDust` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | 待机漂移开关（设为 `false` 等价于 `IsPaused`）。 |
| `BlurRadius` | `double` | `10` | `Media` 模式下的静态模糊半径及 `Text` 显露时的去模糊峰值半径（像素）。 |
| `CornerRadius` | `double?` | `null` | 圆角半径覆盖（`Text`/`Inline` 默认 `6px`，`Media`/`Card` 默认采用 `RadiusControl`）。 |
| `Density` | `double` | `1` | 粒子密度倍率（有效范围 `0.25..2.0`）。 |
| `Hint` | `string?` | `null` | 隐藏态下叠加在星尘上的可选磨砂提示胶囊文本（如 `"Tap to reveal"`）。 |
| `IsPaused` | `bool` | `false` | 冻结待机漂移与闪烁，但不影响显隐冲击波和鼠标/手写笔拨动。 |
| `IsRevealed` | `bool?` | `null` | 受控显露状态（为 `null` 时由组件内部自管理切换）。 |
| `IsToggleable` | `bool` | `true` | 已显露后再次点击或按 `Enter`/`Space` 是否重新遮盖。 |
| `Label` | `string` | `"spoiler"` | 隐藏内容的简短描述，用于生成 `"Reveal <Label>"` 与状态播报。 |
| `MaskTint` | `Color?` | `null` | 文本模式底色或媒体模式磨砂面纱的颜色覆盖。 |
| `Mode` | `SpoilerDustMode` | `SpoilerDustMode.Text` | 遮挡模式（`Text`、`Media`、`Inline` 或 `Card`）。 |
| `ParticleColor` | `Color?` | `null` | 尘粒基础颜色覆盖。 |
| `ParticleCount` | `int` | `0` | 显式粒子总数覆盖（`0` 表示按面积自动计算 `24..1,400` 颗）。 |
| `ParticleDepthColor` | `Color?` | `null` | 背景景深尘粒的色调覆盖。 |
| `ParticleSparkleColor` | `Color?` | `null` | 高光闪烁尘粒的色调覆盖。 |
| `Speed` | `double` | `1` | 待机漂移与闪烁速度倍率（`0` 冻结待机运动）。 |
| `Text` | `string` | `"The secret vault combination..."` | 未传入 `Children`、`Child` 或 `Content` 时展示的默认示例文本。 |
| `Child` | `Node?` | `null` | `Children` 为空时被星尘遮盖的单个子节点。 |
| `Content` | `Node?` | `null` | `Child` 属性的别名。 |
| `ControllerRef` | `Action<SpoilerDust>?` | `null` | 回传当前 `SpoilerDust` 实例以便调用 `Reveal`/`Hide`/`Toggle`。 |
| `OnRevealedChanged` | `Action<bool>?` | `null` | 显隐状态发生变化时触发。 |
| `OnRevealedStateChanged` | `Action<SpoilerDustRevealedChangedArgs>?` | `null` | 显隐状态变化时触发，并附带局部波纹原点 `Origin`。 |
| `Children` | `NodeList?` | `null` | 被星尘遮盖的任意子节点列表。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配特性字典。 |
| `Style` | `string?` | `null` | 附加到根元素的可选内联 CSS 样式。 |
| `EffectiveIsRevealed` | `bool` | `false` | 只读属性，当前实际生效的显露状态。 |
| `GrainCount` | `int` | `0` | 只读属性，当前尺寸下实际模拟的尘粒总数。 |
| `Phase` | `SpoilerDustPhase` | `Concealed` | 只读属性，当前粒子模拟阶段。 |

公开方法：`Reveal(Point? origin = null)`、`Hide(Point? origin = null)`、`Toggle(Point? origin = null)`。

## 配套类型

### `SpoilerDustMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Text` | `0` | 以淡色背景与漂浮尘粒遮盖文本，揭开时径向淡入并去模糊。 |
| `Media` | `1` | 以静态模糊、半透明磨砂面纱与高光尘粒遮盖图片或卡片，从触点打开圆形视口。 |
| `Inline` | `2` | 不带块级内边距的行内文本剧透模式。 |
| `Card` | `3` | 带卡片内边距的块级剧透容器模式。 |

### `SpoilerDustPhase`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Concealed` | `0` | 内容被漂浮闪烁的星尘遮盖中。 |
| `Revealing` | `1` | 径向冲击波正在向外吹散尘粒并显露内容。 |
| `Revealed` | `2` | 内容已完全显露，粒子循环处于休眠状态。 |
| `Hiding` | `3` | 新的星尘正从触点回落并重新覆盖内容。 |

### `SpoilerDustRevealedChangedArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsRevealed` | `bool` | `—` | 当前是否处于显露状态（`true` 为已揭开，`false` 为已遮盖）。 |
| `Origin` | `Point?` | `—` | 显隐波纹扩散的局部控件坐标原点；键盘或代码无参触发时为 `null`（从中心扩散）。 |

## 相关组件

- [Sand text](/arc/sand-text)：由可交互散落沙粒构成的展示型标题。
- [Sticker peel](/arc/sticker-peel)：支持翘角撕揭与纸质背衬的模切贴纸墙。
- [Accordion](/arc/accordion)：需要收起内容并释放垂直空间的手风琴面板。
- [Password field](/arc/password-field)：供用户输入口令与密钥的掩码输入框。
- [Ticket tear](/arc/ticket-tear)：沿齿孔撕开票根完成核销的拟物门票。

## 源码

- `src/AwA.Arc.Special.Motion/Playful/SpoilerDust.cs`
- NuGet 包：`AwAUI.Arc.Special`
