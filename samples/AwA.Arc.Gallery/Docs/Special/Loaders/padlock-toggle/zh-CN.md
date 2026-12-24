---
title: "挂锁开关"
summary: "拉丝钢质感实体挂锁隐私开关：下压锁梁或轻点即可咔哒落锁、以强调色点亮锁孔，并将底部状态文案从 Public 滚动切换为 Private。"
---

<Demo name="PadlockToggle" />

## 何时使用

`PadlockToggle` 将重要的隐私或可见性切换打造为可点击、轻触、键盘操控或直接垂直拖拽锁梁的 3D 拉丝钢挂锁开关。上锁时，敞开的锁梁先旋回锁孔上方对齐，随后锁舌咬合并猛然拉入锁体底座——带动钢块下沉压缩回弹、以主题强调色点亮凹陷锁孔（中性黑白主题下自动回退至明澈蓝宝石色）、扩散冲击波光环并在金属拉丝表面扫过斜向反光，同时将下方文案从 `UnlockedLabel`（`"Public"`）滚动切换为 `LockedLabel`（`"Private"`）。解锁时锁梁顶向套环弹开并绕长臂旋开 148°。

- **分享与可见性设置弹窗**：在 Public 与 Private 之间切换将改变文档、看板或仓库的访问范围。
- **安全、加密与保险库控制面板**：由单个醒目的开关承载核心状态，赋予明确的物理确认分量。
- **隐私策略引导环节**：以克制而富有触感的方式展示默认访问控制。

## 何时不用

- **密集的布尔偏好设置列表**：请使用 [开关](/arc/switch) 保持行高紧凑、便于扫读。
- **不可逆或高风险破坏性确认**：需要按住或两步护盖防护时，请使用 [待发开关](/arc/arming-switch)、[按住确认](/arc/hold-to-confirm) 或 [滑动确认](/arc/slide-to-confirm)。
- **三种及以上的可见性级别**（如私有、团队与公开）：请使用 [单选卡片](/arc/radio-cards) 或 [分段控制器](/arc/segmented-control)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与特殊动效控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

支持通过 `DefaultLocked`（默认 `false`）非受控使用，或通过 `IsLocked`（`true` = 锁定/Private，`false` = 解锁/Public）受控绑定；订阅 `OnLockedChanged`（或 `OnValueChanged`）持久化状态，并通过 `OnSnapped` 捕获物理撞击帧以同步音效或触觉反馈。

### 声明式 `.awaui`

```xml
@using AwA.Arc.Special

<PadlockToggle IsLocked="@_isPrivate"
               LockedLabel="Private"
               UnlockedLabel="Public"
               LockedDescription="Only invited teammates can view"
               UnlockedDescription="Anyone with the link can view"
               OnLockedChanged="@(locked => _isPrivate = locked)" />
```

### 编程式 C#

```csharp
using AwA.Arc.Special;

var visibilityLock = new PadlockToggle
{
    DefaultLocked = false,
    LockedLabel = "Private",
    UnlockedLabel = "Public",
    LockedDescription = "Only invited teammates can view",
    UnlockedDescription = "Anyone with the link can view",
    OnLockedChanged = locked => document.IsPrivate = locked,
    OnSnapped = locked => soundEffects.PlayLatch(locked),
};
```

### 只读模式、紧凑尺寸与代码驱动

设置 `IsReadOnly = true` 可保持挂锁可聚焦并供查看原因，同时拒绝修改：点击、按 `Space` 或 `Enter` 只会触发阻尼晃动而不会切换状态。将 `ShowLabel` 设为 `false` 可仅保留挂锁本体，并通过 `Size`（`48..360 px`，默认 `132 px`）调节尺寸。

可通过代码调用 `Lock()`、`Unlock()` 与 `Toggle()`。锁定时锁孔以 `AccentColor` 发光（未设置时使用主题强调色，中性黑白强调色下回退至蓝宝石色）。

### 内容准则

- **LockedLabel / UnlockedLabel**：一到两个词标明结果状态，如 `"Private"` / `"Public"`、`"Locked"` / `"Open"`。
- **LockedDescription / UnlockedDescription**：一句简短说明解释访问范围；设为空字符串则隐藏说明行。
- **Label**：当 `ShowLabel` 为 `false` 或同屏存在多个挂锁时显式提供无障碍名称。

### 最佳实践

- 每张卡片或弹窗中最多放置一个 `PadlockToggle`，保持视觉焦点清晰。
- 在 `OnLockedChanged` / `OnValueChanged` 中提交业务状态，仅将 `OnSnapped` 用于音效或触觉反馈（`Reduced` 与 `Off` 模式下 `OnSnapped` 随状态变更立即触发）。
- 当策略限制修改时优先使用 `IsReadOnly` 而非 `Disabled`，方便键盘用户聚焦查看当前锁定原因。

## 动效

