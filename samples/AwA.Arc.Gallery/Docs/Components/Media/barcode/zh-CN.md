---
title: "一维条形码"
summary: "零第三方依赖的 1D 线性条形码渲染器（支持 Code 128、Code 39、EAN-13/8、UPC-A、ITF、Codabar），基于矢量 DrawingSurface 绘制并支持 SVG 与 PNG 导出。"
---

<Demo name="Linear barcode symbologies" />

## 何时使用

`Barcode` 基于 AwAUI 的保留式矢量 `DrawingSurface` 对一维线性条形码进行编码与渲染，不依赖任何原生或第三方编解码库。它支持 Code 128 B/C 字符集自动切换、零售码校验位自动计算与校验、可选的人眼可读文本、生命周期状态遮罩，以及纯 .NET 的 SVG 与 PNG 导出。

- **仓储、收货与物流面单**：使用 `Code128` 或 `Itf` 预览或打印 SKU、托盘和运单条码，并直接从 .NET 导出矢量 SVG 或无损位图。
- **零售收银与库存盘点界面**：渲染 `Ean13`、`Ean8` 或 `UpcA` 商品条码；省略末尾校验位时会自动计算并补全。
- **医疗、图书与样品标签**：生成 `Codabar` 或 `Code39` 编号，并在下方对齐展示可读序列号。
- **票务与核销凭证**：在异步拉取或刷新条码令牌时，配合 `Status`（`Loading`、`Expired`、`Scanned`、`Error`）与 `OnRefresh` 展示状态反馈。

## 何时不用

- **承载网址、Wi-Fi 配网或双因素认证密钥**：请使用[二维码](/arc/qr-code)，它支持 ISO/IEC 18004 纠错与大容量 UTF-8 文本编码。
- **电子元件或药品小尺寸方形二维标签**：请使用 [Data Matrix](/arc/data-matrix)，更适合紧凑面积下的 ISO/IEC 16022 ECC 200 编码。
- **采集硬件扫码枪或键盘口突发输入**：请使用[条码扫码输入](/arc/barcode-scanner-input)来识别、校验与去重扫码结果。
- **供用户在同一设备上复制的序列号**：如果用户是复制粘贴而非光学扫码，请使用[复制按钮](/arc/copy-button)。

## 用法

安装 `AwAUI.Arc.QrCode`，并在应用启动时注册 Arc 主题令牌与条码/二维码控件：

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

<div class="flex flex-wrap items-center gap-6">
    <Barcode Value="AWA-ARC-2026"
             Symbology="BarcodeSymbology.Code128"
             Width="240"
             Height="82"
             AccessibleLabel="运单条形码 AWA-ARC-2026" />

    <Barcode Value="400638133393"
             Symbology="BarcodeSymbology.Ean13"
             Width="220"
             Height="82"
             TextAlignment="BarcodeTextAlignment.Center" />
</div>
```

### C# 编程创建与导出

调用 `EncodeCurrent()` 获取编码结果与校验信息，调用 `ToSvg()` 生成与分辨率无关的矢量 SVG，或调用 `ToPng()` 导出纯 .NET 生成的 PNG 字节数组用于热敏打印、PDF 生成或文件下载：

```csharp
using AwA.Arc.Barcode;
using AwA.Arc.QrCode;

var barcode = new Barcode
{
    Value = "AWA-ARC-2026",
    Symbology = BarcodeSymbology.Code128,
    Width = 260f,
    Height = 84f,
    ShowText = true,
    TextAlignment = BarcodeTextAlignment.Center,
    TextScale = 1.0f,
};

BarcodeEncodeResult result = barcode.EncodeCurrent();
string? svg = barcode.ToSvg();
byte[]? png = barcode.ToPng();
```

### 结构与变体

- **矢量条码画布**：由 `DrawingSurface` 渲染，宽度钳制在 `96–960` 逻辑像素，高度钳制在 `32–360` 逻辑像素；左右两侧保留 `QuietZoneModules`（`0–64`，默认 `10`）模块宽度的静区，确保光学扫码枪稳定识别起止边界。
- **人眼可读文本**：当 `ShowText` 为 `true` 且 `Status` 为 `Active` 时显示在条码下方。可通过 `Text` 覆盖默认的 `DisplayText`，通过 `TextAlignment`（`Left`、`Center`、`Right`）设置对齐方式，并通过 `TextScale`（`0.6–2.0`）调节字号比例。
- **容器外框（`Variant`）**：`Bordered`（默认）将条码包裹在圆角 Arc 卡片中（`bg-surface`、`border-border`、`shadow-resting`）；`Borderless` 仅渲染条码画布与可选文本。
- **配色方案（`ColorScheme`）**：`Scannable`（默认）在浅色与深色主题下都保持 `#0F172A` 深色条纹配 `#FFFFFF` 纯白底色，避免深色主题反色导致扫码设备无法读取；`Adaptive` 则跟随当前主题的 `Foreground` 和 `Surface` 令牌（也可通过 `ForegroundColor` / `BackgroundColor` 自定义）。

