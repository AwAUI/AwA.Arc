---
title: "头像上传"
summary: "带径向上传进度环、魔数格式校验以及 256 px 交互式拖拽平移与缩放裁剪器的圆形头像上传组件。"
---

<Demo name="Preview" />

## 何时使用

`AvatarUpload` 是专为个人或团队圆形头像设计的字段组件。基于保留绘制的 `DrawingSurface` 圆形舞台会展示当前头像（无头像时显示虚线拖放环，并根据 `DisplayName` 自动生成首字母缩写或渲染用户图标），旁边配以标题、格式说明以及随状态切换的操作按钮（`Upload photo`、`Change`、`Remove`、`Cancel upload`、`Retry`）。选择或拖入新图片后会打开 256 px 圆形裁剪器，支持拖拽平移、边缘橡皮筋回弹、以光标为锚点的滚轮缩放以及键盘微调；确认后会生成 `OutputSize` 像素的正方形 `AvatarUploadRequest`，并在上传时驱动外围径向进度环平滑填充。

- **个人资料与账号设置**：让用户上传、重新取景、更换或移除个人头像，并实时反馈上传进度。
- **工作区、团队或项目设置**：上传团队徽标或项目图标，未设置图片时自动以名称首字母作为兜底显示。
- **新用户引导流程**：提供可跳过、可随时移除的头像步骤（`AllowRemove = true`、`DefaultHasPhoto = false`）。
- **可靠的异步网络上传**：搭配 `UploadHandler` 实现进度汇报、取消上传以及失败重试，取消后自动还原到上一张头像。

## 何时不用

- **一次上传多个文件或非图片文档**：使用 [文件拖放区](/arc/file-dropzone) 或 [附件面板](/arc/attachment-panel)，支持任意文件列表、大小和逐行状态。
- **只读展示头像而无需上传或裁剪**：使用 [头像](/arc/avatar)。
- **横幅、封面图或矩形卡片配图**：圆形 1:1 裁剪不适合宽幅比例，应使用匹配目标比例的图片裁剪流程。

## 用法

安装 `AwAUI.Arc.Pro` 并在应用启动时注册 Arc 主题令牌与 Pro 控件：

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Pro

<AvatarUpload Name="Profile photo"
              DisplayName="Jasmine Brooks"
              ShowDemoControls="true"
              OnSave="crop => SaveAvatar(crop)" />
```

### 结合 `UploadHandler` 的 C# 用法

```csharp
using AwA.Arc.Pro;

