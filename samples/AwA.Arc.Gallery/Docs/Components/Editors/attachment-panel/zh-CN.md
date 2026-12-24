---
title: "附件面板"
summary: "多文件附件管理面板，支持单文件上传进度、取消/重试钩子、列表与缩略图切换、分类筛选、内联重命名和预览。"
---

<Demo name="Grouped attachment manager" />

## 何时使用

`AttachmentPanel` 是面向表单、工单和文档编辑器的完整附件管理工作区，比单纯的拖放区域提供更丰富的控制能力。它集成了拖放上传区、列表/缩略图视图切换、分类筛选标签与可选分组标题、逐文件上传进度条、取消与重试操作、内联重命名、下载回调以及可展开的内联预览。

- **客服工单与合同工作区**：在同一面板中收集已签署的 PDF、截图和电子表格，按 `Documents`、`Images`、`Spreadsheets` 等分类标签自动归类，方便审阅人员快速筛选。
- **需要断点恢复的多文件上传**：实时展示每个文件的 `Uploading` 百分比，通过 `OnCancelUpload` 中断正在传输的文件，并通过 `OnRetryUpload` 重试 `Failed` 或 `Canceled` 项。
- **无需离开页面的文档内联查看**：为 `AttachmentItem` 提供 `PreviewText`、已解码的 `Thumbnail` 位图或自定义 `PreviewNode`，点击条目即可原地展开预览。
- **只读审阅与审计视图**：将 `ReadOnly` 设为 `true` 即可隐藏拖放区以及重命名、删除、取消和重试按钮，同时保留分类筛选、视图切换、下载和预览交互。

## 何时不用

- **只需要轻量的文件选择与可移除列表，不需要进度、重命名或分类**：使用 [文件拖放区](/arc/file-dropzone) 搭配 `DroppedFileInfo`。
- **需要带拖动平移与缩放裁剪的圆形头像上传**：使用 [头像上传](/arc/avatar-upload)。
- **只需要一个按钮来打开系统文件选择器**：使用 [按钮](/arc/button) 并接入你自己的文件选择逻辑。
- **聊天消息流内的行内图片与文件附件**：使用 [聊天会话](/arc/chat-thread)，它会在消息气泡内渲染图片画廊和文件行。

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

<AttachmentPanel Title="工单附件"
                 Items="@_attachments.Value"
                 ItemsChanged="@(next => _attachments.Value = next)"
                 GroupByCategory="true"
                 Accept=".pdf, .png, .xlsx"
                 OnBrowseClick="@BrowseFiles"
                 OnCancelUpload="@CancelUpload"
                 OnRetryUpload="@RetryUpload"
                 OnDownload="@DownloadFile" />
```

### C# 命令式用法

```csharp
using AwA.Arc;

var items = new AttachmentItem[]
{
    new("a1", "contract.pdf", 245_000, "application/pdf",
        Status: AttachmentStatus.Uploaded, Progress: 100,
        PreviewText: "已签署的主服务协议。"),
    new("a2", "diagram.png", 88_000, "image/png",
        Status: AttachmentStatus.Uploading, Progress: 62),
    new("a3", "scan.jpg", 512_000, "image/jpeg",
        Status: AttachmentStatus.Failed, Progress: 30,
        ErrorMessage: "网络超时"),
};

