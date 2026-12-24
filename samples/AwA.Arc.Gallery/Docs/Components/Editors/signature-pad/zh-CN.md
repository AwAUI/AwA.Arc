---
title: "签名板"
summary: "基于保留绘制 DrawingSurface 的矢量手写签名画板，支持二次贝塞尔曲线平滑、压感笔锋、撤销重做、只读回放以及纯 C# SVG/PNG 导出。"
---

<Demo name="Sign" />

## 何时使用

`SignaturePad` 在保留绘制的 `DrawingSurface` 上采集手写签名，提供二次曲线平滑插值、压感笔触粗细调节（`PressureSensitive`）、撤销/重做历史栈、清除画布以及零外部依赖的 `ToSvg(...)` 和 `ToPng(...)` 导出能力。笔画数据以无反射、可移植的 `SignatureData` 记录保存，可随时序列化存储、通过 `ImportData(...)` 导入还原，或在只读模式下回放动画（`ReadOnly = true`）。

- **销售订单与服务协议签署**：在结账或审批卡片内嵌入签名区（建议 `Width >= 320`），配合签署人姓名输入导出清晰的 PNG 或 SVG 凭证。
- **物流签收与现场工单验收**：兼容鼠标、触控与压感手写笔输入，并支持随时撤销/重做修正笔画。
- **知情同意书与合规留痕**：将 `ExportData()`（`SignatureData`）随业务记录持久化保存，日后可在 `ReadOnly` 模式下配合 `Replay` 按钮（`ShowReplayButton`）原样回放。

## 何时不用

- **只需输入签署人文本姓名**：使用 [输入框](/arc/input)。
- **无需留存笔迹的慎重确认操作**：使用 [长按确认](/arc/hold-to-confirm) 或 [复选框](/arc/checkbox)。
- **上传外部已签署好的 PDF 或图片文件**：使用 [文件拖放区](/arc/file-dropzone) 或 [附件面板](/arc/attachment-panel)。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册 Arc 主题令牌与扩展控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<SignaturePad Width="420"
              Height="160"
              StrokeWidth="2.5"
              OnChanged="@OnSignatureChanged" />
```

### 结合导出与只读回放的 C# 用法

```csharp
using AwA.Arc;

var pad = new SignaturePad
{
    Width = 420f,
    Height = 160f,
    StrokeWidth = 2.5f,
    PressureSensitive = true,
    OnChanged = () => Console.WriteLine("签名已更新"),
};

// 零外部依赖导出签名数据、SVG 或 PNG
SignatureData payload = pad.ExportData();
string svg = pad.ToSvg();
byte[] png = pad.ToPng(scale: 2);