new AvatarUpload
{
    Name = "Profile photo",
    DisplayName = "Jasmine Brooks",
    OutputSize = 512,
    OutputFormat = AvatarImageFormat.Auto,
    UploadHandler = async (request, progress, ct) =>
    {
        // request.Bytes 为编码后的 OutputSize x OutputSize PNG 或 JPEG
        // request.SourceRect 为从原图裁剪出的像素矩形
        await api.UploadAvatarAsync(request.OpenStream(), request.ContentType, progress, ct);
    },
    OnSave = crop => SaveTransform(crop),
    OnFileRejected = (name, reason) => ShowRejection(name, reason),
    OnRemove = () => ClearAvatar(),
};
```

### 输入来源与校验规则

`AvatarUpload` 支持四种图片来源：拖放到圆形舞台上的文件、文件选择器按钮、代码调用 `Edit(bitmap, fileName)`，以及 `LoadAsync(stream, fileName)` / `LoadBytesAsync(bytes, fileName)`。在解码图像前，组件会先检查 `MaxFileSize`（默认 10 MB），并读取文件魔数校验真实格式（默认支持 PNG、JPEG、WebP、GIF、BMP，可通过 `Accept` 收窄），因此将 PDF 改名为 `.png` 会被立即拒绝并触发 `OnFileRejected`（`Type`、`Size` 或 `Unreadable`）。长边超过 2048 px 的大图会在进入裁剪前先缩放至 2048 px。

### 空状态、首字母缩写与尺寸

未设置照片时（`DefaultHasPhoto = false` 且 `Source = null`），圆形舞台会显示虚线拖放环，并根据 `DisplayName` 自动计算 1–2 个大写首字母（未设置 `DisplayName` 时使用 `Initials`）；两者都为空时渲染 Lucide 用户图标。对于必填头像可将 `AllowRemove` 设为 `false`，紧凑表单行可调小 `Size`。

<Demo name="Empty states, initials & sizing" />

### 本地化与动效级别

传入 `AvatarUploadLabels` 可翻译所有按钮文案、校验错误、裁剪操作提示以及无障碍实时区域播报（`Uploading`、`Uploaded`、`Removed`、`WrongType`、`TooLarge`）。既可通过 `MotionLevel` 单独覆盖实例的动效策略（`Full`、`Reduced`、`Off`），也可默认跟随 `ArcThemeManager.MotionLevel`。

<Demo name="Localization & motion levels" />

### 结构与状态

1. **圆形显示舞台**（`Size`，默认 `96` px）：保留绘制的 `DrawingSurface`，展示已提交头像、首字母或用户图标，以及悬停相机遮罩和拖放高亮。
2. **径向进度环**：`Uploading` 状态下头像内缩至 90%，外围绘制 3 px 强调色进度环，完成进入 `Done` 时触发扩散稳定脉冲环。
3. **标题与状态行**：`Label`（或 `Name`）及下方 `Description`（或 `HelperText`），在上传、拖放、校验拒绝或失败时动态切换为对应提示与危险色错误信息。
4. **操作按钮**：随状态切换 `Upload photo` / `Change`、`Remove`（`AllowRemove` 为 true 时）、`Cancel upload` 以及失败后的 `Retry` / `Cancel`。
5. **256 px 圆形裁剪器**：保留绘制的 `DrawingSurface`，带奇偶规则暗角遮罩、拖拽时的三分线网格、缩放滑块与加减按钮、`Cancel` 以及保存按钮（`AvatarUploadLabels.Default` 中为 `Apply photo`）。

| `AvatarUploadState` | 界面展示与操作 |
| --- | --- |
| `Empty` | 带首字母或用户图标的虚线圆环，以及 `Upload photo` 按钮。 |
| `Editing` | 256 px 圆形裁剪器、缩放滑块行、`Cancel` 与保存按钮。 |
| `Uploading` | 新头像内缩至 90%，外围径向进度环逐渐填满，并提供 `Cancel upload`。 |
| `Done` | 已提交的头像（悬停显示相机遮罩）、`Change` 和 `Remove`（若 `AllowRemove` 为 true）。 |
| `Failed` | 带危险色外圈的新头像、错误提示、`Retry` 与 `Cancel`（取消会恢复之前的头像）。 |

### 设计令牌

该组件及其样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 悬停已提交头像时淡入相机遮罩；拖入文件时高亮拖放边框；上传时径向进度环平滑趋近汇报值，并在完成时播放扩散稳定脉冲。
- 拖拽超出图像边界时产生橡皮筋阻尼拉扯，松手后阻尼弹簧回弹；按钮与键盘缩放同样以弹簧过渡，所有连续帧动画均保持零 DOM 重建（`BuildCount` 恒定）。
- 遵守 `ArcThemeManager.MotionLevel` 与实例 `MotionLevel` 覆盖：**Full** 启用弹簧物理效果，**Reduced** 退化为短淡入淡出且不做空间拉伸，**Off** 立即跳变且不启动动画计时器。

## 无障碍与键盘

- **语义角色**：`application`（交互式裁剪舞台）、`status`（礼貌型实时播报区域）。
- **ARIA 属性**：`aria-atomic`、`aria-description`、`aria-label`、`aria-live`、`aria-orientation`、`aria-pressed`、`aria-valuemax`、`aria-valuemin`、`aria-valuenow`。
- 实时区域按四分之一进度节点播报上传进度（如 `Uploading 50%`），并播报完成、移除以及文件拒绝或上传失败原因。

### 键盘交互

| 按键 | 位置 | 操作 |
| --- | --- | --- |
| `Enter` / `Space` | 操作按钮 | 触发上传、更换、移除、重试、取消或保存。 |
| 方向键 | 裁剪舞台 | 微调照片位置（搭配 `Shift` 增大移动步长）。 |
| `+` / `-` | 裁剪舞台 | 放大或缩小一级。 |
| `0` | 裁剪舞台 | 重置缩放与平移，回到居中覆盖圆形的状态。 |
| `Enter` | 裁剪舞台 | 确认裁剪并开始上传/保存。 |
| `Escape` | 裁剪舞台 | 取消取景并恢复之前的状态。 |

## API 参考

`AvatarUpload` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Accept` | `string?` | `null` | 逗号分隔的允许 MIME 类型或扩展名（如 `image/png,.jpg`）；为 null 时使用默认图片类型。 |
| `AllowRemove` | `bool` | `true` | 控制已有头像时是否显示移除操作。 |
| `DefaultHasPhoto` | `bool` | `true` | 组件初始是否展示默认示例人像照片。 |
| `Description` | `string?` | `null` | 可选描述文本覆盖；设置后优先于 `HelperText`。 |
| `DisplayName` | `string?` | `null` | 用户显示名称；设置后自动计算 1–2 个大写首字母。 |
| `FailNextUpload` | `bool` | `false` | 强制下一次模拟上传失败（用于演示或测试）。 |
| `HelperText` | `string` | `"PNG, JPG or WebP, up to 5 MB"` | 未设置 `Description` 时在标题下方显示的辅助提示。 |
| `Initials` | `string` | `"JB"` | 无照片且未设置 `DisplayName` 时显示的默认首字母。 |
| `JpegQuality` | `int` | `92` | JPEG 输出质量（`1..100`）。 |
| `Label` | `string?` | `null` | `Name` 的别名；非 null 时优先使用。 |
| `Labels` | `AvatarUploadLabels?` | `English defaults` | 本地化所有按钮、校验文案与实时播报文本。 |
| `MaxFileSize` | `long?` | `10485760` | 最大允许文件字节数（默认 10 MB；null 表示不限制）。 |
| `MaxZoom` | `double` | `4.0` | 相对于覆盖圆形缩放倍数的最大缩放上限。 |
| `MotionLevel` | `ArcMotionLevel?` | `null (theme)` | 可选的实例级 `Full` / `Reduced` / `Off` 动效覆盖。 |
| `Name` | `string` | `"Profile photo"` | 显示在头像圆环旁的标题。 |
| `OutputFormat` | `AvatarImageFormat` | `AvatarImageFormat.Auto` | 保存头像时的输出编码格式。 |
| `OutputSize` | `int` | `512` | 保存到 `AvatarUploadRequest` 的正方形像素边长。 |
| `ShowDemoControls` | `bool` | `false` | 是否在主卡片下方显示示例照片切换与失败模拟按钮。 |
| `Size` | `double` | `96` | 圆形显示舞台的直径（逻辑像素）。 |
| `Source` | `Bitmap?` | `null` | 可选的外部 `Bitmap` 头像图像。 |
| `Presets` | `IReadOnlyList<AvatarUploadPreset>?` | `null` | 非空时替换内置 4 套示例人像预设。 |
| `ImageDecoder` | `Func<byte[], Bitmap>?` | `null` | 供 `LoadBytesAsync` 将字节数组解码为 `Bitmap` 的可选解码器。 |
| `OnCropped` | `Action<AvatarUploadRequest>?` | `null` | 确认裁剪后立即触发（上传之前），携带完整 `AvatarUploadRequest`。 |
| `OnFileRejected` | `Action<string, AvatarUploadRejection>?` | `null` | 文件因类型、大小或无法解码被拒绝时触发。 |
| `OnReady` | `Action<AvatarUpload>?` | `null` | 首次挂载完成后触发，传出组件实例供命令式调用或测试。 |
| `OnRemove` | `Action?` | `null` | 当前头像被移除时触发。 |
| `OnSave` | `Action<AvatarUploadCrop>?` | `null` | 保存或上传成功后触发，携带已提交的裁剪参数。 |
| `OnStateChanged` | `Action<AvatarUploadState>?` | `null` | `State` 发生状态迁移时触发。 |
| `UploadHandler` | `Func<AvatarUploadRequest, IProgress<double>, CancellationToken, Task>?` | `null` | 可选异步上传委托，支持 `0..1` 进度汇报、取消和重试。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind/CSS 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配属性集合。 |
| `BuildCount` | `int` | `只读` | `Build` 累计执行次数（动画期间保持不变）。 |
| `CurrentDragGridAlpha` | `double` | `只读` | 当前拖拽三分线网格的不透明度（`0..1`）。 |
| `CurrentHoverScrim` | `double` | `只读` | 当前悬停相机遮罩的不透明度（`0..1`）。 |
| `CurrentInsetScale` | `double` | `只读` | 当前上传内缩缩放比例。 |
| `CurrentOffsetX` | `double` | `只读` | 当前裁剪器水平平移偏移量（舞台像素）。 |
| `CurrentOffsetY` | `double` | `只读` | 当前裁剪器垂直平移偏移量（舞台像素）。 |
| `CurrentPresetIndex` | `int` | `只读` | 当前激活的示例预设索引。 |
| `CurrentSettlePulse` | `double` | `只读` | 当前完成脉冲环扩展进度（`0..1`）。 |
| `CurrentStretchX` | `double` | `只读` | 当前橡皮筋水平过拖拉伸量（舞台像素）。 |
| `CurrentStretchY` | `double` | `只读` | 当前橡皮筋垂直过拖拉伸量（舞台像素）。 |
| `CurrentZoom` | `double` | `只读` | 当前实时相对缩放倍数。 |
| `EffectiveInitials` | `string` | `只读` | 空圆环内实际显示的首字母（为空字符串时渲染用户图标）。 |
| `ErrorMessage` | `string?` | `只读` | 当前校验或上传错误信息，正常时为 null。 |
| `HasActiveAnimationTimer` | `bool` | `只读` | 帧动画计时器是否正在运行。 |
| `HasPhoto` | `bool` | `只读` | 当前是否已提交头像图片或预设。 |
| `IsDragOver` | `bool` | `只读` | 是否处于文件拖放悬停状态。 |
| `LastAnnouncement` | `string` | `只读` | 最近一次礼貌型实时区域播报的文本。 |
| `Progress` | `double` | `只读` | 当前上传进度（`[0, 1]`）。 |
| `State` | `AvatarUploadState` | `只读` | 当前生命周期状态（`Empty`、`Editing`、`Uploading`、`Done` 或 `Failed`）。 |
| `StatusText` | `string` | `只读` | 当前显示在标题下方的状态文本。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整的弹簧物理动画、橡皮筋回弹与径向稳定脉冲效果。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，禁用缩放与拉伸弹簧。 |
| `Off` | `2` | 瞬间完成切换，不启用动画计时器。 |

