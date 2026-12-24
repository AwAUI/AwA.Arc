---
title: "二维码"
summary: "零第三方依赖的 ISO/IEC 18004 二维码（Version 1–40）控件，支持方块/圆角/圆点模块、定位角着色、中心图标安全挖空、状态遮罩、常用 Payload 构造器与 SVG/PNG 导出。"
---

<Demo name="Playground" />

## 何时使用

`QrCode` 在 AwAUI 的保留式矢量 `DrawingSurface` 上编码并绘制符合 ISO/IEC 18004 Model 2 标准的二维码（支持 Version 1–40），不依赖任何原生或第三方库。它会自动在 Numeric、Alphanumeric 和 UTF-8 Byte 分段间做最优编码，在容量允许时自动提升纠错等级，支持模块与定位角样式定制、中心图标安全挖空，并可导出矢量 SVG 与纯 .NET PNG 字节流。

- **扫码登录与设备配对**：配合 `Status`（`Loading`、`Expired`、`Scanned`、`Error`）与 `OnRefresh` 构建完整的会话二维码生命周期，支持原地刷新过期令牌。
- **双因素认证（`otpauth://`）与 Wi-Fi 配网**：借助 `AwA.Arc.Qr` 命名空间中的 `QrPayload.Totp`、`QrPayload.WiFi` 等辅助方法快速构造标准结构化载荷。
- **品牌门票、电子凭证与分享卡片**：定制 `ModuleShape`（`Square`、`Rounded`、`Dots`）、`FinderShape`、`FinderColor` 与 `CenterContent`，并默认开启 `BoostErrorCorrection` 保障扫码成功率。
- **离线导出流水线**：直接调用组件或 `QrMatrix` 的 `ToSvg()` / `ToPng()` 输出矢量图与位图，完全兼容 NativeAOT。

## 何时不用

- **用户在同一设备上直接复制粘贴的密钥或命令**：请使用[复制按钮](/arc/copy-button)或[代码块](/arc/code-block)。
- **零售或物流一维条形码（Code 128、EAN-13、UPC-A）**：请使用[一维条形码](/arc/barcode)。
- **极小印刷面积的电子元件或医药二维标签**：请使用 [Data Matrix](/arc/data-matrix)。
- **用户在应用内直接点击跳转的链接**：请使用[按钮](/arc/button)，无需额外设备扫码。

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
@using AwA.Arc.Qr
@using AwA.Arc.QrCode

<QrCode Value="https://awaui.com/docs"
        Size="188"
        ModuleShape="QrModuleShape.Rounded"
        FinderShape="QrFinderShape.Rounded"
        AccessibleLabel="AwAUI 文档二维码" />
```

### C# 编程使用

```csharp
using AwA.Arc.Qr;
using AwA.Arc.QrCode;

var qr = new QrCode
{
    Value = "https://awaui.com/docs",
    Size = 188f,
    ModuleShape = QrModuleShape.Rounded,
    FinderShape = QrFinderShape.Rounded,
    ErrorCorrectionLevel = QrErrorCorrectionLevel.Medium,
    AccessibleLabel = "AwAUI 文档二维码",
};

string? svg = qr.ToSvg();
byte[]? png = qr.ToPng();
```

## 示例

### 交互式 Payload 构造器、中心图标与 SVG 导出

使用 `AwA.Arc.Qr` 中的 `QrPayload`（`WiFi`、`Totp`、`MailTo`、`Phone`、`Sms`、`Geo`、`VCard`）生成标准格式载荷，通过 `CenterContent` 叠加中心品牌徽标，并调用 `ToSvg()` 导出纯矢量 SVG。

<Demo name="Interactive Payload Builder, Center Icon & SVG Export" />

```csharp
using AwA.Arc.Qr;