- 由 `UIClock` 驱动的单一 240 Hz 子步弹簧循环处理全部机械部件，全程零 DOM 重建：上锁时锁梁先对齐至 18° 以内并猛然落底，带动钢体下沉压缩回弹、超调点亮锁孔、扩散冲击环、扫过金属反光并向下滚动文案（280 ms）。
- 解锁时锁梁弹顶套环并带着轻微后坐力旋开至 148°，文案向上滚动切换。
- 垂直拖拽 1:1 牵引锁梁并在锁舌处呈现橡皮筋张力、保留甩动松手速度；鼠标与手写笔悬停时挂锁轻倾并滑动纹理高光，卸载时自动停止帧循环。
- 遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevel`）：**Full** 播放完整弹簧物理、悬停倾斜、扫光与待机呼吸；**Reduced** 与 **Off** 立即到位并切换文案，无弹跳、晃动与待机动效。

## 无障碍与键盘

- 暴露 `role="switch"`，同步 `aria-checked`（锁定 `"true"` / 解锁 `"false"`）与 `aria-label`（取自 `Label`，为空时回退至 `LockedLabel`）。
- 在 `IsReadOnly` 下设置 `aria-readonly="true"`，在 `Disabled` 下设置 `aria-disabled="true"` 并移除焦点能力。
- 状态从不只靠颜色区分：锁梁会明显弹起并旋转 148°，底部文案也在状态词之间滚动切换。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 移入或移出挂锁开关焦点。 |
| `Space` | 按住时下压挂锁，松开切换状态（`IsReadOnly` 时晃动提示）。 |
| `Enter` | 立即切换锁定状态（`IsReadOnly` 时晃动提示）。 |
| `ArrowDown` | 上锁（设为 `true`）。 |
| `ArrowUp` | 解锁（设为 `false`）。 |

## 响应式与性能说明

- 以锁体宽度（`Size`，限制在 `48..360 px`）为基准等比绘制，在窄容器中自动收缩至不超过可用宽度的 56%，保持锁梁、套环、锁孔与阴影比例协调。
- 底部文案字号随实际锁体宽度适度缩放，说明文字最宽按 260 px 自动换行。
- 所有绘制均在单个 `DrawingSurface` 上通过 `InvalidatePaint()` 完成，无每帧 DOM 重建。

## API 参考

`PadlockToggle` 的公开属性、回调、方法与只读状态：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsLocked` | `bool?` | `null` | 受控锁定状态（`true` = 已锁定/Private，`false` = 解锁/Public）；为 `null` 时非受控。 |
| `DefaultLocked` | `bool` | `false` | `IsLocked` 为 `null` 时的初始锁定状态。 |
| `IsReadOnly` | `bool` | `false` | 保持可聚焦但禁止修改，尝试操作时触发阻尼晃动。 |
| `Disabled` | `bool` | `false` | 禁用交互并以 `0.52` 不透明度渲染。 |
| `LockedLabel` | `string` | `"Private"` | 锁定状态下显示在挂锁下方的状态词。 |
| `UnlockedLabel` | `string` | `"Public"` | 解锁状态下显示在挂锁下方的状态词。 |
| `LockedDescription` | `string` | `"Only you and invited members can open it"` | 锁定状态下显示在 `LockedLabel` 下方的说明文字；为空时隐藏。 |
| `UnlockedDescription` | `string` | `"Anyone with the link can view"` | 解锁状态下显示在 `UnlockedLabel` 下方的说明文字；为空时隐藏。 |
| `ShowLabel` | `bool` | `true` | 是否在挂锁下方显示滚动状态词与说明行。 |
| `Label` | `string?` | `null` | 开关的无障碍名称（`aria-label`）；为空时默认取 `LockedLabel`。 |
| `Size` | `float` | `132` | 挂锁主体宽度（逻辑像素，夹紧至 `48..360`，窄容器内自适应缩小）。 |
| `AccentColor` | `Color?` | `null` | 锁孔发光与落锁冲击环的颜色；`null` 使用主题强调色（中性色主题回退至蓝宝石色）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖。 |
| `OnLockedChanged` | `Action<bool>?` | `null` | 锁定状态变更时触发。 |
| `OnValueChanged` | `Action<bool>?` | `null` | `OnLockedChanged` 的标准别名回调。 |
| `OnSnapped` | `Action<bool>?` | `null` | 在物理撞击帧触发（落锁到底或解锁撞击套环），`Reduced`/`Off` 下随状态变化立即触发。 |
| `Class` | `string?` | `null` | 合并到根表面元素上的额外 CSS/Tailwind 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `CurrentLocked` | `bool` | `false` | 只读当前有效锁定状态（`IsLocked ?? internalState`）。 |

公开方法：`Toggle()`、`Lock()` 与 `Unlock()`。

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 240 Hz 锁梁弹簧、锁体弹跳压缩、锁孔发光、悬停倾斜、扫光与滚动文案。 |
| `Reduced` | `1` | 减弱动效：锁梁与文案立即到位，无弹跳与晃动。 |
| `Off` | `2` | 关闭动效，状态切换立即到位。 |

## 相关组件

- [开关](/arc/switch)：适用于表单与列表行内日常配置的紧凑开关。
- [待发开关](/arc/arming-switch)：适用于高风险不可逆操作的带护盖、拨杆与按住三步仪式开关。
- [滑动确认](/arc/slide-to-confirm)：适用于常规重要操作的水平滑动确认轨道。
- [单选卡片](/arc/radio-cards)：当存在三种以上可见性或权限档位时的多选卡片组。

## 源码

- `src/AwA.Arc.Special.Motion/Loaders/PadlockToggle.cs`
- NuGet 包：`AwAUI.Arc.Special`