### 生命周期状态

当 `Value` 不符合当前码制规范时（例如为 `Ean13` 传入非数字字符或校验位错误），`Barcode` 会自动进入 `QrCodeStatus.Error` 并显示编码器的错误说明（除非显式设置了 `ErrorMessage`）。将 `Status` 设为 `Loading`、`Scanned`、`Expired` 或 `Error` 时，画布上方会叠加半透明高对比度状态遮罩；若同时提供了 `OnRefresh`，错误或过期状态会显示 **Retry** 按钮。

### 组合与外壳属性

`Barcode` 支持 AwAUI 的通用组合属性：`Class` 会通过 `TailwindMerge.Cn` 合并到根节点，`Rest` 会将未匹配属性透传到根元素。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`Barcode` 绘制静态锐利的矢量条纹，不运行持续帧循环。当 `Value`、码制、尺寸或主题令牌变化时，条宽与静区会立即重算并重绘，不受 `ArcThemeManager.MotionLevel` 影响。

## 无障碍与键盘

- **语义标签**：`Barcode` 会使用 `AccessibleLabel` 设置根元素的 `aria-label`；未指定时回退为 `"{Symbology} barcode {labelText}"`，让读屏软件播报业务含义而非空白图形。
- **可聚焦的重试按钮**：在 `Active` 状态下控件不占用 Tab 焦点；当 `Status` 显示错误或过期遮罩且设置了 `OnRefresh` 时，**Retry** 按钮作为原生 `<button type="button">` 进入焦点顺序，可用 `Enter` 或 `Space` 激活。

## 响应式与性能

- **零逐帧重建开销**：编码后的模块数组与绘制签名会在构建之间缓存；`PaintBarcode` 会将相邻的黑色模块合并为矩形跨度，并通过 `[ThreadStatic]` 缓冲配合 `DrawingContext.FillRects` 批量绘制。
- **安全尺寸钳制**：`Width` 限制在 `96–960` px、`Height` 限制在 `32–360` px，确保小尺寸下条宽与光学可扫性不丢失。

## API 参考

`Barcode` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | 供辅助技术播报的无障碍标签，默认回退为 `"{Symbology} barcode {labelText}"`。 |
| `BackgroundColor` | `Color?` | `null` | 自定义条码背景色，优先级高于 `ColorScheme`。 |
| `ColorScheme` | `QrColorScheme` | `QrColorScheme.Scannable` | 选择高对比度 `Scannable`（深色条配纯白底）或跟随主题的 `Adaptive`。 |
| `ErrorMessage` | `string?` | `null` | 处于 `Error` 状态或编码失败时显示在遮罩中的自定义提示文本。 |
| `ForegroundColor` | `Color?` | `null` | 自定义条纹颜色，优先级高于 `ColorScheme`。 |
| `Height` | `float` | `84` | 绘图表面高度（设备无关像素，钳制范围 `32–360`）。 |
| `QuietZoneModules` | `int` | `10` | 条码左右两侧的静区模块数（钳制范围 `0–64`）。 |
| `ShowText` | `bool` | `true` | 在激活状态下是否在条码下方显示人眼可读文本。 |
| `Status` | `QrCodeStatus` | `QrCodeStatus.Active` | 控制条码展示或状态遮罩的生命周期状态。 |
| `Symbology` | `BarcodeSymbology` | `BarcodeSymbology.Code128` | 用于编码 `Value` 的一维条码码制。 |
| `Text` | `string?` | `null` | 条码下方可读文本的覆盖值，默认使用 `BarcodeData.DisplayText`。 |
| `TextAlignment` | `BarcodeTextAlignment` | `BarcodeTextAlignment.Center` | 条码下方可读文本的水平对齐方式。 |
| `TextScale` | `float` | `1` | 下方可读文本的字号缩放倍数（钳制范围 `0.6–2.0`）。 |
| `Value` | `string?` | `null` | 待编码的字符串载荷（EAN/UPC 省略末尾校验位时自动计算）。 |
| `Variant` | `QrCodeVariant` | `QrCodeVariant.Bordered` | 外观变体（`Bordered` 卡片边框或 `Borderless` 无边框）。 |
| `Width` | `float` | `260` | 绘图表面宽度（设备无关像素，钳制范围 `96–960`）。 |
| `OnRefresh` | `Action?` | `null` | 点击错误或过期遮罩上的 **Retry** 按钮时触发的回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

