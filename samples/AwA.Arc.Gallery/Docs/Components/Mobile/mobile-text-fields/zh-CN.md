---
title: "移动端输入框"
summary: "五个面向触控交互的移动端输入与编辑控件：TextField、TextArea、Searchbar、PinInput 与 TextEditMenu。"
---

<Demo name="Mobile Text Inputs (5 controls)" />

## 何时使用

`Mobile.TextFields` 提供五个符合 `44 px+` 最小触控高度与 `16 px` 防缩放字号的移动端文本输入及编辑控件：`TextField`（带前后插槽、清除按钮、辅助文案与错误提示的单行输入框）、`TextArea`（支持 `MaxLength` 截断与实时字数统计的多行文本框）、`Searchbar`（带清除与取消按钮的胶囊搜索栏）、`PinInput`（支持粘贴自动拆分、自动后移焦点与完成震动的数字验证码框）以及 `TextEditMenu`（悬浮剪切/复制/粘贴/全选操作条及原生平台桥接）。

- **移动端登录、个人资料与结账表单**：使用 `TextField`，搭配 `InputType`（如 `"email"`、`"tel"`、`"password"`）、`Clearable = true`、`HelperText` 与 `ErrorText`（`role="alert"`）。
- **备注、反馈与发布说明编辑**：使用 `TextArea`，设置 `Rows`、`MaxLength` 与 `ShowCount = true`，实时展示 `已输入 / 上限` 等宽计数。
- **列表顶部实时筛选搜索**：在 `Page` 顶部或列表页中使用 `Searchbar`（`ShowCancelButton = true`、`Clearable = true`、`OnSubmit`）。
- **短信验证码与安全 PIN 码校验**：使用 `PinInput`（`Length = 6`、可选 `Masked = true`、`OnComplete`），支持整段数字粘贴自动填入与退格回退。
- **触控长按文本操作菜单**：在指定 `(X, Y)` 坐标弹出 `TextEditMenu`，或通过 `TextEditMenuPresenter.Platform` 接入 iOS/Android 原生选区菜单。

## 何时不用

- **桌面端标准尺寸输入框、多行文本框或搜索框**：请使用 `AwAUI.Arc` 中的[输入框](/arc/input)、[多行文本框](/arc/textarea)、[搜索框](/arc/search-field)或[验证码输入](/arc/otp-input)。
- **从固定选项列表或日期中选择**：请使用[移动端选择控件](/arc/mobile-selection)中的 `Picker`、`WheelPicker` 或 `DateWheelPicker`。

## 用法

安装 `AwAUI.Arc.Mobile` 并在应用启动时注册一次 Arc 主题令牌与移动端控件：

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();
// 可选：接入原生文本编辑菜单桥接（例如 iOS UIEditMenuInteraction）：
// TextEditMenuPresenter.Platform = myPlatformEditMenu;
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Mobile

<div class="flex flex-col gap-4">
    <Searchbar DefaultValue="Arc mobile" ShowCancelButton="true" OnSubmit="q => Search(q)" />

    <TextField Label="Work Email"
               InputType="email"
               DefaultValue="ada@awaui.com"
               Clearable="true"
               HelperText="Used for workspace security alerts" />

    <TextArea Label="Release Notes"
              Rows="4"
              MaxLength="120"
              ShowCount="true" />

    <PinInput Length="6" OnComplete="code => VerifyCode(code)" />
</div>
```

### 编程式 C# 用法

```csharp
using AwA.Arc.Mobile;
using MobileTextArea = AwA.Arc.Mobile.TextArea;

var email = new TextField
{
    Label = "Work Email",
    InputType = "email",
    Clearable = true,
    HelperText = "Used for workspace security alerts",
    ValueChanged = v => UpdateEmail(v),
};

var notes = new MobileTextArea
{
    Label = "Release Notes",
    Rows = 4,
    MaxLength = 120,
    ShowCount = true,
};

var pin = new PinInput
{
    Length = 6,
    OnComplete = code => VerifyOtp(code),
};

