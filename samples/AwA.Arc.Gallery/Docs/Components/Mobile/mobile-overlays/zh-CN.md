---
title: "弹层与通知"
summary: "六个专为移动端触控设计的模态弹层与通知控件：ActionSheet、BannerNotification、Dialog、ModalPage、Sheet 与 Toast。"
---

<Demo name="Overlays, Sheets & Notifications (6 controls)" />

## 何时使用

`Mobile.Overlays` 提供六个适配 `390 px` 手机视口与桌面设备预览框的移动端弹层及轻量通知控件：`Sheet`、`ActionSheet`、`Dialog`、`ModalPage`、`BannerNotification` 与 `Toast`。模态类控件（`Sheet`、`ActionSheet`、`Dialog`、`ModalPage`）均通过 `FocusScope` 锁定焦点，接入 `MobileBackNavigation`（`MobileBackPriority.Overlay` 优先级），并支持符合直觉的手势关闭与触感反馈。

- **多档位高度切换的筛选与详情面板**：使用带 `Detents` 停靠点（如 `[0.45, 0.85]`）的 `Sheet`，用户可拖动 `44 px` 把手在半屏与高屏间吸附切换，或向下拖拽关闭。
- **上下文操作清单**：使用 `ActionSheet`（`Actions`、`CancelLabel`、`Destructive` 行）在屏幕底部弹出 `52 px` 高度的分组操作选项。
- **阻断式警告与高危二次确认**：使用 `Dialog`（`role="alertdialog"`），支持两按钮并排或多项纵向堆叠排列。
- **全屏级移动表单与新建流程**：使用 `ModalPage`（`ModalPagePresentation.Sheet` 或 `FullScreen`），提供 `LeadingAction` / `TrailingAction` 顶栏、`Footer` 底栏与下拉关闭。
- **轻量级顶部/底部状态反馈**：顶部使用可上滑关闭的 `BannerNotification`（支持语义色调与内联操作按钮），底部使用可左右滑动关闭的 `Toast`。

## 何时不用

- **桌面端标准对话框、抽屉或气泡浮层**：请使用 `AwAUI.Arc` 的[对话框](/arc/dialog)、[抽屉](/arc/drawer)、[底部面板](/arc/bottom-sheet)、[气泡浮层](/arc/popover)或[轻提示](/arc/toast)。
- **多卡片堆叠切换弹层**：请使用[层叠面板](/arc/sheet-stack)。
- **应用级根页面侧滑菜单与栈导航**：请使用[移动端壳层](/arc/mobile-shell)中的 `SideDrawer` 与 `NavigationStack`。

## 用法

安装 `AwAUI.Arc.Mobile` 并在应用启动时注册一次 Arc 主题令牌与移动端控件：

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Mobile

<Sheet Open="@_sheetOpen.Value"
       OpenChanged="v => _sheetOpen.Value = v"
       Title="Filter options"
       Detents="@(new[] { 0.45, 0.85 })">
    <Switch Label="Show archived items" DefaultChecked="false" />
    <Button Label="Apply Filters"
            Variant="ButtonVariant.Filled"
            OnClick="_ => _sheetOpen.Value = false" />
</Sheet>

<BannerNotification Open="@_bannerOpen.Value"
                    OpenChanged="v => _bannerOpen.Value = v"
                    Title="Synced"
                    Message="All drafts backed up"
                    Tone="BannerTone.Success"
                    ActionLabel="View" />
```

### 编程式 C# 用法

```csharp
using AwA.Arc;
using AwA.Arc.Mobile;
using MobileDialog = AwA.Arc.Mobile.Dialog;
using MobileToast = AwA.Arc.Mobile.Toast;
using MobileToastTone = AwA.Arc.Mobile.ToastTone;
using MobileButtonVariant = AwA.Arc.Mobile.ButtonVariant;

var actionSheet = new ActionSheet
{
    Open = _actionSheetOpen.Value,
    OpenChanged = v => _actionSheetOpen.Value = v,
    Title = "Share document",
    Actions =
    [
        new ActionSheetItem("Copy link", ArcIcons.Copy),
        new ActionSheetItem("Export PDF", ArcIcons.FileText),
        new ActionSheetItem("Delete", ArcIcons.Trash2, Destructive: true),
    ],
};

