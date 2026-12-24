---
title: "操作按钮"
summary: "在按钮本身展示执行进度的提交按钮：任务运行时显示加载文字与旋转指示器，完成后绘制对勾确认，并在短暂展示后自动复位。"
---

<Demo name="Default" />

## 何时使用

`ActionButton` 用于单次异步提交操作（如保存、发布或部署）。它把执行过程直接呈现在按钮自身：触发后，标签通过逐字符变形（`TextMorph`）切换为 `LoadingLabel` 并出现旋转加载图标；`OnActionAsync` 完成后切换为 `SuccessLabel` 与自绘对勾（`ArcStrokeDraw`），若任务抛出异常则切换为带错误抖动的 `ErrorLabel` 与警告图标；展示 `FeedbackDurationMs` 毫秒后自动回到 `Idle`。它适合放在表单底部、文档页头或设置卡片中，让用户在点击的位置直接看到结果，无需额外弹出提示。

- **发布版本或文章**：页头中的“Deploy release”或“发布文章”按钮在请求期间显示“Deploying...”/“发布中”，服务端确认后变为“Deployed”/“已发布”，用户无需离开当前页面即可确认操作生效。
- **保存工作区设置**：配置卡片底部的“保存设置”按钮在持久化成功后原地显示“已保存”，2.4 秒后自动回到空闲标签，方便继续下一次修改。
- **发送邀请或测试 Webhook**：“发送邀请”依次经历“发送中”与“已发送”；若调用失败则切为 `Error` 危险外观并提示错误文案，方便用户立刻重试。
- **行内异步提交**：在工具栏或面板标题栏中使用紧凑的 `Small` 尺寸触发同步或校验任务，借助 `ArcSpringWidth` 平滑过渡宽度，不打断周围布局。

## 何时不用

- **只需加载旋转而不显示结果文字的普通提交**：请使用 [按钮](/arc/button) 并设置 `IsLoading="true"`，它会在等待期间保留原标签和固定宽度。
- **需要在持久状态之间循环切换的控件（如“关注 / 已关注”）**：请使用 [状态切换按钮](/arc/action-swap)，它支持多状态持久化与自动推进的 `HoldForMs`。
- **需要原地二次确认或长按防误触的破坏性操作**：请使用 [确认变形](/arc/confirm-morph) 在原位询问确认，或使用 [长按确认](/arc/hold-to-confirm) 防止误点击。
- **同一主操作旁还有相近备选项**：请使用 [分割按钮](/arc/split-button)（例如“合并拉取请求”搭配下拉菜单中的压缩合并、变基合并等选项）。
- **复制文本到剪贴板**：请使用 [复制按钮](/arc/copy-button)，它内置剪贴板写入与行内勾选确认。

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

<ActionButton Label="发布版本"
              LoadingLabel="发布中..."
              SuccessLabel="已发布"
              ErrorLabel="发布失败"
              Icon="ArcIcons.Send"
              Variant="ButtonVariant.Primary"
              Size="ControlSize.Medium"
              OnActionAsync="() => DeployAsync()" />