### `AvatarImageFormat`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | PNG 输入（及未知来源输入）保持 PNG，其余保存为 JPEG。 |
| `Png` | `1` | 始终保存为 PNG，保留 Alpha 透明通道。 |
| `Jpeg` | `2` | 始终按 `JpegQuality` 保存为 JPEG。 |

### `AvatarUploadCrop`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 已提交裁剪的可读标签或预设名称。 |
| `Zoom` | `double` | `—` | 已提交的相对缩放倍率。 |
| `OffsetX` | `double` | `—` | 已提交的水平平移偏移量（舞台坐标）。 |
| `OffsetY` | `double` | `—` | 已提交的垂直平移偏移量（舞台坐标）。 |
| `PresetIndex` | `int` | `—` | 使用内置预设时对应的预设索引。 |

### `AvatarUploadLabels`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Upload` | `string` | `"Upload photo"` | 未设置头像时选择按钮的文案。 |
| `Change` | `string` | `"Change"` | 已有头像时更换按钮的文案。 |
| `Remove` | `string` | `"Remove"` | 移除当前头像按钮的文案。 |
| `Save` | `string` | `"Apply photo"` | 裁剪器确认按钮文案（`AvatarUploadLabels.Official` 中为 `"Save"`）。 |
| `Cancel` | `string` | `"Cancel"` | 裁剪器取消按钮以及上传失败时放弃按钮的文案。 |
| `Retry` | `string` | `"Retry"` | 上传失败后重试按钮的文案。 |
| `CancelUpload` | `string` | `"Cancel upload"` | 中止正在进行上传的按钮文案。 |
| `DropHint` | `string` | `—` | 文件拖放到字段上方时显示的状态提示。 |
| `Uploading` | `Func<int, string>` | `—` | 根据整数百分比生成上传中状态文本（如 `"Uploading 42%"`）。 |
| `UploadFailed` | `string` | `—` | 上传异常未携带消息时的兜底错误提示。 |
| `Uploaded` | `string` | `—` | 上传成功后礼貌型实时区域播报的文本。 |
| `Removed` | `string` | `—` | 移除头像后礼貌型实时区域播报的文本。 |
| `WrongType` | `Func<string, string>` | `—` | 默认图片类型下格式被拒绝时的提示模板。 |
| `WrongTypeOf` | `Func<string, string, string>` | `—` | 自定义 `Accept` 列表下格式被拒绝时的提示模板。 |
| `TooLarge` | `Func<string, string, string>` | `—` | 文件超出大小限制时的提示模板（接收文件名与格式化上限）。 |
| `Unreadable` | `Func<string, string>` | `—` | 文件无法读取或解码时的提示模板。 |
| `Picture` | `string` | `—` | 圆形头像舞台的无障碍名称。 |
| `CropArea` | `string` | `—` | 圆形裁剪舞台的无障碍名称。 |
| `CropHelp` | `string` | `—` | 裁剪舞台的键盘操作无障碍说明文本。 |
| `Zoom` | `string` | `—` | 缩放滑块的无障碍名称。 |