`Barcode` 的公开方法：

| 方法 | 返回值 | 说明 |
| --- | --- | --- |
| `EncodeCurrent()` | `BarcodeEncodeResult` | 使用当前 `Symbology` 对 `Value` 编码并返回条码数据或错误信息。 |
| `ToSvg(BarcodeSvgOptions? options = null)` | `string?` | 将当前条码导出为 SVG 文档字符串；空值或非法时返回 `null`。 |
| `ToPng(BarcodePngOptions? options = null)` | `byte[]?` | 将当前条码导出为纯 .NET PNG 字节数组；空值或非法时返回 `null`。 |

## 配套类型

### `BarcodeSymbology`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Code128` | `0` | Code 128 自动在 Code Set B 与 Code Set C 间切换（ISO/IEC 15417）。 |
| `Code128B` | `1` | Code 128 Code Set B（ASCII 32–127）。 |
| `Code128C` | `2` | Code 128 Code Set C（偶数位纯数字双位压缩编码）。 |
| `Code39` | `3` | Code 39 字母数字码（ISO/IEC 16388）。 |
| `Ean13` | `4` | EAN-13 零售条形码（输入 12 位自动补校验位，13 位则校验）。 |
| `Ean8` | `5` | EAN-8 紧凑零售条形码（输入 7 位自动补校验位，8 位则校验）。 |
| `UpcA` | `6` | UPC-A 北美零售条形码（输入 11 位自动补校验位，12 位则校验）。 |
| `Itf` | `7` | 交叉 25 码（偶数位数字，ISO/IEC 16390）。 |
| `Codabar` | `8` | 库德巴码（数字及 `- $ : / . +`，可选 A–D 起止符）。 |

### `BarcodeTextAlignment`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Left` | `0` | 将条码下方可读文本左对齐。 |
| `Center` | `1` | 将条码下方可读文本居中对齐（默认）。 |
| `Right` | `2` | 将条码下方可读文本右对齐。 |

### `QrCodeStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Active` | `0` | 正常绘制可扫描条码，不显示遮罩。 |
| `Loading` | `1` | 显示加载中遮罩，提示条码内容正在获取。 |
| `Expired` | `2` | 表示条码已过期，并显示可选刷新操作。 |
| `Scanned` | `3` | 显示已扫描确认遮罩。 |
| `Error` | `4` | 显示校验或编码失败提示，并支持可选重试按钮。 |

### `QrCodeVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Bordered` | `0` | 将条码包裹在带内边距、边框与静置阴影的 Arc 卡片容器内。 |
| `Borderless` | `1` | 仅渲染条码表面与可选文本，不带外层卡片边框。 |

### `QrColorScheme`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Scannable` | `0` | 在浅色与深色主题下均保持深色条纹配纯白底的高对比度。 |
| `Adaptive` | `1` | 跟随当前激活主题的 `Foreground` 与 `Surface` 令牌。 |

## 相关组件

- [条码扫码输入](/arc/barcode-scanner-input)：支持 HID 键盘口突发检测、前缀/后缀剥离、码制校验、重复防抖、相机集成与扫码历史的输入框。
- [二维码](/arc/qr-code)：零外部依赖的 ISO/IEC 18004 二维码（Version 1–40），支持模块形状定制、中心图标安全挖空与 SVG/PNG 导出。
- [Data Matrix](/arc/data-matrix)：适合精密零件与紧凑标签的 ISO/IEC 16022 ECC 200 二维条码生成器。
- [复制按钮](/arc/copy-button)：适合在同一设备上直接复制编号或令牌的触发按钮。

## 源码

- `src/AwA.Arc.QrCode/Barcode.cs`
- NuGet 包：`AwAUI.Arc.QrCode`