```

### 命令式 C# 用法

```csharp
var deployButton = new ActionButton
{
    Label = "发布版本",
    LoadingLabel = "发布中...",
    SuccessLabel = "已发布",
    ErrorLabel = "发布失败",
    Icon = ArcIcons.Send,
    Variant = ButtonVariant.Primary,
    Size = ControlSize.Medium,
    FeedbackDurationMs = 2400,
    OnActionAsync = () => releaseService.DeployAsync(),
};
```

## 示例

### 标签与尺寸

在 `Small`、`Medium` 与 `Large` 三种高度下自定义等待、成功与失败标签。

<Demo name="Labels & Sizes" />

### 禁用状态

设置 `Disabled="true"` 后会阻止指针与键盘激活并降低对比度，同时保持原有几何尺寸。

<Demo name="Disabled" />

## 结构与状态

### 结构组成

1. **按钮外壳**：底层组合 Arc [按钮](/arc/button)，继承 `Variant`（`Primary`、`Secondary`、`Ghost`、`Danger`、`Text`）、`Size`（`Small`、`Medium`、`Large`）、焦点环与按压弹性缩放（`Loading` 期间禁用按压缩放）。
2. **宽度弹簧（`ArcSpringWidth`）**：使用 `ArcSpring.Morph` 在空闲、等待、成功和错误文本之间平滑过渡按钮宽度。
3. **图标槽（`ArcBlurSwap`）**：空闲时显示 `Icon`（若未设置则显示尾部的 `ArcIcons.ArrowRight` 右箭头），`Loading` 时显示 `ArcSpinner`，`Success` 时显示自绘 `ArcStrokeDraw` 对勾，`Error` 时显示 `ArcIcons.CircleAlert`。
4. **字符变形标签（`TextMorph`）**：在 `Label`、`LoadingLabel`、`SuccessLabel` 与 `ErrorLabel` 之间按前缀/后缀匹配做平滑过渡。

### 生命周期与状态

| 状态 | 视觉表现 | 点击行为 |
| --- | --- | --- |
| `Idle` | 以所选 `Variant` 显示 `Label` 与 `Icon`（或尾部右箭头）。 | 调用 `OnActionAsync`（进入 `Loading`）或同步回调 `OnAction`。 |
| `Loading` | 显示 `LoadingLabel`（缺省回退到 `Label`）与 `ArcSpinner`；设置 `aria-busy="true"`、`aria-disabled="true"` 与 `cursor-progress`。 | 忽略重复点击，且不触发按压缩放。 |
| `Success` | 显示 `SuccessLabel` 并自绘 `ArcStrokeDraw` 对勾。 | 在非受控且 `FeedbackDurationMs > 0` 时自动于到期后复位为 `Idle`；再次点击可直接开始新一轮执行。 |
| `Error` | 自动将有效变体切换为 `ButtonVariant.Danger`，显示 `ErrorLabel` 与 `CircleAlert`，并播放水平抖动动画。 | 在 `FeedbackDurationMs` 后复位为 `Idle`，或允许用户直接点击重试。 |

### 受控与非受控模式

传入 `State` 并配合 `StateChanged` 即可由外部状态机完全控制生命周期；若使用默认非受控模式（`DefaultState` 默认为 `ActionButtonState.Idle`），组件会在 `OnActionAsync` 完成后按 `FeedbackDurationMs`（默认 `2400` 毫秒）自动复位。若希望结果状态持续保留直到外部显式重置，可将 `FeedbackDurationMs` 设为 `0`。

### 组合与通用属性

所有 AwA.Arc 控件均支持 AwAUI 通用组合接口：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配的 HTML/ARIA 属性，`Ref` 暴露挂载后的 `Element`，`Children` 在省略 `Label` 时作为后备内容渲染。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **文字与宽度变形**：`TextMorph` 使用 `TextMorphMatching.PrefixSuffix`，让不变的前后缀字符平滑滑动、变化的字符原地模糊淡入，外层 `ArcSpringWidth` 使用 `ArcSpring.Morph` 跟进宽度。
- **方向性图标切换**：当未传入 `Icon` 时，离开 `Idle` 会以 `ArcSwapMode.ArrowOut` 滑出右箭头，回到 `Idle` 时以 `ArcSwapMode.ArrowIn` 滑入；自定义图标与结果图标则使用 `ArcSwapMode.Pop`。
- **完成对勾与错误抖动**：`Success` 状态通过 `ArcStrokeDraw`（`ArcSpring.Snappy`）绘制对勾路径，`Error` 状态触发 `animate-arc-limit-shake`。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放完整弹簧与描边动画，**Reduced** 退化为短时交叉淡化并移除位移，**Off** 立即切换至目标状态。

## 无障碍与键盘

- 基于 Arc [按钮](/arc/button)（`type="button"`）构建，完整支持 `Tab` 聚焦、键盘焦点环（`focus-visible:ring-2`）以及 `Enter` / `Space` 激活。
- 异步执行期间向辅助技术暴露 `aria-busy="true"`、`aria-disabled="true"` 与 `data-action-state`（`idle` / `loading` / `success` / `error`），同时将键盘焦点保留在按钮上不丢失。
- 当省略 `Label`、仅在 `Children` 中传入图标时，请务必通过 `Rest` 提供清晰的 `aria-label`。
- 当进入 `Error` 状态时，建议在按钮旁展示可被屏幕阅读器读取的错误说明文本，帮助用户了解失败原因。

## API 参考

`ActionButton` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultState` | `ActionButtonState` | `ActionButtonState.Idle` | 非受控模式下使用的初始状态。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘交互并应用禁用态视觉样式。 |
| `ErrorLabel` | `string?` | `null` | `OnAction` 或 `OnActionAsync` 抛出异常时与警告图标一同显示的文字。 |
| `FeedbackDurationMs` | `int` | `2400` | `Success` 或 `Error` 状态在自动复位回 `Idle` 前的保持毫秒数（`<= 0` 表示不自动复位）。 |
| `Icon` | `SvgDocument?` | `null` | 可选的前置图标；未设置时在 `Idle` 状态显示尾部右箭头 `ArcIcons.ArrowRight`。 |
| `Label` | `string?` | `null` | 空闲态默认文字，以及未设置特定状态标签时的回退文字。 |
| `LoadingLabel` | `string?` | `null` | `OnActionAsync` 执行期间与 `ArcSpinner` 一同显示的文字。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 控件高度与内边距规格（`Small`、`Medium`、`Large`）。 |
| `State` | `ActionButtonState?` | `null` | 受控状态值，需配合 `StateChanged` 使用。 |
| `SuccessLabel` | `string?` | `null` | 任务完成后与自绘对勾一同显示的成功文字。 |
| `Variant` | `ButtonVariant` | `ButtonVariant.Primary` | 按钮的视觉层级（处于 `Error` 状态时会自动切换为 `Danger`）。 |
| `OnAction` | `Action?` | `null` | 未提供 `OnActionAsync` 时点击触发的同步回调；执行后立即进入 `Success` 或 `Error`。 |
| `OnActionAsync` | `Func<Task>?` | `null` | 异步任务回调，自动驱动 `Idle` → `Loading` → `Success` / `Error` 状态流转。 |
| `StateChanged` | `Action<ActionButtonState>?` | `null` | 按钮状态发生变化时触发的回调。 |
| `Children` | `NodeList?` | `null` | 当 `Label` 及各状态标签为空时渲染的后备子内容。 |
| `Class` | `string?` | `null` | 合并到按钮根元素的额外 Tailwind/Arc 工具类。 |
| `Ref` | `Ref<Element>?` | `null` | 获取底层已挂载根元素的引用。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 配套类型