var dialog = new MobileDialog
{
    Open = _dialogOpen.Value,
    OpenChanged = v => _dialogOpen.Value = v,
    Title = "Archive project?",
    Message = "You can restore archived projects from settings at any time.",
    Actions =
    [
        new DialogAction("Cancel", MobileButtonVariant.Plain),
        new DialogAction("Archive", MobileButtonVariant.Filled, Destructive: true),
    ],
};

var toast = new MobileToast
{
    Open = true,
    Message = "Saved to mobile collection",
    Tone = MobileToastTone.Success,
};
```

### 结构与手势交互

- **`Sheet`**：将 `Detents` 高度比例钳制在 `0.15`–`0.96`（对应 `vh` 高度）并按升序排列，支持 `SnapTo(int)`、`Expand()` 与 `Collapse()`；向上超拉应用 `RubberBand` 阻尼，拖动 `±48 px` 即可吸附至下一停靠点，在最低停靠点继续下拉 `84 px`（且 `DismissOnBackdrop = true`）关闭面板，把手同时支持 `ArrowUp` / `ArrowDown` / `Escape`。
- **`ActionSheet`**：将 `52 px` 高度的操作项包裹在圆角卡片（`rounded-[18px]`）中，下方分离放置 `CancelLabel` 取消胶囊。点击任意可用选项会触发其 `OnClick`、`OnActionInvoked` 与触感（`Destructive` 时为 `HapticKind.Warning`）并自动收起面板。
- **`Dialog`**：居中展示 `max-w-[340px]` 警告框（`role="alertdialog"`）；当 `Actions` 恰好有 2 项时呈双栏并排（`grid-cols-2`），1 项或 3 项以上时纵向堆叠。`DismissOnBackdrop` 默认为 `false`，防止误触遮罩导致关键确认被取消。
- **`ModalPage`**：支持带顶部把手的 `Sheet` 模式（下拉超过 `100 px` 关闭）或全屏 `FullScreen` 模式，内置 `52 px` 标题栏（`LeadingAction`、`Title`、`TrailingAction` 或 `44 × 44` 关闭按钮）、可滚动内容区与可选 `Footer`。
- **`BannerNotification`**：顶部浮出通知条（`role="status"`、`aria-live="polite"`），按 `Tone` 匹配图标（`CircleCheck`、`TriangleAlert`、`CircleAlert`、`Info`）并在弹出时触发对应 `Haptics`；开启 `Dismissible` 后向上滑动 `<= -32 px` 即可关闭。
- **`Toast`**：底部胶囊通知（`min-h-[48px]`、`role="status"`），支持语义图标、内联 `ActionLabel` 按钮与横向滑动（`>= 64 px`）关闭。

### 在手机模拟视口内限域展示

六个控件默认采用 `fixed inset-0`（或 `fixed inset-x-0 top-0/bottom-0`）铺满整个浏览器或应用窗口。当将它们嵌入手机预览外框（如 `MobilePhoneFrame`）中展示时，可通过 `Class="absolute inset-0 z-30"`（或 `absolute inset-x-0 top-0 z-20`）覆盖定位类，使遮罩与弹层严格限制在手机屏幕容器内部。

## 动效

- **无重建跟手拖拽**：`Sheet`、`ModalPage`、`BannerNotification` 与 `Toast` 在拖拽过程中通过 `SetStyleOverrides` 直接更新 `transform` 与 `opacity`，手势期间不重建子节点树。
- **统一入场曲线**：模态面板、横幅与轻提示胶囊均使用 `.arc-mobile-sheet` 样式，遵循 `ArcThemeManager.MotionLevel` 的动效级别设置。

## 无障碍与键盘

- **焦点锁定与系统返回栈**：`ActionSheet`、`Dialog`、`ModalPage` 与 `Sheet` 均使用 `<FocusScope Active="true" Loop="true" Trapped="true" />` 锁定键盘焦点，并在 `MobileBackNavigation` 的 `MobileBackPriority.Overlay` 层级注册，确保手势或硬件返回优先关闭最上层弹层而非直接弹出 `NavigationStack` 页面。
- **对话框与状态语义**：`Dialog` 暴露 `role="alertdialog"`、`aria-modal="true"`、`aria-labelledby` 与 `aria-describedby`；`ActionSheet`、`ModalPage` 与 `Sheet` 暴露 `role="dialog"` 与 `aria-modal="true"`；`BannerNotification` 与 `Toast` 暴露 `role="status"` 与 `aria-live="polite"`。
- **图标按钮可读名称**：关闭按钮与拖拽把手均内置清晰的 `aria-label`（如 `"Dismiss notification"`、`"Close"`、`"Resize or dismiss sheet"`、`"Dismiss modal page"`）。

### 键盘交互

| 按键 | 适用控件 | 操作 |
| --- | --- | --- |
| `Tab` / `Shift+Tab` | `ActionSheet`、`Dialog`、`ModalPage`、`Sheet` | 在当前模态 `FocusScope` 内部循环移动焦点。 |
| `Escape` | `ActionSheet`、`Dialog`、`ModalPage`、`Sheet` | 当 `DismissOnBackdrop` / `Dismissible` 为 `true` 时关闭当前弹层。 |
| `ArrowUp` / `ArrowDown` | `Sheet` 把手 | 在多个 `Detents` 高度停靠点间上扩或下收（位于第 `0` 档且允许背景关闭时收起面板）。 |

## API 参考

### `ActionSheet`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | 受控打开状态。 |
| `DefaultOpen` | `bool` | `false` | 非受控初始打开状态。 |
| `OpenChanged` | `Action<bool>?` | `null` | 打开状态变更时触发的回调。 |
| `Title` | `string?` | `null` | 操作菜单卡片顶部的居中标题文本。 |
| `Message` | `string?` | `null` | 位于 `Title` 下方的居中辅助说明文本。 |
| `Actions` | `IReadOnlyList<ActionSheetItem>?` | `null` | 卡片内分组展示的操作项集合。 |
| `CancelLabel` | `string?` | `"Cancel"` | 底部独立取消胶囊的文本（置空则隐藏）。 |
| `DismissOnBackdrop` | `bool` | `true` | 是否允许点击遮罩、按 `Escape` 或系统返回键关闭。 |
| `OnActionInvoked` | `Action<ActionSheetItem>?` | `null` | 点击任意可用操作项时触发的回调。 |
| `Class` | `string?` | `null` | 合并到弹层根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `BannerNotification`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | 受控显示状态。 |
| `DefaultOpen` | `bool` | `false` | 非受控初始显示状态。 |
| `OpenChanged` | `Action<bool>?` | `null` | 显示状态变化时触发的回调。 |
| `Title` | `string?` | `null` | 横幅粗体主标题。 |
| `Message` | `string?` | `null` | 位于标题下方的次级正文说明。 |
| `Tone` | `BannerTone` | `BannerTone.Info` | 语义色调（`Info`、`Success`、`Warning`、`Danger`），决定默认图标、边框与触感类型。 |
| `Icon` | `SvgDocument?` | `null` | 自定义图标，覆盖默认语义图标。 |
| `ActionLabel` | `string?` | `null` | 可选行内胶囊操作按钮文本。 |
| `OnAction` | `Action?` | `null` | 点击行内操作按钮时触发的回调（同时关闭横幅）。 |
| `Dismissible` | `bool` | `true` | 是否允许上滑关闭并显示 `44 × 44` 关闭按钮。 |
| `OnDismiss` | `Action?` | `null` | 用户主动关闭横幅后触发的回调。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `AwA.Arc.Mobile.Dialog`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | 受控打开状态。 |
| `DefaultOpen` | `bool` | `false` | 非受控初始打开状态。 |
| `OpenChanged` | `Action<bool>?` | `null` | 打开状态变更时触发的回调。 |
| `Title` | `string?` | `null` | 居中对话框标题（绑定 `aria-labelledby`）。 |
| `Message` | `string?` | `null` | 居中对话框正文说明（绑定 `aria-describedby`）。 |
| `Actions` | `IReadOnlyList<DialogAction>?` | `null` | 底部操作按钮列表（2 项并排，1 项或 3+ 项纵向堆叠）。 |
| `Children` | `NodeList?` | `null` | 插入在 `Message` 与 `Actions` 之间的自定义内容。 |
| `DismissOnBackdrop` | `bool` | `false` | 是否允许点击遮罩、按 `Escape` 或系统返回键关闭（打开状态下仍拦截返回事件）。 |
| `CloseOnAction` | `bool` | `true` | 点击任意 `DialogAction` 按钮后是否自动关闭对话框。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `ModalPage`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | 受控打开状态。 |
| `DefaultOpen` | `bool` | `false` | 非受控初始打开状态。 |
| `OpenChanged` | `Action<bool>?` | `null` | 打开状态变更时触发的回调。 |
| `Title` | `string?` | `null` | `52 px` 顶栏居中标题。 |
| `Presentation` | `ModalPagePresentation` | `ModalPagePresentation.Sheet` | 呈现方式：`Sheet`（带圆角与拖拽把手的页面卡片）或 `FullScreen`（全屏页面）。 |
| `LeadingAction` | `Node?` | `null` | 顶栏左侧可选插槽（如取消按钮）。 |
| `TrailingAction` | `Node?` | `null` | 顶栏右侧可选插槽（设置后替代默认关闭按钮）。 |
| `Footer` | `Node?` | `null` | 固定在底部的可选页脚插槽。 |
| `Dismissible` | `bool` | `true` | 是否允许下拉把手关闭、`Sheet` 模式下点击遮罩、`Escape` 及系统返回关闭。 |
| `ShowCloseButton` | `bool` | `true` | 当 `TrailingAction` 为空时是否显示 `44 × 44` 关闭按钮。 |
| `Children` | `NodeList?` | `null` | 可滚动模态页面主体内容。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `Sheet`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | 受控打开状态。 |
| `DefaultOpen` | `bool` | `false` | 非受控初始打开状态。 |
| `OpenChanged` | `Action<bool>?` | `null` | 打开状态变更时触发的回调。 |
| `Title` | `string?` | `null` | 底部面板可选标题。 |
| `Detents` | `double[]?` | `null` | 归一化停靠高度比例数组（范围 `0.15`–`0.96`，对应 `vh` 百分比并自动升序排列）。 |
| `ActiveDetentIndex` | `int?` | `null` | 受控当前停靠点索引。 |
| `DefaultDetentIndex` | `int` | `0` | 非受控初始停靠点索引。 |
| `ActiveDetentIndexChanged` | `Action<int>?` | `null` | 停靠点索引变化时触发的回调。 |
| `ShowGrabber` | `bool` | `true` | 是否显示支持 `44 px` 触控与键盘调节的顶部把手。 |
| `DismissOnBackdrop` | `bool` | `true` | 是否允许点击遮罩、向下拖拽、按 `Escape` 或系统返回关闭。 |
| `Children` | `NodeList?` | `null` | 可滚动面板主体内容。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

命令式方法：`SnapTo(int index)`、`Expand()`、`Collapse()`。

### `AwA.Arc.Mobile.Toast`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | 受控显示状态。 |
| `DefaultOpen` | `bool` | `false` | 非受控初始显示状态。 |
| `OpenChanged` | `Action<bool>?` | `null` | 显示状态变化时触发的回调。 |
| `Message` | `string?` | `null` | 提示胶囊内显示的文本消息。 |
| `Tone` | `ToastTone` | `ToastTone.Default` | 语义色调（`Default`、`Success`、`Warning`、`Danger`），决定默认状态图标。 |
| `Icon` | `SvgDocument?` | `null` | 自定义图标，覆盖默认色调图标。 |
| `ActionLabel` | `string?` | `null` | 可选右侧行内操作标签（如 `"Undo"`）。 |
| `OnAction` | `Action?` | `null` | 点击 `ActionLabel` 时触发的回调（同时关闭提示）。 |
| `OnDismiss` | `Action?` | `null` | 用户滑动或操作关闭后触发的回调。 |
| `Dismissible` | `bool` | `true` | 是否允许左右滑动（`>= 64 px`）关闭。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

## 配套类型

### `ActionSheetItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 操作项居中显示的文本标签。 |
| `Icon` | `SvgDocument?` | `null` | 显示在标签左侧的可选 `20 px` 图标。 |
| `Destructive` | `bool` | `false` | 应用 `text-danger` 危险色样式并触发 `HapticKind.Warning`。 |
| `Disabled` | `bool` | `false` | 禁用点击交互并降低不透明度至 `45%`。 |
| `OnClick` | `Action?` | `null` | 选择该操作项时触发的回调。 |

