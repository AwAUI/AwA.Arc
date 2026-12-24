---
title: "触控操作按钮"
summary: "满足 44px 最小触控区域、支持触感反馈与加载状态的移动端动作控件：Button 与 IconButton。"
---

<Demo name="Touch Actions (2 controls)" />

## 何时使用

`AwA.Arc.Mobile` 提供专为移动端触屏与桌面触控模拟设计的两个核心动作控件：`Button` 与 `IconButton`。两者均强制保障 `44 px × 44 px` 最小触控热区（`MinTouchTarget = 44`）、标记 `data-touch-target="44"`，并在点击时提供按压缩放反馈（`arc-mobile-press`）与 `Haptics.Trigger(...)` 触感反馈。

- **主次操作按钮**：在表单底部、引导卡片与底部面板中使用 `ButtonVariant.Filled`、`Tinted` 或 `Plain` 区分操作层级。
- **破坏性危险确认**：为 `Button` 设置 `Destructive = true`，自动切换危险色样式并将触感反馈从 `HapticKind.Light` 切换为 `HapticKind.Warning`。
- **异步提交防重入**：设置 `IsLoading = true` 将前置图标替换为 `ArcSpinner`，暴露 `aria-busy="true"` 并在加载期间阻止重复点击。
- **导航栏、工具栏与悬浮按钮**：使用 `44 × 44` 的 `IconButton`（`Plain`、`Tinted`、`Filled`）或 `56 × 56` 的悬浮操作按钮（`IconButtonVariant.Fab`），并务必填写 `AriaLabel`。

## 何时不用

- **桌面端紧凑按钮**（`32 px`–`36 px` 高度的高密度桌面交互）：请使用 `AwAUI.Arc` 中的[按钮](/arc/button)。
- **分段切换条或并排按钮组**：请使用[按钮组](/arc/button-group)或[移动端选择控件](/arc/mobile-selection)中的 `Segmented`。
- **需要长按蓄力确认的高危操作**：请使用[长按确认](/arc/hold-to-confirm)。
- **带下拉菜单的拆分按钮**：请使用[拆分按钮](/arc/split-button)。

## 用法

安装 `AwAUI.Arc.Mobile` 并在应用启动时注册一次 Arc 主题令牌与移动端控件：

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();
// 可选：接入原生设备触感桥接：
// Haptics.Platform = myPlatformHaptics;
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Mobile

<div class="flex flex-col gap-3">
    <Button Label="Continue"
            Variant="ButtonVariant.Filled"
            FullWidth="true"
            OnClick="_ => Submit()" />

    <Button Label="Delete draft"
            Variant="ButtonVariant.Tinted"
            Destructive="true"
            OnClick="_ => DeleteDraft()" />

    <IconButton Icon="@ArcIcons.Plus"
                AriaLabel="Create item"
                Variant="IconButtonVariant.Fab"
                OnClick="_ => CreateItem()" />
</div>
```

### 编程式 C# 用法

```csharp
using AwA.Arc;
using AwA.Arc.Mobile;
using MobileButton = AwA.Arc.Mobile.Button;
using MobileButtonVariant = AwA.Arc.Mobile.ButtonVariant;

var primary = new MobileButton
{
    Label = "Continue",
    Variant = MobileButtonVariant.Filled,
    FullWidth = true,
    OnClick = _ => Submit(),
};