string wifi = QrPayload.WiFi("AwA-Studio", "arc-design-2026");
QrMatrix matrix = QrEncoder.Encode(wifi, QrErrorCorrectionLevel.High);
string svg = matrix.ToSvg(new QrSvgOptions { ModuleShape = QrModuleShape.Rounded });
```

### 模块形状、定位角着色与生命周期状态遮罩

通过 `ModuleShape` 切换数据点阵形态，使用 `FinderShape` 与 `FinderColor` 独立装点三个 7×7 定位角，或借助 `Status` 与 `OnRefresh` 驱动会话过期、重试与已扫描反馈。

<Demo name="Shapes, custom finder tint & lifecycle status overlays" />

### 结构与变体

- **卡片外框（`Variant`）**：`Bordered`（默认）将二维码包裹在圆角 Arc 卡片中（`rounded-panel`、`border-border`、`bg-surface`、`p-3`、`shadow-resting`）；`Borderless` 仅绘制码区与可选标题。
- **配色方案（`ColorScheme`）**：`Scannable`（默认）在亮色与暗色主题下都保持 `#0F172A` 深色模块配 `#FFFFFF` 纯白底面，确保手机相机稳定识别；`Adaptive` 跟随当前主题的 `Foreground` 和 `Surface` 令牌（也可通过 `ForegroundColor`、`BackgroundColor` 和 `FinderColor` 自定义）。
- **中心图标安全挖空（`CenterContent` 与 `IconScale`）**：传入 `CenterContent` 且 `BoostErrorCorrection` 为 `true`（默认）时，`QrCode` 会自动将纠错等级下限提升至 `QrErrorCorrectionLevel.High`（约 `30%` 容错），并在不破坏定位角、时序与格式信息的前提下挖空中心图标区域（`IconScale` 钳制在 `0.10–0.30`，默认 `0.22`）。
- **生命周期状态（`Status`）**：`Active` 正常显示二维码；`Loading`、`Scanned`、`Expired` 和 `Error` 会叠加高对比度半透明遮罩（`bg-surface/92`）。在 `Expired` 或 `Error` 状态下若提供了 `OnRefresh`，会渲染可点击的 **Refresh** / **Retry** 按钮；当编码内容超出 `MaxVersion` 容量上限时也会自动转入 `Error` 状态。

### 组合与外壳属性

`QrCode` 通过 `TailwindMerge.Cn` 将 `Class` 合并到根元素，并通过 `Rest` 转发未匹配属性。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`QrCode` 在保留式 `DrawingSurface` 上绘制静态矢量图形，不启用持续帧循环。无论 `ArcThemeManager.MotionLevel` 设置为何值，模块形状、定位角样式与状态遮罩均随属性或主题变更即时刷新。

## 无障碍与键盘

- **保护隐私的标签策略**：`QrCode` 绝不会自动把 `Value` 原文写入 `aria-label`，避免将双因素认证密钥（`otpauth://`）或登录令牌播报给屏幕阅读器。请始终通过 `AccessibleLabel` 提供业务语义描述。
- **键盘刷新操作**：在 `Active` 状态下控件不占用 Tab 焦点；当 `Expired` 或 `Error` 状态显示 **Refresh** / **Retry** `<button type="button">` 时，按钮进入 Tab 焦点顺序，并支持 `Enter` 或 `Space` 激活。

## 响应式与性能

- **矩阵缓存与防白缝对齐**：编码后的 `QrMatrix` 与绘制签名会在构建之间缓存；`Square` 模块采用微叠补偿（`+0.25`）绘制，在非整数 DPI 缩放下也不会出现发丝白缝。
- **尺寸钳制**：`Size` 钳制在 `64–640` 逻辑像素之间，`QuietZoneModules` 钳制在 `0–8` 个模块宽度之间。

## API 参考

`QrCode` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | 写入根元素 `aria-label` 的无障碍描述文本（不会自动暴露原始 `Value`）。 |
| `BackgroundColor` | `Color?` | `null` | 自定义背景底色与中心图标衬底色，优先级高于 `ColorScheme`。 |
| `BoostErrorCorrection` | `bool` | `true` | 容量有余时自动提升纠错等级；存在 `CenterContent` 时强制提升至 `High`。 |
| `Caption` | `string?` | `null` | 渲染在二维码下方的可选等宽说明文本。 |
| `CaptionAlignment` | `BarcodeTextAlignment` | `BarcodeTextAlignment.Center` | `Caption` 的水平对齐方式。 |
| `CaptionScale` | `float` | `1` | `Caption` 的字号缩放倍数（钳制范围 `0.6–2.0`）。 |
| `ColorScheme` | `QrColorScheme` | `QrColorScheme.Scannable` | 选择高对比度 `Scannable` 或跟随主题令牌的 `Adaptive` 配色。 |
| `ErrorCorrectionLevel` | `QrErrorCorrectionLevel` | `QrErrorCorrectionLevel.Medium` | ISO/IEC 18004 纠错等级（`Low`、`Medium`、`Quartile`、`High`）。 |
| `FinderColor` | `Color?` | `null` | 单独为三个 7×7 定位角图形指定的自定义颜色。 |
| `FinderShape` | `QrFinderShape` | `QrFinderShape.Auto` | 三个角部定位眼的几何形状（`Auto`、`Square`、`Rounded`、`Circle`）。 |
| `ForegroundColor` | `Color?` | `null` | 自定义数据模块前景色（未指定 `FinderColor` 时也用于定位角）。 |
| `IconScale` | `double` | `0.22` | 中心 `CenterContent` 徽标相对码区边长的比例（钳制范围 `0.10–0.30`）。 |
| `MaxVersion` | `int` | `40` | 允许编码的最大 ISO/IEC 18004 二维码版本（`1–40`）。 |
| `MinVersion` | `int` | `1` | 强制使用的最小 ISO/IEC 18004 二维码版本（`1–40`）。 |
| `ModuleShape` | `QrModuleShape` | `QrModuleShape.Square` | 数据模块几何形态（`Square`、`Rounded`、`Dots`）。 |
| `QuietZoneModules` | `int` | `4` | 二维码四周的静区留白宽度（以模块数计，钳制范围 `0–8`）。 |
| `Size` | `float` | `180` | 方形二维码尺寸（设备无关像素，钳制范围 `64–640`）。 |
| `Status` | `QrCodeStatus` | `QrCodeStatus.Active` | 控制正常展示或显示状态遮罩的生命周期状态。 |
| `Value` | `string?` | `null` | 要编码的文本、URI 或结构化 `QrPayload` 字符串。 |
| `Variant` | `QrCodeVariant` | `QrCodeVariant.Bordered` | 外框样式（`Bordered` 卡片边框或 `Borderless` 无边框）。 |
| `CenterContent` | `Node?` | `null` | 当 `Status` 为 `Active` 时居中叠加在挖空区域的图标或徽标节点。 |
| `OnRefresh` | `Action?` | `null` | 用户点击 `Expired` 或 `Error` 遮罩上的 **Refresh** / **Retry** 按钮时触发的回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

