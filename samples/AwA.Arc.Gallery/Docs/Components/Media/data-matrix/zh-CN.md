---
title: "Data Matrix 二维码"
summary: "符合 ISO/IEC 16022 (ECC 200) 标准的二维矩阵条码生成器，基于保留式矢量 DrawingSurface 渲染，支持静区、说明文本与 SVG/PNG 导出。"
---

<Demo name="ECC 200 Data Matrix" />

## 何时使用

`DataMatrix` 使用 AwAUI 的保留式矢量 `DrawingSurface` 编码并渲染符合 ISO/IEC 16022 ECC 200 标准的二维矩阵条码。凭借内置的 Reed–Solomon 纠错编码与高识别率 L 形定位边，它在极小印刷面积下依然可靠可读，并可通过纯 .NET 零依赖导出为矢量 SVG 或 PNG。

- **电子元件、PCB 与精密零件追溯标签**：在小尺寸硬件铭牌中编码序列号与批次号（如 `LOT-2026-12-A09`）。
- **医药追溯与医疗器械 UDI 标识**：生成符合规范的 ECC 200 图形，支持可配置的静区（`QuietZoneModules`）与可读说明 `Caption`。
- **物流分拣与邮政标签**：通过 `QrColorScheme.Scannable` 在明暗主题下均保持高对比度，或在装饰性展示中使用跟随主题的 `Adaptive` 配色。
- **离线文档与标签导出流水线**：无需原生图像库依赖即可直接调用 `ToSvg()` 或 `ToPng()` 输出印刷或归档素材。

## 何时不用

- **面向手机端扫码且需要中心图标、圆点模块或 Wi-Fi/TOTP 构造器的场景**：请使用[二维码](/arc/qr-code)，它支持 `ModuleShape`、`FinderShape`、`CenterContent` 挖空以及结构化 `QrPayload`。
- **传统零售或仓储一维条形码（EAN-13、UPC-A、Code 128）**：请使用[一维条形码](/arc/barcode)。
- **接收物理扫码枪输入并校验数据**：请使用[条码扫码输入](/arc/barcode-scanner-input)。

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

<div class="flex flex-wrap items-center gap-6">
    <DataMatrix Value="LOT-2026-12-A09"
                Size="136"
                QuietZoneModules="2"
                Caption="LOT-2026-12-A09"
                AccessibleLabel="批次号 Data Matrix LOT-2026-12-A09" />

    <DataMatrix Value="https://awaui.com/arc"
                Size="136"
                ColorScheme="QrColorScheme.Adaptive"
                Caption="Adaptive theme"
                CaptionAlignment="BarcodeTextAlignment.Center" />
</div>
```

### C# 编程创建与导出

调用 `EncodeCurrent()` 获取编码后的 `DataMatrixSymbol`，或直接通过 `ToSvg()` 与 `ToPng()` 导出结果：

```csharp
using AwA.Arc.QrCode;

var matrix = new DataMatrix
{
    Value = "LOT-2026-12-A09",
    Size = 160f,
    QuietZoneModules = 2,
    Caption = "LOT-2026-12-A09",
};

var encoded = matrix.EncodeCurrent();
string? svg = matrix.ToSvg();
byte[]? png = matrix.ToPng();
```

### 结构与变体

- **方形矩阵画布**：由 `DrawingSurface` 绘制，尺寸由 `Size` 控制（钳制在 `64–640` 逻辑像素），四周留有 `QuietZoneModules`（`0–16`，默认 `2`）个模块宽度的静区以保护 L 形定位边框。
- **外框样式（`Variant`）**：`Bordered`（默认）为二维码包裹带边框与阴影的 Arc 卡片；`Borderless` 仅渲染码区与可选说明文字。
- **配色方案（`ColorScheme`）**：`Scannable`（默认）在浅色与深色主题下都固定为 `#0F172A` 深色模块配 `#FFFFFF` 白色底面；`Adaptive` 跟随主题 `Foreground` 与 `Surface` 令牌（也可通过 `ForegroundColor` / `BackgroundColor` 覆盖）。
- **说明文字**：当设置 `Caption` 时以等宽字体显示在矩阵下方，支持 `CaptionAlignment`（`Left`、`Center`、`Right`）与 `CaptionScale`（`0.6–2.0`）。

### 生命周期状态

当 `Value` 无法编码或 `Status` 被设为 `Loading`、`Expired`、`Scanned`、`Error` 时，`DataMatrix` 会在矩阵区域上方呈现状态遮罩；若配置了 `OnRefresh`，错误与过期态会提供可点击的 **Retry** 按钮。

### 组合与外壳属性

`DataMatrix` 通过 `TailwindMerge.Cn` 将 `Class` 合并到根节点，并通过 `Rest` 透传未匹配的 HTML/UI 属性。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`DataMatrix` 绘制静态锐利的矢量点阵，不使用持续动画计时器。当 `Value`、`Size`、`QuietZoneModules` 或主题令牌变更时即刻重绘，不受 `ArcThemeManager.MotionLevel` 影响。

## 无障碍与键盘