var panel = new AttachmentPanel
{
    DefaultItems = items,
    GroupByCategory = true,
    ShowCategoryFilter = true,
    ShowViewToggle = true,
    OnCancelUpload = item => CancelUpload(item),
    OnRetryUpload = item => RetryUpload(item),
    OnRename = (item, nextName) => RenameAttachment(item, nextName),
};
```

### 结构与布局

1. **标题栏**：包含回形针图标、`Title`、等宽数字计数徽标、`List` / `Thumbnail` 分段视图切换（`ShowViewToggle`），以及在 `!ReadOnly && OnBrowseClick is not null` 时显示的 `Add` 按钮。
2. **拖放区**（`ShowDropzone`）：在 `ReadOnly` 模式下隐藏的虚线上传区域，拖入文件悬停时以 `--arc-accent-subtle` 高亮，并通过 `AttachmentItem.FromDroppedFile` 将拖入的本地文件转换为 `AttachmentItem`。
3. **面板级错误横幅**（`ErrorMessage`）：可选的顶部错误提示条，附带绑定 `OnRetryError` 的 `Retry` 按钮。
4. **分类筛选栏**（`ShowCategoryFilter`）：当 `Items` 中存在多个分类时自动显示。设置 `Categories` 可指定芯片顺序；省略时由 `ResolvedCategory` 自动推断为 `Images`、`Media`、`Documents`、`Spreadsheets`、`Archives`、`Code` 或 `Other`。
5. **列表或缩略图视图**（`ViewMode` / `DefaultViewMode`）：`List` 模式展示带进度条和操作按钮的紧凑列表，`Thumbnail` 模式展示视觉卡片网格；开启 `GroupByCategory` 时按分类标题分组。
6. **内联预览抽屉**（`EnableInlinePreview`）：当条目 `HasInlinePreview` 为 `true`（存在 `PreviewNode`、`Thumbnail` 或 `PreviewText`）时，点击即可在条目下方展开预览内容。

### 交互状态

- **受控与非受控模式**：传入 `Items` + `ItemsChanged`、`ViewMode` + `ViewModeChanged` 以及 `CategoryFilter` + `CategoryFilterChanged` 可由父组件完全托管状态；仅传入 `DefaultItems`、`DefaultViewMode` 和 `DefaultCategoryFilter` 时则由组件内部维护状态。
- **内联重命名**：点击重命名按钮会将文件名切换为内联输入框，按 `Enter` 或失焦确认提交并触发 `OnRename`，按 `Escape` 取消并还原原名。
- **只读（`ReadOnly`）**：隐藏拖放区并禁用新增、重命名、取消、重试和删除操作，同时保留分类筛选、视图切换、下载和预览。
- **面板错误（`ErrorMessage`）**：在列表上方显示语义危险色提示横幅，并可选提供 `OnRetryError` 恢复按钮。

### 组合与外壳属性

`AttachmentPanel` 支持标准的 AwA.Arc 外壳属性：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 将未匹配属性透传到根元素，所有交互回调均采用标准 C# 委托（`Action`、`Action<AttachmentItem>`、`Action<AttachmentItem, string>`）。

### 设计令牌

该组件及其样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 将文件拖到上传区上方或悬停操作按钮时，边框与表面底色平滑过渡。
- 切换列表/缩略图视图、点击分类筛选芯片和展开内联预览时布局过渡自然，并遵守 `ArcThemeManager.MotionLevel` 全局动效设置。

## 无障碍与键盘

- **ARIA 属性**：`aria-label`、`aria-pressed`、`aria-selected`、`aria-valuemax`、`aria-valuemin`、`aria-valuenow`（用于上传进度指示）。
- 标题栏的视图切换按钮包裹在 `aria-label="View mode"` 的 `Role.Group` 容器中，并通过 `aria-pressed` 暴露当前激活视图。
- 若同一页面放置多个 `AttachmentPanel`，建议通过 `Rest` 提供清晰的 `aria-label` 以作区分。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在视图切换、添加按钮、分类筛选芯片和各条目的操作按钮之间移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦的筛选芯片、切换按钮、下载、重试、取消或预览按钮。 |
| `Enter`（重命名时） | 提交修改后的附件文件名并触发 `OnRename`。 |
| `Escape`（重命名时） | 取消内联重命名并恢复原始文件名。 |

## API 参考

`AttachmentPanel` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Accept` | `string?` | `null` | 拖放区中显示的允许格式提示（如 `".pdf, .png, .xlsx"`）。 |
| `CategoryFilter` | `string?` | `null` | 受控的当前激活分类筛选（`"All"` 或空字符串显示全部分类）。 |
| `DefaultCategoryFilter` | `string` | `"All"` | 非受控模式下的初始分类筛选。 |
| `DefaultViewMode` | `AttachmentViewMode` | `AttachmentViewMode.List` | 非受控模式下的初始视图模式（`List` 或 `Thumbnail`）。 |
| `EmptyText` | `string` | `"No attachments yet."` | 无匹配附件时显示的空状态文案。 |
| `EnableInlinePreview` | `bool` | `true` | 为 true 时，点击带有预览数据的条目可展开内联预览。 |
| `ErrorMessage` | `string?` | `null` | 可选的面板级错误信息，以错误横幅形式展示。 |
| `GroupByCategory` | `bool` | `false` | 为 true 时在分类标题下分组展示可见附件。 |
| `Multiple` | `bool` | `true` | 是否允许选择或拖入多个文件。 |
| `ReadOnly` | `bool` | `false` | 为 true 时禁用新增、重命名、取消、重试和删除操作。 |
| `ShowCategoryFilter` | `bool` | `true` | 存在多个分类时是否显示分类筛选芯片栏。 |
| `ShowDropzone` | `bool` | `true` | 是否显示拖放上传区域。 |
| `ShowViewToggle` | `bool` | `true` | 是否在标题栏显示列表/缩略图视图切换按钮。 |
| `Title` | `string` | `"Attachments"` | 面板标题文本。 |
| `ViewMode` | `AttachmentViewMode?` | `null` | 受控视图布局模式（`List` 或 `Thumbnail`）。 |
| `Categories` | `IReadOnlyList<string>?` | `null` | 可选的筛选芯片显式排序列表；省略时根据条目自动推导。 |
| `DefaultItems` | `IReadOnlyList<AttachmentItem>?` | `null` | 非受控模式下的初始附件列表。 |
| `Items` | `IReadOnlyList<AttachmentItem>?` | `null` | 受控附件列表；留空则进入非受控模式。 |
| `CategoryFilterChanged` | `Action<string>?` | `null` | 激活的分类筛选变化时触发。 |
| `ItemsChanged` | `Action<IReadOnlyList<AttachmentItem>>?` | `null` | 附件列表发生变化（新增、重命名、删除、取消、重试）时触发。 |
| `OnBrowseClick` | `Action?` | `null` | 点击添加按钮或拖放区时触发。 |
| `OnCancelUpload` | `Action<AttachmentItem>?` | `null` | 取消正在进行的上传时触发。 |
| `OnDelete` | `Action<AttachmentItem>?` | `null` | 删除某个附件时触发。 |
| `OnDownload` | `Action<AttachmentItem>?` | `null` | 点击某个附件的下载按钮时触发。 |
| `OnFilesAdded` | `Action<IReadOnlyList<AttachmentItem>>?` | `null` | 新文件拖放到面板上时触发。 |
| `OnPreview` | `Action<AttachmentItem>?` | `null` | 请求预览某个附件时触发。 |
| `OnRename` | `Action<AttachmentItem, string>?` | `null` | 确认重命名某个附件时触发。 |
| `OnRetryError` | `Action?` | `null` | 点击面板级错误横幅上的重试按钮时触发。 |
| `OnRetryUpload` | `Action<AttachmentItem>?` | `null` | 重试失败或已取消的上传时触发。 |
| `ViewModeChanged` | `Action<AttachmentViewMode>?` | `null` | 切换列表与缩略图视图时触发。 |
| `Class` | `string?` | `null` | 合并到根元素的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配属性集合。 |

