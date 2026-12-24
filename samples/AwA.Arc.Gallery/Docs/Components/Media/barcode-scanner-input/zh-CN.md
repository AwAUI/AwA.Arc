---
title: "条码扫码输入"
summary: "支持 HID 键盘口高速突发检测、前缀/后缀剥离、码制校验、重复冷却窗口、相机接口挂接与扫码历史管理的条形码输入框。"
---

<Demo name="HID wedge & validated scanner input" />

## 何时使用

`BarcodeScannerInput` 用于采集来自 USB/蓝牙 HID 键盘口扫码枪、人工键盘输入、代码提交或可选平台相机接口（`IBarcodeCameraProvider`）的条码载荷。它能够将扫码枪的高速连续击键与人工输入区分开来，自动剥离控制前缀/后缀，执行码制校验位与自定义规则检查，并在冷却窗口内拦截重复误扫，同时维护可交互的扫码历史面板。

- **仓储拣货、入库与盘点工位**：接入以低于 `BurstThresholdMs`（默认 `50 ms`）间隔高速输入并以 `Enter` 或 `Tab` 结尾的 HID 扫码枪，自动将记录来源标记为 `BarcodeScanSource.Scanner`。
- **零售收银与核销台**：通过 `ExpectedSymbology`（基于 `BarcodeEncoder.TryEncode`）或自定义 `Validator` 拦截错误条码，并借助 `DuplicateCooldown` 防止连扫重复计费。
- **移动端或平板收货终端**：注入平台 `IBarcodeCameraProvider` 以启用内置相机扫码按钮，自动处理权限申请、超时控制与不支持设备上的平滑降级。
- **质检与复核台**：无需离开输入框即可在下方可折叠的历史列表中回看、重新选中或删除最近扫描的条码记录。

## 何时不用

- **在屏幕上生成并展示条形码或二维码图片**：请使用[一维条形码](/arc/barcode)、[二维码](/arc/qr-code)或 [Data Matrix](/arc/data-matrix)。
- **普通文本搜索或列表过滤**：请使用[搜索框](/arc/search-box)或[输入框](/arc/input)，它们不会拦截高速输入或执行重复冷却。
- **固定位数的验证码输入**：请使用[一次性验证码输入](/arc/otp-input)。

## 用法

安装 `AwAUI.Arc.QrCode`，并在应用启动时注册 Arc 主题令牌与二维码/条码控件：

```bash
dotnet add package AwAUI.Arc.QrCode
```

```csharp
ArcTheme.Register();
AwA.Arc.QrCode.ArcQrCodeControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Barcode
@using AwA.Arc.QrCode

<BarcodeScannerInput Class="w-full max-w-lg"
                     ExpectedSymbology="BarcodeSymbology.Code128"
                     Prefix="]C1"
                     TrimWhitespace="true"
                     ShowCameraButton="true"
                     ShowHistory="true"
                     Placeholder="扫描或输入 Code 128 后按回车..."
                     OnScan="@HandleAcceptedScan"
                     OnDuplicateScan="@HandleDuplicate"
                     OnInvalidScan="@HandleInvalid" />
```

### C# 编程使用

通过 `OnReady` 获取组件实例后，可调用 `SubmitScan`、`ProcessKey`、`TriggerCameraScanAsync`、`CancelCameraScan`、`SelectHistoryItem`、`RemoveHistoryItem` 与 `ClearHistory` 等命令式方法：

```csharp
using AwA.Arc.Barcode;
using AwA.Arc.QrCode;

var scanner = new BarcodeScannerInput
{
    ExpectedSymbology = BarcodeSymbology.Ean13,
    DuplicateCooldown = TimeSpan.FromSeconds(2),
    Validator = code => code.StartsWith("400", StringComparison.Ordinal) ? null : "条码需以 400 开头。",
    OnScan = record => AcceptItem(record.Value, record.Source),
    OnDuplicateScan = record => WarnDuplicate(record.Value),
    OnInvalidScan = record => ShowError(record.ErrorMessage),
    OnReady = ctrl => _scanner = ctrl,
};
```

### 突发识别与清洗管线

1. **前缀/后缀剥离与空白修剪**：首先移除配置的 `Prefix`（如 GS1-128 AIM 标识符 `"]C1"`）与 `Suffix`（如 `"\r\n"`），当 `TrimWhitespace` 为 `true` 时再裁剪首尾空白字符。
2. **HID 扫码枪突发判定**：`ProcessKey` 记录每次按键的时间间隔。当连续字符数不少于 `MinScanLength`（默认 `4`）且间隔不超过 `BurstThresholdMs`（默认 `50 ms`）并以 `Enter` 或 `Tab` 结束时，记录来源会标记为 `BarcodeScanSource.Scanner`；常规速度输入则标记为 `Keyboard`。
3. **规则校验**：空值、`ExpectedSymbology` 编码或校验位错误，以及 `Validator` 返回非空错误文本，均会记录为 `BarcodeScanStatus.Invalid` 并触发 `OnInvalidScan`。
4. **重复扫描冷却**：在 `DuplicateCooldown`（默认 `2s`，设为 `TimeSpan.Zero` 可关闭）窗口内重复扫入相同的有效条码时，会记录为 `BarcodeScanStatus.Duplicate` 并触发 `OnDuplicateScan`。