var fab = new IconButton
{
    Icon = ArcIcons.Plus,
    AriaLabel = "Add item",
    Variant = IconButtonVariant.Fab,
    OnClick = _ => AddItem(),
};
```

### 结构与变体

- **`Button` 外观变体（`ButtonVariant`）**：
  - `Filled`：实心胶囊按钮（`border-accent bg-accent text-accent-foreground`；当 `Destructive = true` 时切换为实心危险色），用于页面主操作。
  - `Tinted`：柔和浅底胶囊按钮（`bg-accent-subtle text-accent` 或 `bg-danger-subtle text-danger`），用于次级操作。
  - `Plain`：无背景纯文字按钮（`bg-transparent text-accent` 或 `text-danger`），适合导航栏、工具栏与轻量操作。
- **`IconButton` 外观变体（`IconButtonVariant`）**：
  - 提供 `44 × 44` 的 `Plain`、`Tinted`、`Filled`，以及 `56 × 56` 带浮动阴影和 `24 px` 图标的 `Fab`（悬浮操作按钮）。

### 触感反馈与加载守卫

- **触感提示**：常规 `Button` 与 `IconButton` 点击触发 `HapticKind.Light`；`Destructive = true` 的 `Button` 触发 `HapticKind.Warning`。未设置 `Haptics.Platform` 或 `Haptics.IsEnabled` 为 `false` 时自动静默跳过。
- **加载防重入**：`Button.IsLoading` 为 `true` 时，点击事件会调用 `e.PreventDefault()` 拦截 `OnClick`，同时暴露 `aria-busy="true"`。
- **禁用状态**：设置 `Disabled = true` 后禁用交互、透明度降至 `45%`，并设置 `data-disabled="true"`。

## 动效

- **触控按压缩放**：两个控件均应用 `.arc-mobile-press` 样式，在手指或指针按下时即时给出柔和缩放反馈。
- **平滑加载指示**：`Button` 在 `IsLoading = true` 时将前置图标替换为 `ArcSpinner`，同时保持 `min-h-[44px]` 高度稳定不跳动。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放完整按压缩放反馈，**Reduced** 减弱缩放幅度，**Off** 立即完成状态切换。

## 无障碍与键盘

- **触控热区保障**：所有按钮均保证至少 `min-h-[44px] min-w-[44px]`（`IconButtonVariant.Fab` 为 `56 × 56`），并标记 `data-touch-target="44"`，符合 Apple HIG 与 WCAG 2.2 触控标准。
- **纯图标命名**：`IconButton` 内部图标设置 `aria-hidden="true"`，务必设置 `AriaLabel` 以向外暴露准确的 `aria-label`。
- **状态语义**：加载中的 `Button` 暴露 `aria-busy="true"`；两者均使用原生 `type="button"` 语义并提供 `focus-visible:ring-2` 键盘焦点环。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在启用的 `Button` 与 `IconButton` 之间移动键盘焦点。 |
| `Enter` / `Space` | 激活当前聚焦按钮（`Disabled` 或 `Button.IsLoading` 为 `true` 时自动屏蔽）。 |

## API 参考

### `AwA.Arc.Mobile.Button`

满足 `MinTouchTarget = 44` 的移动端触控按钮。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Variant` | `ButtonVariant` | `ButtonVariant.Filled` | 视觉权重变体（`Filled`、`Tinted` 或 `Plain`）。 |
| `Label` | `string?` | `null` | 按钮内部显示的文本标签。 |
| `Icon` | `SvgDocument?` | `null` | 可选 `18 px` 前置图标（`IsLoading` 为 `true` 时替换为 `ArcSpinner`）。 |
| `FullWidth` | `bool` | `false` | 设为 `true` 时以 `w-full` 铺满父容器宽度。 |
| `Destructive` | `bool` | `false` | 应用危险色样式，并将点击触感切换为 `HapticKind.Warning`。 |
| `IsLoading` | `bool` | `false` | 显示加载指示器、设置 `aria-busy="true"` 并抑制 `OnClick` 触发。 |
| `Disabled` | `bool` | `false` | 禁用交互并应用 `45%` 不透明度。 |
| `OnClick` | `Action<PointerEvent>?` | `null` | 非禁用且非加载状态下激活按钮时触发的回调。 |
| `Children` | `NodeList?` | `null` | 附加在 `Label` 之后的可选自定义子节点。 |
| `Class` | `string?` | `null` | 合并到按钮根元素上的额外 Tailwind/Arc 工具类。 |
| `Ref` | `Ref<Element>?` | `null` | 指向渲染后 `<button>` 元素实例的引用。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染后按钮元素的未匹配属性。 |