// 使用已保存的数据构建只读回放视图
var replayPad = new SignaturePad
{
    Width = 420f,
    Height = 160f,
    ReadOnly = true,
    ShowReplayButton = true,
    Data = payload,
};
```

### 细笔尖与紧凑审批签名板

通过调整 `Width`、`Height` 与 `StrokeWidth`，可以将细笔锋签名区嵌入紧凑的审批卡片或侧边栏。建议保持宽度不小于 `320 px`，以便鼠标、触控板或手写笔在虚线基线上自然运笔。

<Demo name="Ink and compact approval pad" />

### 结构与状态

1. **绘图画布**（`DrawingSurface`）：在画布 78% 高度处绘制虚线签名基线，无墨迹时居中显示提示语（交互模式为 `"Sign here"`，`ReadOnly` 为 `"No signature"`），并缓存已完成笔画的 `VectorPath`，确保拖拽运笔期间历史笔画重绘复杂度为 `O(1)`。
2. **底部工具栏**：左侧显示当前笔画计数（如 `"3 strokes"`）或输入引导文案，右侧展示 **Undo**、**Redo** 和 **Clear** 胶囊按钮（在 `ReadOnly` 且开启 `ShowReplayButton` 时显示 **Replay** 按钮）。
3. **禁用状态（`Disabled`）**：将画布降至 55% 不透明度（`aria-disabled="true"`），禁止书写并禁用所有工具栏操作。
4. **只读状态（`ReadOnly`）**：渲染绑定的 `Data`（`aria-readonly="true"`），隐藏编辑按钮，并按需显示 `Replay()` 播放按钮。

### 设计令牌

该组件及其样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 调用 `Replay(durationMs)` 会在根时钟驱动下零 DOM 重建地逐步重绘全部笔画。
- 遵守 `ArcThemeManager.MotionLevel`：当动效级别为 `ArcMotionLevel.Off` 时，`Replay()` 会立即呈现完整签名而不启动逐帧计时器。

## 无障碍与键盘

- **ARIA 属性**：`aria-disabled`、`aria-readonly`、`aria-label`（交互模式为 `"Signature canvas"`，`ReadOnly` 模式为 `"Signature preview"`）。
- 建议在 `SignaturePad` 上方配合清晰的字段标签或说明文案，告知签署人所确认的具体条款内容。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 **Undo**、**Redo** 与 **Clear** 按钮（或 `ReadOnly` 模式下的 **Replay** 按钮）之间移动焦点。 |
| `Enter` / `Space` | 激活当前获得焦点的工具栏操作按钮。 |

## API 参考

`SignaturePad` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Data` | `SignatureData?` | `null` | 用于声明式导入或只读回放的可选签名数据载荷。 |
| `Disabled` | `bool` | `false` | 禁用画布绘制与全部工具栏按钮。 |
| `Height` | `float` | `160` | 画布逻辑像素高度（最小 `60`）。 |
| `PressureSensitive` | `bool` | `true` | 是否启用手写笔压感动态线宽调制。 |
| `ReadOnly` | `bool` | `false` | 以只读回放模式渲染导入的 `Data`，隐藏编辑按钮。 |
| `ShowReplayButton` | `bool` | `true` | 在 `ReadOnly` 模式且存在笔画时是否显示 `Replay` 按钮。 |
| `StrokeWidth` | `float` | `2.5` | 手写墨迹基础线宽（逻辑像素，最小 `0.5`）。 |
| `Width` | `float` | `420` | 画布逻辑像素宽度（最小 `80`）。 |
| `OnChanged` | `Action?` | `null` | 完成一笔绘制、导入数据、撤销、重做或清除画布时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `CanRedo` | `bool` | `只读` | 是否存在可重做的已撤销笔画。 |
| `CanUndo` | `bool` | `只读` | 是否存在可撤销的已提交笔画。 |
| `IsEmpty` | `bool` | `只读` | 画布当前是否无任何已提交或绘制中的笔画。 |
| `IsReplaying` | `bool` | `只读` | 笔画回放动画是否正在运行。 |
| `StrokeCount` | `int` | `只读` | 当前已记录的笔画总数。 |

## 配套类型

### `SignatureData`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Width` | `float` | `—` | 采集该签名时记录的画布逻辑宽度。 |
| `Height` | `float` | `—` | 采集该签名时记录的画布逻辑高度。 |
| `StrokeWidth` | `float` | `—` | 画布采集时使用的默认基础线宽。 |
| `Strokes` | `IReadOnlyList<SignatureStroke>` | `—` | 按绘制顺序排列的笔画列表。 |

### `SignatureStroke`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Points` | `IReadOnlyList<SignaturePoint>` | `—` | 沿该笔画路径采样的坐标点集合。 |
| `BaseWidth` | `float` | `2.5` | 渲染该笔画时的基础线宽（逻辑像素）。 |
| `HasPressure` | `bool` | `false` | `Points` 中是否包含有效的手写笔压感变化数据。 |

### `SignaturePoint`（record struct）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `X` | `float` | `—` | 画布坐标系中的水平像素位置。 |
| `Y` | `float` | `—` | 画布坐标系中的垂直像素位置。 |
| `Pressure` | `float` | `0.5` | 归一化压感值（`[0, 1]`，鼠标/触控默认 `0.5`）。 |

## 相关组件

- [输入框](/arc/input)：用于采集签署人印刷体姓名。
- [长按确认](/arc/hold-to-confirm)：无需手写签名时的按住确认交互按钮。
- [文件拖放区](/arc/file-dropzone)：上传外部已签署完成的 PDF 或图片文件。
- [附件面板](/arc/attachment-panel)：带上传进度与内联预览的多文件附件管理器。

## 源码

- `src/AwA.Arc.Extras/Editors/SignaturePad.cs`
- `src/AwA.Arc.Extras/Editors/SignaturePad/SignatureExport.cs`
- NuGet 包：`AwAUI.Arc`