### `AvatarUploadPreset`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Initials` | `string` | `—` | 绘制在矢量人像预设上的首字母缩写。 |
| `Name` | `string` | `—` | 预设关联的显示名称。 |
| `Bg` | `Color` | `—` | 预设背景底色。 |
| `Accent` | `Color` | `—` | 矢量人像预设的主强调色。 |
| `Highlight` | `Color` | `—` | 预设边缘高光色调。 |

### `AvatarUploadRejection`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Type` | `0` | 文件并非允许的图片格式（在扩展名之前先按魔数校验）。 |
| `Size` | `1` | 文件大小超过 `MaxFileSize`。 |
| `Unreadable` | `2` | 无法读取或解码为有效图片。 |

### `AvatarUploadRequest`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Crop` | `AvatarUploadCrop` | `—` | 已提交的裁剪变换参数（缩放、平移、预设索引、标签）。 |
| `SourceRect` | `Rect` | `—` | 从工作图像中裁出的源像素正方形区域。 |
| `FileName` | `string?` | `null` | 来自文件或字节载荷的原始文件名。 |
| `ContentType` | `string` | `"image/png"` | 输出 MIME 类型（`image/png` 或 `image/jpeg`）。 |
| `Bytes` | `byte[]` | `[]` | 可选的编码后图片字节数组。 |
| `Image` | `Bitmap?` | `null` | 从位图裁剪时可选的裁剪后 `Bitmap`。 |
| `SuggestedFileName` | `string` | `—` | 结合原始文件主名与输出扩展名的建议文件名。 |

### `AvatarUploadState`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Empty` | `0` | 空状态：提示选择、拖入图片或选用预设。 |
| `Editing` | `1` | 正在圆形裁剪器中调整取景。 |
| `Uploading` | `2` | 正在上传裁剪后的图片并展示径向进度环。 |
| `Done` | `3` | 显示已提交的头像照片。 |
| `Failed` | `4` | 上传失败；取消可恢复原头像，同时提供重试操作。 |

## 相关组件

- [头像](/arc/avatar)：带首字母缩写与状态徽标的只读头像展示组件。
- [文件拖放区](/arc/file-dropzone)：虚线上传目标与可移除文件列表。
- [附件面板](/arc/attachment-panel)：带上传进度、分类筛选、重命名与预览的多文件附件管理器。

## 源码

- `src/AwA.Arc.Pro/Editors/AvatarUpload.cs`
- `src/AwA.Arc.Pro/Editors/AvatarUpload/AvatarUploadTypes.cs`
- NuGet 包：`AwAUI.Arc.Pro`