### `ActionButtonState`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 空闲态，显示 `Label` 并等待激活。 |
| `Loading` | `1` | 异步执行中，显示 `LoadingLabel` 与 `ArcSpinner` 并阻止重复触发。 |
| `Success` | `2` | 执行成功，显示 `SuccessLabel` 与自绘对勾并在计时后复位。 |
| `Error` | `3` | 执行抛出异常，切换为 `Danger` 外观并显示 `ErrorLabel` 与警告图标。 |

### `ButtonVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Primary` | `0` | 高对比度前景色填充，用于当前界面的主操作。 |
| `Secondary` | `1` | 带边框的表面样式，用于主操作旁的次要操作。 |
| `Ghost` | `2` | 透明背景、悬停浅底色，用于工具栏等低强调操作。 |
| `Danger` | `3` | 危险色文字与悬停边框，用于破坏性或错误提示操作。 |
| `Text` | `4` | 无背景、无边框、无内边距的纯文本/图标触发器。 |

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 36 px 紧凑高度，适合工具栏与密集表格。 |
| `Medium` | `1` | 44 px 标准高度，适合表单、对话框与卡片。 |
| `Large` | `2` | 50 px 醒目高度，适合登录页或核心引导区域。 |

## 相关组件

- [按钮](/arc/button)：支持主/次/幽灵/危险/文本五种变体、按压弹簧缩放与保宽 `IsLoading` 的基础按钮。
- [状态切换按钮](/arc/action-swap)：多状态变形胶囊（关注 / 已关注、发送 / 已发送），支持弹簧宽度、逐字变形与异步折叠加载环。
- [确认变形](/arc/confirm-morph)：支持点击、长按与倒计时模式及撤销功能的原地破坏性确认胶囊。
- [长按确认](/arc/hold-to-confirm)：用于不可逆破坏性操作的按住确认手势控件。
- [复制按钮](/arc/copy-button)：点击复制文本到剪贴板，并在原地变形为勾选确认。
- [分割按钮](/arc/split-button)：主操作搭配下拉菜单，收纳相近的备选命令。

## 源码

- `src/AwA.Arc.Primitives/Buttons/ActionButton.cs`
- NuGet 包：`AwAUI.Arc`
