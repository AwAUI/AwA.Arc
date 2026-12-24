---
title: "文件上传"
summary: "完整的文件选择与传输队列区块，整合拖放约束校验、逐文件进度条、队列/上传中/完成/失败状态以及重试与移除操作。"
---

<Demo name="File upload" />

## 何时使用

当需要把带类型/大小约束的 `FileDropzone` 与逐文件进度条、大小超限校验以及行内重试、推进和移除按钮组合在一起时，可以直接使用 `FileUpload`。

- **文档或媒体附件上传队列**：每一行清晰展示格式化后的文件大小、`UploadItemStatus` 状态徽标与独立的 `Progress` 进度条。
- **前置文件约束校验**：依据 `AcceptedTypes` 过滤文件类型，并在拖入文件超过 `MaxFileSizeBytes` 时立即标为错误（`"Exceeds max file size"`），同时保留重试与移除入口。
- **交互式上传流与原型验证**：支持拖放真实文件（`DroppedFileInfo`）、点击浏览或 `"Add sample"` 添加示例文件、推进队列状态、重试失败项以及清空队列查看空状态提示。

## 何时不用

- **仅需挑选文件而不展示传输队列与进度**：请直接使用 [文件拖放区（File dropzone）](/arc/file-dropzone)。
- **仅展示单个任务的确定性进度条**：请使用 [进度条（Progress）](/arc/progress)。
- **上传单个用户头像并支持裁剪/预览**：请使用 [头像上传（Avatar upload）](/arc/avatar-upload)。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册一次 Arc 主题令牌与营销区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<FileUpload AcceptedTypes=".pdf, .png, .jpg, .mp4, .csv"
            MaxFileSizeBytes="26214400" />
```

### 命令式 C# 用法

```csharp
var upload = new FileUpload
{
    AcceptedTypes = ".pdf, .png, .csv",
    MaxFileSizeBytes = 10 * 1024 * 1024, // 10 MB 大小上限
    Class = "max-w-2xl",
};
```

## 结构与状态

### 结构组成

1. **顶部标题栏（`BlockParts.HeaderBar`）**：显示 `"File upload"` 标题、副标题 `"Validated dropzone with transfer progress, retries, and constraints"`、实时 `"{completed} / {total} uploaded"` 进度徽标以及 `"Add sample"` 按钮。
2. **拖放选区（`FileDropzone`）**：支持多文件拖放（`Multiple = true`）并应用 `AcceptedTypes` 过滤，在副标题中列出允许类型与单文件 MB 上限，关联 `OnBrowseClick` 与 `FilesChanged`。
3. **文件队列行**：每条 `UploadFileItem` 渲染文件图标、单行截断的文件名、格式化字节大小（`B`、`KB` 或 `MB`，失败时附带 `ErrorMessage`）、状态 `Badge`、操作按钮（`Queued` / `Uploading` 显示 `"Start"` / `"Complete"`，`Error` 显示 `"Retry"`，所有行均带删除按钮）及小尺寸 `Progress` 进度条（`0–100`）。
4. **空队列回退**：移除所有文件后显示虚线空状态提示框（`"Queue is empty. Drop files or click Add sample to simulate an upload."`）。
5. **实时播报区（`BlockAnnouncer`）**：播报新增示例文件、拖入文件数量与重试完成结果。

### 传输状态（`UploadItemStatus`）

| `UploadItemStatus` | 徽标与进度条色调 | 可用行操作 |
| --- | --- | --- |
| `Queued` | `Secondary` 徽标 / `Accent` 进度条（`0%`） | `"Start"`（推进至 `Uploading` `65%`）与移除 |
| `Uploading` | `Accent` 徽标 / `Accent` 进度条 | `"Complete"`（推进至 `Complete` `100%`）与移除 |
| `Complete` | `Success` 徽标 / `Success` 进度条（`100%`） | 移除 |
| `Error` | `Danger` 徽标 / `Danger` 进度条 + `ErrorMessage` | `"Retry"`（清除错误并完成上传）与移除 |

### 组合与外壳属性

`FileUpload` 遵循 AwAUI 外壳规范：`Class` 将额外工具类合并至 `BlockParts.Shell`（`arc-block-file-upload`），`Rest` 透传未匹配属性。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **进度与状态反馈**：更新文件项的进度或状态时，`Progress` 进度条宽度、`ProgressTone` 语义色与状态 `Badge` 会即时平滑响应，不引发队列行抖动。

## 无障碍与键盘

- **实时播报**：`BlockAnnouncer` 会在新增文件（`"Queued N file(s)."`）、添加示例文件与重试成功（`"Retried and uploaded ..."`）时向辅助技术播报结果。
- **语义化表格与状态**：字节大小采用 `tabular-nums` 等宽数字，状态同时提供明确的文字徽标（`Queued`、`Uploading`、`Complete`、`Error`）与语义色彩；按钮均使用标准 Arc `Button`。
- **行内移除按钮**：每行末端的垃圾桶图标按钮使用 `ArcIcons.Trash2`，按键顺序依次经过状态操作按钮与移除按钮，键盘定位清晰。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `"Add sample"`、`FileDropzone` 浏览按钮以及每行的 `"Start"` / `"Complete"` / `"Retry"` 和移除按钮之间移动焦点。 |
| `Enter` / `Space` | 触发拖放区的浏览选文件动作或激活当前聚焦的行操作按钮。 |

## API 参考

`FileUpload` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AcceptedTypes` | `string` | `".pdf, .png, .jpg, .mp4, .csv"` | 传递给内置 `FileDropzone` 并展示在提示文案中的逗号分隔允许文件扩展名或 MIME 类型。 |
| `MaxFileSizeBytes` | `long` | `26214400`（`25 MB`） | 单文件最大允许字节数；拖入文件超出此限制时自动标记为 `UploadItemStatus.Error`。 |
| `Class` | `string?` | `null` | 合并到组件外壳的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `UploadItemStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Queued` | `0` | 文件已加入队列，等待开始传输。 |
| `Uploading` | `1` | 文件正在传输中，`Progress` 逐步推进至 `100%`。 |
| `Complete` | `2` | 文件传输完成（`Progress = 100`）。 |
| `Error` | `3` | 传输失败或超出 `MaxFileSizeBytes` 限制，展示 `ErrorMessage` 与 `"Retry"` 按钮。 |

### `UploadFileItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于定位单行操作（`Start`、`Complete`、`Retry`、移除）的唯一标识。 |
| `Name` | `string` | `—` | 队列行中展示的文件名。 |
| `SizeBytes` | `long` | `—` | 文件字节大小，界面上自动格式化为 `B`、`KB` 或 `MB`。 |
| `Status` | `UploadItemStatus` | `—` | 当前传输生命周期状态（`Queued`、`Uploading`、`Complete` 或 `Error`）。 |
| `Progress` | `double` | `—` | 绑定到行内 `Progress` 进度条的完成百分比（`0` 到 `100`）。 |
| `ErrorMessage` | `string?` | `null` | 当状态为 `Error` 时附加在文件大小旁的可选错误原因文本。 |

## 相关组件

- [文件拖放区（File dropzone）](/arc/file-dropzone)：不含上传队列与进度管理的基础文件拖放选择器。
- [进度条（Progress）](/arc/progress)：单行上传进度所采用的线性进度指示器。
- [头像上传（Avatar upload）](/arc/avatar-upload)：用于单一头像图片选择与预览的专用上传组件。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Media/FileUpload.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