### `DialogAction`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 对话框操作栏中显示的按钮文本。 |
| `Variant` | `ButtonVariant` | `ButtonVariant.Filled` | 按钮外观变体（`Filled`、`Tinted` 或 `Plain`）。 |
| `Destructive` | `bool` | `false` | 应用危险色样式与警告触感反馈。 |
| `Disabled` | `bool` | `false` | 禁用该对话框操作按钮。 |
| `OnClick` | `Action?` | `null` | 点击该对话框按钮时触发的回调。 |

### `BannerTone`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Info` | `0` | 信息提示横幅，使用 `ArcIcons.Info` 图标与 `HapticKind.Light` 触感。 |
| `Success` | `1` | 成功确认横幅，使用 `ArcIcons.CircleCheck` 图标与 `HapticKind.Success` 触感。 |
| `Warning` | `2` | 警告提示横幅，使用 `ArcIcons.TriangleAlert` 图标与 `HapticKind.Warning` 触感。 |
| `Danger` | `3` | 错误告警横幅，使用 `ArcIcons.CircleAlert` 图标与 `HapticKind.Error` 触感。 |

### `ModalPagePresentation`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Sheet` | `0` | 带顶部圆角（`mt-4`）、拖拽把手与遮罩点击关闭的卡片式模态页。 |
| `FullScreen` | `1` | 铺满视口的全屏模态页，无拖拽把手与遮罩关闭。 |