var editMenu = new TextEditMenu
{
    Open = _menuOpen.Value,
    OpenChanged = v => _menuOpen.Value = v,
    X = 28,
    Y = 230,
    OnAction = action => HandleEditAction(action),
};
```

### 结构与交互细节

- **`TextField`**：在 `rounded-[14px]` 边框盒内放置 `min-h-[44px]` 的 `UIInput`（采用 `16 px` 字号避免移动端浏览器聚焦自动放大），支持 `Leading` / `Trailing` 插槽与 `44 × 44` 一键清空按钮（清空后自动重新聚焦输入框）；点击容器空白内边距区域也会自动聚焦内部输入框。
- **`TextArea`**：根据 `Math.Max(44, rows * 24 + 20)` 计算最小高度，在 `OnInput` 与原生 `maxlength` 双重限制最大字符数；开启 `ShowCount` 后在右下角以 `tabular-nums` 显示字数，达到上限时转为危险色。
- **`Searchbar`**：渲染 `min-h-[44px]`、`role="search"` 的胶囊搜索框，包含放大镜图标、`InputType="search"` 输入框、`44 × 44` 清除按钮、按 `Escape` 清空及可选 `CancelLabel` 取消按钮（点击清空并触发 `OnCancel`）。
- **`PinInput`**：将 `Length` 钳制在 `1`–`12` 位之间，自动过滤非 ASCII 数字（`ExtractDigits`），粘贴多位数字时从第 `0` 位（若长度达到总长）或当前位依次填充，输入自动推进焦点，`Backspace` 删除并回退焦点，支持 `ArrowLeft` / `ArrowRight` 移动，填满后触发 `HapticKind.Success`（若 `Invalid = true` 则为 `Error`）并回调 `OnComplete`。
- **`TextEditMenu`**：在 `(X, Y)` 坐标渲染 `role="menu"` 悬浮胶囊，按 `CanCut`、`CanCopy`、`CanPaste` 与 `CanSelectAll` 过滤 `44 px+` 操作按钮（`role="menuitem"`）。在手机预览框架内展示时可通过 `Class="absolute z-30"` 覆盖默认 `fixed` 定位。

## 动效

- **聚焦与校验色平滑过渡**：`TextField`、`TextArea`、`Searchbar` 与 `PinInput` 在获得焦点、填入内容或进入校验错误状态时平滑过渡边框与背景色（`transition-colors`）。
- **按钮触感微缩**：清空按钮、`Searchbar` 取消按钮与 `TextEditMenu` 菜单项均应用 `.arc-mobile-press` 按压反馈，并遵循 `ArcThemeManager.MotionLevel`。

## 无障碍与键盘

- **错误与校验提示**：`TextField` 与 `TextArea` 在校验失败时设置 `aria-invalid="true"`，并以 `role="alert"` 渲染 `ErrorText`；`PinInput` 在 `Invalid = true` 时为所有数字格设置 `aria-invalid="true"`。
- **按钮与数字格标签**：`TextField` 清空按钮具备 `aria-label="Clear text"`，`Searchbar` 清空按钮具备 `aria-label="Clear search"` 且输入框以 `Placeholder` 作为 `aria-label`；`PinInput` 整体声明 `role="group"`（`aria-label="PIN code"`），每一格设置 `inputmode="numeric"` 与 `"Digit i of N"`。
- **菜单角色**：`TextEditMenu` 声明 `role="menu"` 与 `role="menuitem"`，支持按 `Escape` 关闭。

### 键盘交互

| 按键 | 适用控件 | 操作 |
| --- | --- | --- |
| `Tab` / `Shift+Tab` | 全部 | 在输入框、清除/取消按钮、PIN 数字格与编辑菜单项之间移动焦点。 |
| `Enter` | `TextField`、`Searchbar` | 触发 `OnSubmit` 提交回调。 |
| `Escape` | `Searchbar`、`TextEditMenu` | 清空非空 `Searchbar` 搜索词；关闭 `TextEditMenu` 悬浮菜单。 |
| `Backspace` | `PinInput` | 删除当前或前一格数字并将焦点左移一格。 |
| `ArrowLeft` / `ArrowRight` | `PinInput` | 在相邻 PIN 数字格之间左右移动焦点。 |

## API 参考

### `TextField`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string?` | `null` | 显示在输入框上方的字段标题。 |
| `Value` | `string?` | `null` | 受控文本值。 |
| `DefaultValue` | `string` | `""` | 非受控初始文本值。 |
| `ValueChanged` | `Action<string>?` | `null` | 输入或清空文本时触发的回调。 |
| `Placeholder` | `string?` | `null` | 输入框为空时显示的占位提示。 |
| `HelperText` | `string?` | `null` | 当 `ErrorText` 为空时显示在底部的辅助说明。 |
| `ErrorText` | `string?` | `null` | 校验错误文案（`role="alert"`），同时切换危险色边框。 |
| `Clearable` | `bool` | `false` | 非空且可编辑时在右侧显示 `44 × 44` 清空按钮。 |
| `Leading` | `Node?` | `null` | 输入框内部左侧前置图标或前缀节点。 |
| `Trailing` | `Node?` | `null` | 输入框内部右侧后置节点或单位后缀。 |
| `InputType` | `string?` | `null` | 原生输入类型提示（如 `"email"`、`"tel"`、`"password"`）。 |
| `Disabled` | `bool` | `false` | 禁用输入、清空按钮与聚焦。 |
| `ReadOnly` | `bool` | `false` | 设为只读（保留可选中复制，隐藏清空按钮）。 |
| `Id` | `string?` | `null` | 传递到底层 `<input>` 元素的可选 ID。 |
| `OnSubmit` | `Action<SubmitEvent>?` | `null` | 键盘提交时触发的回调。 |
| `Class` | `string?` | `null` | 合并到外层容器上的额外 Tailwind/Arc 工具类。 |
| `Ref` | `Ref<Element>?` | `null` | 指向底层 `<input>` 元素的引用。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `AwA.Arc.Mobile.TextArea`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string?` | `null` | 显示在多行编辑框上方的字段标题。 |
| `Value` | `string?` | `null` | 受控多行文本值。 |
| `DefaultValue` | `string` | `""` | 非受控初始文本值。 |
| `ValueChanged` | `Action<string>?` | `null` | 文本变化时触发的回调（设置 `MaxLength` 时自动截断）。 |
| `Placeholder` | `string?` | `null` | 内容为空时显示的占位文本。 |
| `Rows` | `int` | `4` | 可见行数，用于计算最小高度（`Max(44, Rows * 24 + 20)` px）。 |
| `MaxLength` | `int?` | `null` | 可选最大字符数限制，在输入时强制截断并配合 `ShowCount` 展示。 |
| `ShowCount` | `bool` | `false` | 是否在右下角显示 `已输入` 或 `已输入 / MaxLength` 实时计数。 |
| `ErrorText` | `string?` | `null` | 校验错误文案（`role="alert"`）并应用危险色边框。 |
| `Disabled` | `bool` | `false` | 禁用文本编辑并应用 `50%` 不透明度。 |
| `ReadOnly` | `bool` | `false` | 设为只读状态，保留可读性与选中能力。 |
| `Id` | `string?` | `null` | 传递到底层 `<textarea>` 元素的可选 ID。 |
| `Class` | `string?` | `null` | 合并到外层容器上的额外 Tailwind/Arc 工具类。 |
| `Ref` | `Ref<Element>?` | `null` | 指向底层 `<textarea>` 元素的引用。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `Searchbar`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string?` | `null` | 受控搜索关键词。 |
| `DefaultValue` | `string` | `""` | 非受控初始搜索关键词。 |
| `ValueChanged` | `Action<string>?` | `null` | 搜索关键词输入或清空时触发的回调。 |
| `OnSubmit` | `Action<string>?` | `null` | 按下回车提交搜索时触发的回调，传入当前关键词。 |
| `Placeholder` | `string` | `"Search"` | 搜索框占位提示及 `aria-label`。 |
| `ShowCancelButton` | `bool` | `false` | 是否在搜索胶囊右侧显示 `44 px` 取消按钮。 |
| `CancelLabel` | `string` | `"Cancel"` | 取消按钮的显示文本。 |
| `OnCancel` | `Action?` | `null` | 点击取消按钮清空输入后触发的回调。 |
| `Clearable` | `bool` | `true` | 非空时是否在右侧显示 `44 × 44` 清空按钮。 |
| `Disabled` | `bool` | `false` | 禁用搜索输入、清空按钮与取消按钮。 |
| `Class` | `string?` | `null` | 合并到搜索栏根元素上的额外 Tailwind/Arc 工具类。 |
| `Ref` | `Ref<Element>?` | `null` | 指向底层搜索 `<input>` 元素的引用。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `PinInput`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Length` | `int` | `6` | 数字验证码位数（自动钳制在 `1` 至 `12` 之间）。 |
| `Value` | `string?` | `null` | 受控纯数字 PIN 字符串（自动过滤非数字字符）。 |
| `DefaultValue` | `string` | `""` | 非受控初始 PIN 字符串。 |
| `ValueChanged` | `Action<string>?` | `null` | 输入、粘贴或删除数字时触发的回调。 |
| `OnComplete` | `Action<string>?` | `null` | 输入满 `Length` 位数字时触发的完成回调。 |
| `Masked` | `bool` | `false` | 为 `true` 时使用 `InputType="password"` 掩码显示每位输入。 |
| `Disabled` | `bool` | `false` | 禁用所有数字格输入。 |
| `Invalid` | `bool` | `false` | 应用危险色边框、`aria-invalid="true"`，并在填满时触发 `HapticKind.Error`。 |
| `Class` | `string?` | `null` | 合并到分组根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

### `TextEditMenu`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Open` | `bool?` | `null` | 受控显示状态。 |
| `DefaultOpen` | `bool` | `false` | 非受控初始显示状态。 |
| `OpenChanged` | `Action<bool>?` | `null` | 显示状态变化时触发的回调。 |
| `X` | `double` | `0` | 悬浮菜单水平 `left` 坐标（px）。 |
| `Y` | `double` | `0` | 悬浮菜单垂直 `top` 坐标（px）。 |
| `CanCut` | `bool` | `true` | 为 `true` 时显示 `Cut` 剪切按钮。 |
| `CanCopy` | `bool` | `true` | 为 `true` 时显示 `Copy` 复制按钮。 |
| `CanPaste` | `bool` | `true` | 为 `true` 时显示 `Paste` 粘贴按钮。 |
| `CanSelectAll` | `bool` | `true` | 为 `true` 时显示 `Select All` 全选按钮。 |
| `OnAction` | `Action<TextEditMenuAction>?` | `null` | 点击任意菜单项时触发的回调（随后自动关闭菜单）。 |
| `Class` | `string?` | `null` | 合并到悬浮胶囊上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

