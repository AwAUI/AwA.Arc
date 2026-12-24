---
title: "长按确认 (HoldToConfirm)"
summary: "需持续按住完成进度填充才触发的破坏性操作按钮，提前松开将平滑回弹取消。"
---

<Demo name="Default" />

## 何时使用

`HoldToConfirm` 是一个要求用户持续按住 `HoldDurationMs` 毫秒后才执行 `OnConfirm` 回调的确认按钮。按住期间，一层反色进度填充会从左至右平滑扫过标签；提前松手则会以弹簧回弹归零。它适合操作后果已在屏幕上清晰展示、只需防止误触的高风险动作。

- **在设置页删除项目或工作区**：在危险操作区将 `"长按删除项目"` 放在项目名称与受影响资源数量旁，无需额外弹出确认框。
- **撤销生产 API 密钥或 Webhook 密钥**：设置较长时长（如 `1800`–`2000 ms`），避免误点击立即中断线上构建流水线。
- **取消订阅或关闭计费服务**：当续费日期和金额已显示在当前行中时，把确认手势直接留在行尾。
- **共享触控设备上的清空或重置**：防止仓库或客服平板上的无意轻触清空大批量记录。

## 何时不用

- **安全或易撤销的常规操作**（保存草稿、静音通知或切换设置）：请使用[按钮 (Button)](/arc/button)或[操作按钮 (ActionButton)](/arc/action-button)，避免让用户无意义地等待。
- **需要提前阅读影响范围或涉及多条记录的操作**（退款、套餐降级或批量删除）：请使用[对话框 (Dialog)](/arc/dialog)列明后果并提供明确取消按钮。
- **原地二次确认并带取消分支的按钮**：请使用[变形确认按钮 (ConfirmMorph)](/arc/confirm-morph)。
- **在触控列表中移除单行条目**：请使用[滑动操作 (SwipeActions)](/arc/swipe-actions)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与基础控件：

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

<HoldToConfirm Label="长按删除项目"
               ConfirmingLabel="继续按住..."
               ConfirmedLabel="已删除"
               HoldDurationMs="1000"
               Variant="ButtonVariant.Danger"
               Size="ControlSize.Medium"
               OnConfirm="DeleteProject" />
```

### C# 代码用法

```csharp
using AwA.Arc;

