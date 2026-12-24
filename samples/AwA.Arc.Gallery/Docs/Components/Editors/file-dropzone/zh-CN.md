---
title: "文件拖放区"
summary: "带拖拽响应、文件浏览触发以及使用 ArcFormatting.Bytes 格式化文件大小的可移除文件列表的虚线上传区域。"
---

<Demo name="Upload" />

## 何时使用

`FileDropzone` 是一个轻量专注的表单文件上传字段，集成了拖放目标区、可选的 `Browse files` 按钮（`OnBrowseClick`）以及已选文件列表，每行清晰展示文件名、MIME 类型、由 `ArcFormatting.Bytes` 格式化的体积以及独立的移除按钮。

- **发票、凭证或素材上传表单**：让用户将多个文件拖入虚线区域，并在提交表单前逐一移除误选文件。
- **单文件导入流程**（`Multiple = false`）：用于已签署 PDF 或 CSV 导入等单文件场景，拖入新文件时自动替换当前文件。
- **前置展示格式与限制说明**：通过 `Accept`、`Title` 和 `Subtitle` 在用户拖放前就清晰告知可接受的文件扩展名或大小要求。
- **受控或非受控状态管理**：传入 `Files` + `FilesChanged` 由外部状态托管文件列表，或将 `Files` 留空由组件内部维护拖入文件。

## 何时不用

- **需要单文件上传进度条、取消/重试按钮、分类筛选、列表/缩略图切换或内联重命名与预览**：使用 [附件面板](/arc/attachment-panel)。
- **需要拖拽平移与缩放裁剪的圆形个人头像**：使用 [头像上传](/arc/avatar-upload)。
- **只需要一个点击打开系统文件对话框的按钮，无需拖放区与列表**：使用 [按钮](/arc/button)。
- **手写电子签名采集**：使用 [签名板](/arc/signature-pad)。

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

<FileDropzone Files="@_files.Value"
              FilesChanged="@(next => _files.Value = next)"
              Accept=".json, .webp, .svg, .pdf"
              Multiple="true"
              OnBrowseClick="@AttachSampleFile" />

@code {
    readonly State<IReadOnlyList<DroppedFileInfo>> _files = new(
        new DroppedFileInfo[]
        {
            new("design-tokens.json", 18_420, "application/json"),
            new("hero-preview.webp", 284_910, "image/webp"),
        });
}
```

### C# 命令式用法

```csharp
using AwA.Arc;

IReadOnlyList<DroppedFileInfo> files =
[
    new("design-tokens.json", 18_420, "application/json"),
    new("hero-preview.webp", 284_910, "image/webp"),
];

var dropzone = new FileDropzone
{
    Files = files,
    FilesChanged = next => files = next,
    Accept = ".json, .webp, .png, .pdf",
    Multiple = true,
    OnBrowseClick = () => OpenFilePicker(),
};
```

### 单文件模式

当业务只允许上传单个文件（例如已签署的 PDF 协议）时，将 `Multiple` 设为 `false` 并自定义 `Title` 与 `Subtitle`。拖入新文件会直接替换当前选中文件而非追加。

<Demo name="Single file" />

### 结构与交互行为

1. **拖放目标区域**（`Role.Region`）：带虚线边框（`border-2 border-dashed rounded-panel`）的容器，内置上传图标徽标、`Title`（`Multiple` 为 true 时默认为 `"Drop files here or click to browse"`，false 时为 `"Drop a file here or click to browse"`）、`Subtitle`（默认展示 `"Accepted formats: {Accept}"` 或上传提示），并在提供 `OnBrowseClick` 时渲染 `Browse files` 按钮。
2. **拖放悬停态**：`OnDragEnter` 与 `OnDragOver` 会以 `--arc-accent` 与 `--arc-accent-subtle` 高亮边框与图标徽标（`data-drag-over="true"`）。
3. **已选文件列表**（`Role.List`，`AriaLabel="Selected files"`）：当存在一个或多个 `DroppedFileInfo` 时显示在拖放区下方，展示文件图标、截断后的文件名、格式化后的 `SizeBytes` 与 `ContentType`，以及带无障碍名称 `"Remove {file.Name}"` 的移除按钮。

### 设计令牌

该组件及其样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 当文件拖到拖放区上方或悬停按钮时，边框色与图标底色通过平滑的颜色过渡切换，并遵守 `ArcThemeManager.MotionLevel` 设置。

## 无障碍与键盘

- **语义角色**：`region`（以 `Title` 命名的拖放区域）、`list`（`"Selected files"`）、`listitem`（各文件行）。
- **ARIA 属性**：为拖放区域、文件列表及每个 `"Remove {file.Name}"` 图标按钮设置清晰的 `aria-label`。
- 当设置 `OnBrowseClick` 时，组件内部会渲染原生 `<button type="button">Browse files</button>`，使键盘用户无需依赖拖拽即可直接聚焦并打开文件选择器。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `Browse files` 按钮与各文件行的移除按钮之间移动焦点。 |
| `Enter` / `Space` | 触发 `Browse files` 或移除当前聚焦的文件行。 |

## API 参考

`FileDropzone` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Accept` | `string?` | `null` | 在提示行中展示的允许文件扩展名或 MIME 过滤提示（如 `".png, .jpg, .pdf"`）。 |
| `Multiple` | `bool` | `true` | 为 true 时允许累加多个拖入文件；为 false 时仅保留单个文件并替换旧项。 |
| `Subtitle` | `string?` | `null` | 显示在标题下方的辅助说明文本。 |
| `Title` | `string?` | `null` | 自定义拖放区主标题文本。 |
| `Files` | `IReadOnlyList<DroppedFileInfo>?` | `null` | 受控已选文件列表；留空则进入非受控模式。 |
| `FilesChanged` | `Action<IReadOnlyList<DroppedFileInfo>>?` | `null` | 拖入或移除文件时触发。 |
| `OnBrowseClick` | `Action?` | `null` | 显示 `Browse files` 按钮并处理点击拖放区事件。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |

## 配套类型

### `DroppedFileInfo`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 在已选文件行中显示的文件名。 |
| `SizeBytes` | `long` | `—` | 文件字节大小，通过 `ArcFormatting.Bytes` 格式化显示。 |
| `ContentType` | `string?` | `null` | 显示在格式化文件大小旁的可选 MIME 类型。 |

## 相关组件

- [附件面板](/arc/attachment-panel)：带单文件上传进度、取消/重试钩子、分类筛选、视图切换、重命名与内联预览的完整附件管理器。
- [头像上传](/arc/avatar-upload)：带径向进度环与 256 px 裁剪器的圆形头像上传组件。
- [签名板](/arc/signature-pad)：支持导出 SVG 与 PNG 的矢量手写签名画板。
- [按钮](/arc/button)：仅需触发系统文件对话框时使用的标准按钮。

## 源码

- `src/AwA.Arc.Extras/Editors/FileDropzone.cs`
- NuGet 包：`AwAUI.Arc`