- **ARIA 属性**：`AccessibleLabel` 会写入根元素的 `aria-label`，向读屏软件清楚说明该码代表的批次号、序列号或资产标识。
- **可聚焦的重试触发器**：在 `Active` 状态下不参与 Tab 焦点导航；当处于显示刷新按钮的错误或过期状态时，按钮作为原生 `<button type="button">` 进入焦点顺序，可通过 `Enter` 或 `Space` 激活。

## 响应式与性能

- **编码与绘制缓存**：已编码的 `DataMatrixSymbol` 与绘制签名会在构建周期之间缓存；`Size` 钳制在 `64–640` px 之间以确保模块对比度与扫码识读率。
- **纯 .NET 零依赖导出**：`ToSvg()` 与 `ToPng()` 可在无原生图形库环境下离线执行。

## API 参考

`DataMatrix` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | 写入根元素 `aria-label` 的无障碍描述文本。 |
| `BackgroundColor` | `Color?` | `null` | 自定义背景色，优先级高于 `ColorScheme`。 |
| `Caption` | `string?` | `null` | 显示在二维矩阵下方的可选可读说明文字。 |
| `CaptionAlignment` | `BarcodeTextAlignment` | `BarcodeTextAlignment.Center` | `Caption` 在符号下方的水平对齐方式。 |
| `CaptionScale` | `float` | `1` | `Caption` 字号的缩放倍数（钳制范围 `0.6–2.0`）。 |
| `ColorScheme` | `QrColorScheme` | `QrColorScheme.Scannable` | 选择高对比度 `Scannable` 或跟随主题的 `Adaptive` 配色方案。 |
| `ErrorMessage` | `string?` | `null` | 处于 `Error` 状态或编码失败时在遮罩中显示的错误提示。 |
| `ForegroundColor` | `Color?` | `null` | 自定义前景色模块颜色，优先级高于 `ColorScheme`。 |
| `QuietZoneModules` | `int` | `2` | 静区边框厚度（以模块数计量，钳制范围 `0–16`）。 |
| `Size` | `float` | `160` | 方形符号的逻辑像素尺寸（钳制范围 `64–640`）。 |
| `Status` | `QrCodeStatus` | `QrCodeStatus.Active` | 控制正常渲染或显示状态遮罩的生命周期状态。 |
| `Value` | `string?` | `null` | 编码进 ECC 200 Data Matrix 符号的文本载荷。 |
| `Variant` | `QrCodeVariant` | `QrCodeVariant.Bordered` | 外观变体（`Bordered` 卡片边框或 `Borderless` 无边框）。 |
| `OnRefresh` | `Action?` | `null` | 点击错误或过期遮罩内 **Retry** 按钮时触发的回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

`DataMatrix` 的公开方法：

| 方法 | 返回值 | 说明 |
| --- | --- | --- |
| `EncodeCurrent()` | `DataMatrixEncodeResult` | 将当前 `Value` 编码为 ECC 200 `DataMatrixSymbol` 或返回错误信息。 |
| `ToSvg(DataMatrixSvgOptions? options = null)` | `string?` | 将符号导出为 SVG 字符串；空值或非法时返回 `null`。 |
| `ToPng(DataMatrixPngOptions? options = null)` | `byte[]?` | 将符号导出为纯 .NET PNG 字节数组；空值或非法时返回 `null`。 |

## 配套类型

### `BarcodeTextAlignment`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Left` | `0` | 将下方说明文本左对齐。 |
| `Center` | `1` | 将下方说明文本居中对齐（默认）。 |
| `Right` | `2` | 将下方说明文本右对齐。 |

### `QrCodeStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Active` | `0` | 正常展示可扫描的 Data Matrix 符号，不显示遮罩。 |
| `Loading` | `1` | 显示加载中状态遮罩。 |
| `Expired` | `2` | 显示已过期遮罩及可选刷新按钮。 |
| `Scanned` | `3` | 显示已扫描确认遮罩。 |
| `Error` | `4` | 显示编码或校验失败遮罩及可选重试按钮。 |

### `QrCodeVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Bordered` | `0` | 使用带边框、内边距与静置阴影的 Arc 卡片容器包裹符号。 |
| `Borderless` | `1` | 仅渲染符号画布与可选说明文本，不带外层卡片装饰。 |

### `QrColorScheme`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Scannable` | `0` | 在明暗主题下均保持深色模块配纯白底的高对比度。 |
| `Adaptive` | `1` | 跟随当前主题的 `Foreground` 与 `Surface` 令牌。 |

## 相关组件

- [二维码](/arc/qr-code)：支持模块形状定制、中心图标安全挖空与常用 Payload 构造器的 ISO/IEC 18004 二维码组件。
- [一维条形码](/arc/barcode)：支持 Code 128、Code 39、EAN-13/8、UPC-A、ITF 与 Codabar 的一维条形码组件。
- [条码扫码输入](/arc/barcode-scanner-input)：支持 HID 突发捕获、码制校验与历史记录的扫码输入框。
- [图像标注器](/arc/image-annotator)：支持矩形/多边形/点标注及 OCR 联动的文档图像工作台。

## 源码

- `src/AwA.Arc.QrCode/DataMatrix.cs`
- NuGet 包：`AwAUI.Arc.QrCode`