### 相机扫码集成

当 `ShowCameraButton` 为 `true` 时，点击相机按钮会调用 `TriggerCameraScanAsync()`。若未配置 `CameraProvider` 或其 `IsSupported` 为 `false`，`CameraState` 会优雅进入 `BarcodeCameraState.Unsupported` 并给出提示。若设备支持，则会依次请求相机权限、在 `CameraTimeout`（默认 `15s`）内扫描解码，并通过 `SubmitScan(..., BarcodeScanSource.Camera)` 进入同一校验管线。

### 状态表现

- **禁用（`Disabled`）**：禁用文本输入、提交按钮、相机触发器与历史记录交互。
- **实时状态提示**：状态栏（`role="status"`、`aria-live="polite"`）会原地展示扫码成功、重复忽略、校验失败或相机权限/超时提示，不会引起外层布局跳动。

### 组合与外壳属性

`BarcodeScannerInput` 支持 `Class`（通过 `TailwindMerge.Cn` 合并至根节点）、`Rest`（透传至根元素）、`Value` / `ValueChanged` 受控与非受控文本绑定，以及用于测试时序的 `Clock` 委托。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

成功、重复与无效状态提示之间即时切换，不附加弹性位移动画，确保仓储与收银高频连扫场景在任意 `ArcThemeManager.MotionLevel` 设置下都干脆响应。

## 无障碍与键盘

- **礼貌实时区域播报**：状态栏带有 `role="status"` 与 `aria-live="polite"`，屏幕阅读器会在不打断输入的前提下播报扫码结果、重复拦截、校验错误与相机权限状态。
- **ARIA 属性**：`AriaLabel` 用于设置输入框的 `aria-label`；历史列表项通过 `aria-selected` 标记选中态，装饰性图标标记为 `aria-hidden`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Enter` / `Tab` | 结束 HID 扫码枪突发输入，或提交当前输入框中的条码进行校验。 |
| `Backspace` | 在手动输入或突发捕获过程中删除前一个字符。 |
| `Tab` / `Shift+Tab` | 在输入框、提交/相机按钮和历史记录列表项之间移动键盘焦点。 |

## API 参考

`BarcodeScannerInput` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | 扫码输入框的无障碍标签。 |
| `BurstThresholdMs` | `double` | `50` | 判定为 HID 扫码枪高速突发输入的最大击键间隔（毫秒）。 |
| `CameraProvider` | `IBarcodeCameraProvider?` | `null` | 可选的平台相机扫码服务实现。 |
| `CameraTimeout` | `TimeSpan` | `15s` | 单次相机扫码会话的超时时长。 |
| `Disabled` | `bool` | `false` | 禁用输入框、操作按钮与历史列表交互。 |
| `DuplicateCooldown` | `TimeSpan` | `2s` | 相同有效条码的去重冷却窗口（设为 `TimeSpan.Zero` 可禁用）。 |
| `ExpectedSymbology` | `BarcodeSymbology?` | `null` | 可选的期望码制，通过 `BarcodeEncoder.TryEncode` 校验字符集与校验位。 |
| `MaxHistoryItems` | `int` | `20` | `History` 列表中最多保留的扫码记录条数。 |
| `MinScanLength` | `int` | `4` | 将高速击键突发识别为 `Scanner` 所需的最少字符数。 |
| `Placeholder` | `string` | `"Scan or type barcode..."` | 扫码输入框内的占位提示文本。 |
| `Prefix` | `string?` | `null` | 从原始扫码字符串开头剥离的前缀（如 `"]C1"`）。 |
| `ShowCameraButton` | `bool` | `true` | 是否在输入框旁显示相机扫码触发按钮。 |
| `ShowHistory` | `bool` | `true` | 是否在输入框下方显示可交互的扫码历史面板。 |
| `Suffix` | `string?` | `null` | 从原始扫码字符串末尾剥离的后缀（如 `"\r\n"`）。 |
| `TrimWhitespace` | `bool` | `true` | 校验与去重前是否自动修剪首尾空白字符。 |
| `Value` | `string?` | `null` | 受控输入文本；保留 `null` 则由组件内部维护非受控状态。 |
| `Clock` | `Func<DateTimeOffset>?` | `null` | 可选时钟委托，用于突发检测、去重冷却与历史时间戳。 |
| `OnDuplicateScan` | `Action<BarcodeScanRecord>?` | `null` | 在 `DuplicateCooldown` 窗口内扫入重复条码时触发。 |
| `OnHistorySelect` | `Action<BarcodeScanRecord>?` | `null` | 用户从扫码历史中选择一条记录时触发。 |
| `OnInvalidScan` | `Action<BarcodeScanRecord>?` | `null` | 扫码未能通过码制或自定义 `Validator` 校验时触发。 |
| `OnReady` | `Action<BarcodeScannerInput>?` | `null` | 组件挂载后触发一次，用于获取实例进行命令式控制或测试。 |
| `OnScan` | `Action<BarcodeScanRecord>?` | `null` | 有效且非重复的扫码被接收时触发。 |
| `Validator` | `Func<string, string?>?` | `null` | 可选自定义校验器，通过返回 `null`/空串，失败返回错误消息。 |
| `ValueChanged` | `Action<string>?` | `null` | 输入框文本发生变化时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `CameraState` | `BarcodeCameraState` | `Idle` | 只读的当前相机生命周期状态。 |
| `History` | `IReadOnlyList<BarcodeScanRecord>` | `[]` | 只读的扫码历史列表（最新记录排在最前）。 |
| `SelectedHistoryId` | `string?` | `null` | 只读的当前选中历史记录 ID。 |
| `StatusMessage` | `string?` | `null` | 只读的最新用户状态或错误提示文本。 |

## 配套类型

### `BarcodeCameraState`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 相机扫码处于空闲状态，可随时启动会话。 |
| `CheckingPermission` | `1` | 正在向系统请求或检查相机权限。 |
| `PermissionDenied` | `2` | 用户或系统策略拒绝了相机访问权限。 |
| `Scanning` | `3` | 相机预览与解码器正在持续扫描条码。 |
| `Timeout` | `4` | 超出 `CameraTimeout` 仍未识别到有效条码。 |
| `Unsupported` | `5` | 未配置 `CameraProvider` 或当前平台不支持相机扫码。 |
| `Error` | `6` | 相机硬件或扫码提供程序发生异常错误。 |

### `BarcodeScanRecord`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 分配给该条扫码记录的唯一标识符。 |
| `Value` | `string` | `—` | 经过前缀/后缀剥离与空白修剪后的规范化条码文本。 |
| `Timestamp` | `DateTimeOffset` | `—` | 本次扫码被处理时的时间戳。 |
| `Source` | `BarcodeScanSource` | `—` | 输入来源（`Keyboard`、`Scanner`、`Camera` 或 `Manual`）。 |
| `Status` | `BarcodeScanStatus` | `—` | 校验结果状态（`Accepted`、`Invalid` 或 `Duplicate`）。 |
| `ErrorMessage` | `string?` | `—` | 当 `Status` 不为 `Accepted` 时的错误或重复说明。 |
| `Symbology` | `BarcodeSymbology?` | `—` | 扫描时组件配置的期望条码码制。 |

### `BarcodeScanSource`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Keyboard` | `0` | 通过常规打字速度由键盘手动输入。 |
| `Scanner` | `1` | 通过 HID 键盘口高速突发击键特征识别为扫码枪输入。 |
| `Camera` | `2` | 通过 `IBarcodeCameraProvider` 相机扫码捕获。 |
| `Manual` | `3` | 通过代码调用 `SubmitScan` 或点击提交按钮提交。 |