### `ToastTone`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Default` | `0` | 标准中性轻提示胶囊（除非传入 `Icon`，否则不显示默认图标）。 |
| `Success` | `1` | 成功状态提示，显示绿色系 `ArcIcons.CircleCheck` 图标。 |
| `Warning` | `2` | 警告状态提示，显示黄色系 `ArcIcons.TriangleAlert` 图标。 |
| `Danger` | `3` | 错误状态提示，显示红色系 `ArcIcons.CircleAlert` 图标。 |

## 相关组件

- [壳层与导航](/arc/mobile-shell)：管理 `NavigationStack`、`SideDrawer` 与 `MobileBackNavigation` 返回优先级。
- [触控操作按钮](/arc/mobile-actions)：在对话框与底部面板中使用的 `Button` 与 `IconButton`。
- [选择与滚轮](/arc/mobile-selection)：内部组合了 `Sheet` 与 `WheelPicker` 的移动端选择器 `Picker`。
- [底部面板](/arc/bottom-sheet)：`AwAUI.Arc` 中用于通用桌面/网页场景的底部抽屉面板。
- [对话框](/arc/dialog)：`AwAUI.Arc` 中的通用模态对话框组件。

## 源码

- `src/AwA.Arc.Mobile/Overlays/ActionSheet.cs`
- `src/AwA.Arc.Mobile/Overlays/BannerNotification.cs`
- `src/AwA.Arc.Mobile/Overlays/Dialog.cs`
- `src/AwA.Arc.Mobile/Overlays/ModalPage.cs`
- `src/AwA.Arc.Mobile/Overlays/Sheet.cs`
- `src/AwA.Arc.Mobile/Overlays/Toast.cs`
- `src/AwA.Arc.Mobile/_Shared/MobileBackNavigation.cs`
- NuGet 包：`AwAUI.Arc.Mobile`