### `AwA.Arc.Mobile.IconButton`

`44 × 44`（或 `56 × 56` FAB）移动端纯图标按钮（`MinTouchTarget = 44`）。

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Icon` | `SvgDocument?` | `null` | 按钮内显示的矢量图标（常规 `20 px`，`Fab` 变体为 `24 px`）。 |
| `AriaLabel` | `string?` | `null` | 暴露给辅助技术的无障碍名称（`aria-label`）。 |
| `Variant` | `IconButtonVariant` | `IconButtonVariant.Plain` | 外观与尺寸变体（`Plain`、`Tinted`、`Filled` 或 `Fab`）。 |
| `Disabled` | `bool` | `false` | 禁用交互并应用 `45%` 不透明度。 |
| `OnClick` | `Action<PointerEvent>?` | `null` | 非禁用状态下激活按钮时触发的回调。 |
| `Children` | `NodeList?` | `null` | 按钮内渲染的可选自定义子节点。 |
| `Class` | `string?` | `null` | 合并到按钮根元素上的额外 Tailwind/Arc 工具类。 |
| `Ref` | `Ref<Element>?` | `null` | 指向渲染后 `<button>` 元素实例的引用。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染后按钮元素的未匹配属性。 |

## 配套类型

### `ButtonVariant`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Filled` | `0` | 实心强调色（或危险色）胶囊按钮，用于页面主要行动点。 |
| `Tinted` | `1` | 浅色填充胶囊按钮，用于次级行动点。 |
| `Plain` | `2` | 无背景强调色（或危险色）文本按钮，用于导航栏、工具栏与轻量操作。 |

### `IconButtonVariant`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Plain` | `0` | `44 × 44` 无背景透明图标按钮，用于导航栏与工具栏。 |
| `Tinted` | `1` | `44 × 44` 浅强调色圆形图标按钮，用于次级操作。 |
| `Filled` | `2` | `44 × 44` 实心强调色圆形图标按钮，用于高权重紧凑操作。 |
| `Fab` | `3` | `56 × 56` 带浮动阴影与 `24 px` 图标的悬浮操作按钮（FAB）。 |

### `HapticKind`（enum）与 `Haptics`（静态桥接）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Selection` | `0` | 轻微刻度反馈，用于开关、分段控件、单选与滚轮选择器切换。 |
| `Light` | `1` | 轻度敲击反馈，由常规 `Button`、`IconButton` 与弹窗吸附触发。 |
| `Medium` | `2` | 中度敲击反馈，在越过下拉刷新或全划操作阈值时触发。 |
| `Heavy` | `3` | 重度敲击反馈，用于强调物理吸附完成。 |
| `Success` | `4` | 成功提示震动（如 PIN 码输入完成或成功通知横幅）。 |
| `Warning` | `5` | 警告提示震动，由 `Destructive` 按钮与警告横幅触发。 |
| `Error` | `6` | 错误提示震动，用于校验失败或错误横幅。 |

## 相关组件

- [壳层与导航](/arc/mobile-shell)：承载移动端按钮的 `Page`、`Navbar`、`Tabbar`、`Toolbar`、`NavigationStack` 与 `SideDrawer`。
- [弹层与面板](/arc/mobile-overlays)：包含移动端操作按钮流的 `Dialog`、`ActionSheet`、`Sheet` 与 `ModalPage`。
- [按钮](/arc/button)：`AwAUI.Arc` 中的通用桌面端按钮组件。

## 源码

- `src/AwA.Arc.Mobile/Actions/Button.cs`
- `src/AwA.Arc.Mobile/Actions/IconButton.cs`
- `src/AwA.Arc.Mobile/_Shared/Haptics.cs`
- NuGet 包：`AwAUI.Arc.Mobile`