### `BarcodeScanStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Accepted` | `0` | 条码通过校验且未命中重复冷却窗口。 |
| `Invalid` | `1` | 条码为空或未通过码制/自定义校验。 |
| `Duplicate` | `2` | 相同条码在 `DuplicateCooldown` 窗口内再次扫入而被拦截。 |

### `BarcodeSymbology`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Code128` | `0` | Code 128 自动在 Code Set B 与 Code Set C 间切换（ISO/IEC 15417）。 |
| `Code128B` | `1` | Code 128 Code Set B（ASCII 32–127）。 |
| `Code128C` | `2` | Code 128 Code Set C（偶数位纯数字双位压缩编码）。 |
| `Code39` | `3` | Code 39 字母数字码（ISO/IEC 16388）。 |
| `Ean13` | `4` | EAN-13 零售条形码（12 位自动计算校验位，13 位校验）。 |
| `Ean8` | `5` | EAN-8 紧凑零售条形码（7 位自动计算校验位，8 位校验）。 |
| `UpcA` | `6` | UPC-A 北美零售条形码（11 位自动计算校验位，12 位校验）。 |
| `Itf` | `7` | 交叉 25 码（偶数位数字，ISO/IEC 16390）。 |
| `Codabar` | `8` | 库德巴码（数字及 `- $ : / . +`，可选 A–D 起止符）。 |

## 相关组件

- [一维条形码](/arc/barcode)：在屏幕上绘制一维条形码并导出 SVG/PNG。
- [二维码](/arc/qr-code)：生成 ISO/IEC 18004 二维码用于跨设备扫码交接。
- [Data Matrix](/arc/data-matrix)：生成用于小标签与零件标识的 ECC 200 二维码。
- [搜索框](/arc/search-box)：不含扫码枪突发识别的常规搜索输入框。

## 源码

- `src/AwA.Arc.QrCode/BarcodeScannerInput.cs`
- NuGet 包：`AwAUI.Arc.QrCode`