`QrCode` 的公开方法：

| 方法 | 返回值 | 说明 |
| --- | --- | --- |
| `EncodeCurrent()` | `QrEncodeResult` | 按生效纠错等级与版本范围编码 `Value`，返回矩阵或错误结果。 |
| `ToSvg()` | `string?` | 将当前二维码（含模块/定位角形状与颜色）导出为 SVG 字符串，无效时返回 `null`。 |
| `ToPng(QrPngOptions? options = null)` | `byte[]?` | 将当前二维码导出为纯 .NET PNG 字节数组，无效时返回 `null`。 |

## 配套类型

### `BarcodeTextAlignment`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Left` | `0` | 将 `Caption` 左对齐至二维码画布边缘。 |
| `Center` | `1` | 将 `Caption` 居中对齐在二维码下方（默认）。 |
| `Right` | `2` | 将 `Caption` 右对齐至二维码画布边缘。 |

### `QrCodeStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Active` | `0` | 正常展示可扫描的二维码，不显示遮罩。 |
| `Loading` | `1` | 显示加载中遮罩，提示正在生成二维码令牌。 |
| `Expired` | `2` | 表示会话二维码已过期，并显示可选的 **Refresh** 刷新按钮。 |
| `Scanned` | `3` | 显示已扫描确认遮罩。 |
| `Error` | `4` | 表示编码失败或状态异常，并显示可选的 **Retry** 重试按钮。 |

### `QrCodeVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Bordered` | `0` | 将二维码包裹在带内边距、边框与静置阴影的 Arc 卡片内。 |
| `Borderless` | `1` | 仅绘制二维码画布与可选说明文字，不带外层卡片边框。 |

### `QrColorScheme`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Scannable` | `0` | 在亮色与暗色主题下均固定高对比度深色模块配纯白底色。 |
| `Adaptive` | `1` | 跟随当前激活主题的 `Foreground` 与 `Surface` 令牌。 |

### `QrErrorCorrectionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Low` | `0` | 约可恢复 7% 的码字损伤。 |
| `Medium` | `1` | 约可恢复 15% 的码字损伤（默认）。 |
| `Quartile` | `2` | 约可恢复 25% 的码字损伤。 |
| `High` | `3` | 约可恢复 30% 的码字损伤；在存在 `CenterContent` 且 `BoostErrorCorrection` 为 `true` 时自动强制启用。 |

### `QrFinderShape`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | 自动匹配当前 `ModuleShape` 的几何风格。 |
| `Square` | `1` | 锐利直角的 7×7 角部定位框。 |
| `Rounded` | `2` | 圆润倒角的同心角部定位框。 |
| `Circle` | `3` | 同心圆环形的角部定位框。 |

### `QrModuleShape`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Square` | `0` | 像素微叠对齐的锐利方块模块，在高 DPI 屏幕下不留白缝（默认）。 |
| `Rounded` | `1` | 带圆角的独立矩形模块。 |
| `Dots` | `2` | 保持光学扫码对比度的圆形点阵模块。 |

## 相关组件

- [一维条形码](/arc/barcode)：零依赖一维线性条形码渲染器（Code 128、Code 39、EAN-13/8、UPC-A、ITF、Codabar）。
- [Data Matrix](/arc/data-matrix)：紧凑型 ISO/IEC 16022 ECC 200 二维条码生成器。
- [条码扫码输入](/arc/barcode-scanner-input)：支持 HID 突发捕获、码制校验与扫码历史的输入框。
- [复制按钮](/arc/copy-button)：同一设备上的一键剪贴板复制按钮。
- [代码块](/arc/code-block)：带语法高亮与复制能力的密钥或命令展示框。

## 源码

- `src/AwA.Arc.QrCode/QrCode.cs`
- NuGet 包：`AwAUI.Arc.QrCode`