## 配套类型

### `TextEditMenuAction`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Cut` | `0` | 剪切当前选中的文本（`"Cut"`）。 |
| `Copy` | `1` | 复制当前选中的文本（`"Copy"`）。 |
| `Paste` | `2` | 在光标处粘贴剪贴板文本（`"Paste"`）。 |
| `SelectAll` | `3` | 全选当前输入框内的全部文本（`"Select All"`）。 |

### `ITextEditMenuPlatform` 与 `TextEditMenuPresenter`

| 成员 | 类型 | 说明 |
| --- | --- | --- |
| `TextEditMenuPresenter.Platform` | `ITextEditMenuPlatform?` | 可选原生平台桥接（如 iOS `UIEditMenuInteraction`），供 `TryShowPlatform` / `HidePlatform` 调用。 |
| `ITextEditMenuPlatform.TryShow(Element, double, double)` | `bool` | 尝试在 `(x, y)` 处弹出原生文本操作菜单，成功接管返回 `true`。 |
| `ITextEditMenuPlatform.Hide(Element)` | `void` | 隐藏指定元素当前展示的原生文本编辑菜单。 |

## 相关组件

- [触控操作按钮](/arc/mobile-actions)：常与移动端表单输入框搭配的 `Button` 与 `IconButton`。
- [选择与滚轮](/arc/mobile-selection)：用于非文本类表单项的 `Picker`、`Switch`、`Checkbox` 与 `WheelPicker`。
- [壳层与导航](/arc/mobile-shell)：通过 `Page.KeyboardSource`（`KeyboardInsetSource`）防止软键盘遮挡底部输入框。
- [输入框](/arc/input) / [验证码输入](/arc/otp-input)：`AwAUI.Arc` 中的通用文本与验证码控件。

## 源码

- `src/AwA.Arc.Mobile/TextFields/TextField.cs`
- `src/AwA.Arc.Mobile/TextFields/TextArea.cs`
- `src/AwA.Arc.Mobile/TextFields/Searchbar.cs`
- `src/AwA.Arc.Mobile/TextFields/PinInput.cs`
- `src/AwA.Arc.Mobile/TextFields/TextEditMenu.cs`
- NuGet 包：`AwAUI.Arc.Mobile`