new HoldToConfirm
{
    Label = "长按吊销密钥",
    ConfirmingLabel = "正在确认...",
    ConfirmedLabel = "已吊销",
    HoldDurationMs = 1200,
    Variant = ButtonVariant.Danger,
    Size = ControlSize.Medium,
    Icon = ArcIcons.Trash2,
    OnConfirm = () => RevokeApiKey(),
};
```

## 示例

### 变体与禁用状态

对比 `Danger`、`Secondary` 与 `Primary` 变体的进度填充效果、更长的 `HoldDurationMs` 时长、按住/完成标签切换以及 `Disabled` 状态。

<Demo name="Variants & Disabled" />

## 结构与状态

### 结构组成

1. **基础按钮面**：基于 `Cva<ButtonVariant, ControlSize>`（支持 `Small`、`Medium`、`Large`）构建原生 `<button type="button">`，包含可选前导 `Icon` 与文案（按住时优先显示 `ConfirmingLabel`）。
2. **反色进度遮罩层**（`data-slot="arc-hold-fill"`、`aria-hidden="true"`）：叠在基础按钮上方（`ButtonVariant.Danger` 使用 `bg-danger text-white`，其余变体使用 `bg-accent text-accent-foreground`），通过合成层 `ClipRect` 从 `0` 到 `100%` 水平展开。
3. **完成态**（`data-state="confirmed"`）：切换为 `bg-success-subtle` 与 `border-success text-success`，通过 `ArcStrokeDraw` 绘制对勾路径（`M20 6 9 17l-5-5`）并以 `animate-arc-blur-swap` 展示 `ConfirmedLabel ?? "Confirmed"`，触发 `OnConfirm`，并在 `1400 ms` 后自动重置回空闲态。

### 变体、尺寸与取消条件

- **`ButtonVariant`**：`Danger`（默认，危险红描边与红色填充扫过）、`Primary`、`Secondary`、`Ghost` 与 `Text`（非危险变体使用主题强调色填充）。
- **`ControlSize`**：`Small`（`--arc-control-sm`）、`Medium`（`--arc-control-md`，默认）与 `Large`（`--arc-control-lg`）。
- **取消机制**：在达到 `HoldDurationMs`（最小限制 `100 ms`）前松开指针、指针移出按钮（`OnPointerLeave`）、焦点失焦（`OnBlur`）或松开 `Space` / `Enter` 均会立即取消并回弹。
- **`Disabled`**：禁用原生按钮、将不透明度降至 `50%`、阻止新长按并中止进行中的长按。

### 最佳实践

- `Label` 应明确写出“长按 + 动作 + 对象”（例如 `"长按删除项目"`），而不要只写 `"删除"`，让用户一眼知道需要按住。
- 把后果说明放在按钮旁的可见文字中，不要只放进悬浮提示里，确保触屏用户也能看到。
- 仅在不可逆操作上使用 `ButtonVariant.Danger`，可逆或审慎确认类操作请使用 `Secondary` 或 `Primary`。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 长按进度通过 AwAUI 的 `UIClock`（`ScheduleFrame`）逐帧推进，仅更新合成属性 `VisualProps.ClipRect`，按住过程零 DOM 重建与重排。
- 提前松开时通过 `ArcSpring.Smooth` 将 `_progress` 平滑回弹归零；完成时播放 `ArcStrokeDraw` 对勾描边与 `animate-arc-blur-swap` 文本切换。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放弹簧回弹、按压缩放（`arc-press-97`）与完成动效；**Reduced** 与 **Off** 保留用于传达进度的填充扫过，减弱或跳过按压缩放与回弹动画。

## 无障碍与键盘

- 渲染原生 `<button type="button">`，实时维护 `data-state`（`"idle"`、`"holding"`、`"confirmed"`）、`aria-valuenow`（`0..100`）与 `data-disabled`；反色填充层设置 `aria-hidden="true"`。
- 键盘长按时会自动忽略系统按键连发（`e.IsRepeat`），确保长按 `Space` 或 `Enter` 连续推进而非反复重置。
- 建议通过 `Rest` 传入 `aria-label` 或 `aria-describedby`，将按钮与旁边的后果说明关联起来。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 移入或移出按钮焦点（失焦会取消正在进行的长按） |
| 长按 `Space` / `Enter` | 在 `HoldDurationMs` 内持续推进进度条，到达 `100%` 时触发 `OnConfirm` |
| 提前松开 `Space` / `Enter` | 取消操作并将进度平滑回退至 `0` |

## API 参考

`HoldToConfirm` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ConfirmedLabel` | `string?` | `null` | 长按完成后与对勾图标一同显示的文案（为空时回退至 `"Confirmed"`）。 |
| `ConfirmingLabel` | `string?` | `null` | 按住过程中显示的可选文案（为空时继续显示 `Label`）。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘长按交互，并将对比度降至 `50%`。 |
| `HoldDurationMs` | `int` | `900` | 需要持续按住的毫秒数（最小限制为 `100`）。 |
| `Icon` | `SvgDocument?` | `null` | 可选的前导 SVG 图标。 |
| `Label` | `string` | `"Hold to confirm"` | 空闲状态下显示的操作说明文案。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 控件高度、内边距与字号规格（`Small`、`Medium`、`Large`）。 |
| `Variant` | `ButtonVariant` | `ButtonVariant.Danger` | 决定按钮外观与进度填充色调的样式变体。 |
| `OnConfirm` | `Action?` | `null` | 持续按住进度达到 `100%` 时触发一次的回调。 |
| `Class` | `string?` | `null` | 合并到按钮根元素的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至 `<button>` 元素的未匹配属性字典。 |

## 配套类型

### `ButtonVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Primary` | `0` | 高对比主按钮样式，使用主题强调色填充扫过。 |
| `Secondary` | `1` | 带边框的次级表面按钮样式，使用主题强调色填充扫过。 |
| `Ghost` | `2` | 透明背景带边框按钮，悬停显现浅灰底色并以强调色填充扫过。 |
| `Danger` | `3` | 破坏性危险样式（红色文字与边框），使用实心危险红填充扫过（默认）。 |
| `Text` | `4` | 轻量文本感样式，使用主题强调色填充扫过。 |

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸（`--arc-control-sm`），搭配 `13 px` 文字与 `14 px` 图标。 |
| `Medium` | `1` | 标准尺寸（`--arc-control-md`），搭配 `14 px` 文字与 `16 px` 图标。 |
| `Large` | `2` | 宽松尺寸（`--arc-control-lg`），搭配 `15 px` 文字与 `20 px` 图标。 |

## 相关组件

- [按钮](/arc/button)：适用于安全或可逆操作的标准单次点击按钮。
- [变形确认按钮](/arc/confirm-morph)：支持原位二次确认与取消路径的内联按钮。
- [表情回应](/arc/reactions)：点击切换高亮状态并伴随弹簧冲击动画的计数胶囊栏。
- [滑动操作](/arc/swipe-actions)：带前导与尾随上下文操作托盘的协同滑动列表行。
- [卡片堆叠](/arc/card-stack)：带跳过/保留印章、撤销历史与重置动画的卡片堆。

## 源码

- `src/AwA.Arc.Primitives/Gestures/HoldToConfirm.cs`
- NuGet 包：`AwAUI.Arc`