## 配套类型

### `AttachmentItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 附件条目的稳定唯一标识符。 |
| `Name` | `string` | `—` | 在列表或卡片中显示的文件名，支持内联重命名。 |
| `SizeBytes` | `long` | `—` | 文件字节大小，界面上通过 `ArcFormatting.Bytes` 格式化显示。 |
| `ContentType` | `string?` | `null` | 可选的 MIME 类型，用于元信息展示和分类推断。 |
| `Category` | `string?` | `null` | 可选的显式分类名称；省略时根据 `Name` 或 `ContentType` 自动推断。 |
| `Status` | `AttachmentStatus` | `Uploaded` | 条目当前的上传生命周期状态。 |
| `Progress` | `double` | `100.0` | 上传完成百分比（`0` 到 `100`），在 `Uploading` 状态下显示。 |
| `ErrorMessage` | `string?` | `null` | `Status` 为 `Failed` 时显示的可选错误原因。 |
| `Url` | `string?` | `null` | 与该附件关联的可选远程或本地 URL。 |
| `UploadedAt` | `string?` | `null` | 显示在条目元信息行中的可选格式化上传时间。 |
| `Thumbnail` | `Bitmap?` | `null` | 在缩略图卡片和内联预览中展示的可选解码位图。 |
| `PreviewText` | `string?` | `null` | 在可展开内联预览中展示的可选文本摘要。 |
| `PreviewNode` | `Node?` | `null` | 在可展开内联预览中展示的可选自定义 AwAUI 节点树。 |
| `ResolvedCategory` | `string` | `—` | 计算后的分类名称（优先使用 `Category`，否则按文件类型推断）。 |
| `HasInlinePreview` | `bool` | `—` | 当存在 `PreviewNode`、未释放的 `Thumbnail` 或 `PreviewText` 时为 true。 |

### `AttachmentStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Pending` | `0` | 已加入本地队列，等待开始上传。 |
| `Uploading` | `1` | 正在上传中；显示进度百分比和取消按钮。 |
| `Uploaded` | `2` | 上传成功完成，可供预览或下载。 |
| `Failed` | `3` | 上传出错；显示 `ErrorMessage` 和重试按钮。 |
| `Canceled` | `4` | 上传已被用户取消；提供重试以重新发起。 |

### `AttachmentViewMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `List` | `0` | 紧凑的纵向列表行，展示完整元信息、进度条和行内操作按钮。 |
| `Thumbnail` | `1` | 响应式视觉卡片网格，突出展示缩略图与文件类型图标。 |

## 相关组件

- [文件拖放区](/arc/file-dropzone)：更轻量的虚线拖放目标与可移除文件列表，适合简单的上传表单。
- [头像上传](/arc/avatar-upload)：带径向进度环和 256 px 交互式圆形裁剪器的头像上传组件。
- [聊天会话](/arc/chat-thread)：带作者分组、日期分隔、流式 Markdown 回复、表情回应和输入区的会话视图。
- [富文本查看器](/arc/rich-text-viewer)：零编辑开销的 `RichTextDocument`、Markdown、HTML 与 JSON 只读渲染器。

## 源码

- `src/AwA.Arc.Extras/Editors/AttachmentPanel.cs`
- `src/AwA.Arc.Extras/Editors/AttachmentPanel/AttachmentPanelTypes.cs`
- NuGet 包：`AwAUI.Arc`
