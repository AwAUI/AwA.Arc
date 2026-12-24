---
title: "链接预览展开器"
summary: "富交互消息输入框：将粘贴的网址转为带扫光加载态的行内链接胶囊，并在解析完成后从胶囊直接形变展开为 1.91:1 分享预览卡片。"
---

<Demo name="LinkUnfurl" />

## 何时使用

`LinkUnfurl` 专为聊天频道、评论框与快捷记录收集箱等链接分享场景设计。粘贴网址——或输入网址后敲击空格——会立即将其转换为带有扫光加载条与呼吸地球图标的行内链接胶囊；当 `Resolver` 返回 `LinkUnfurlPreview` 后，网站图标弹出、页面标题滚入、胶囊顺滑调整宽度，预览卡片从胶囊位置直接连贯展开（宽度领跑、高度跟随、双图标精准对齐、1.91:1 封面从 `1.08×` 缩放落定），下方工具栏同步顺滑下移。用户可随时点击胶囊、按 `Alt+Enter`、点击收起按钮或向上拖拽卡片将其折回行内胶囊。

- **即时通讯与评论输入框**：让发布者在发送前核对 Open Graph / oEmbed 链接摘要，并随时折叠或删除多余的预览卡片。
- **灵感笔记与收件箱录入**：将粘贴的网址即时转成图文摘要，同时保留原始地址文本。
- **产品落地页与功能演示**：通过内置 `Samples` 与 `AutoPlay` 自动演示链接识别、异步抓取与卡片形变展开的完整链路。

## 何时不用

- **展示他人已发布消息中的链接预览**：只读链接悬停预览请使用 [Hover card](/arc/hover-card)。
- **需要 `@人员` 或 `#频道` 联想补全**：请使用 [Mention input](/arc/mention-input)，或基于 [Token text editor](/arc/token-text-editor) 扩展自定义行内标记。
- **多段落富文本排版**：请使用 [Rich text editor](/arc/rich-text-editor)。
- **单个独立网址表单字段**：请使用带校验的 [Input](/arc/input)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Surfaces 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<LinkUnfurl Label="Message #trail-club"
            Placeholder="Message #trail-club"
            AutoExpand="true"
            AutoPlay="false"
            Resolver="@ResolveLinkAsync"
            SendHandler="@SendMessageAsync" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var composer = new LinkUnfurl
{
    Label = "Message #trail-club",
    Placeholder = "Message #trail-club",
    AutoExpand = true,
    AutoPlay = false,
    Resolver = async (url, ct) =>
    {
        var dto = await unfurlClient.FetchAsync(url, ct);
        return dto is null
            ? null
            : new LinkUnfurlPreview(url, dto.SiteName, dto.Title)
            {
                Description = dto.Description,
                Image = dto.CoverBitmap,
                ImageAlt = dto.CoverAlt,
            };
    },
    SendHandler = async message =>
    {
        await chatApi.PostMessageAsync(message.Text, message.Previews);
    },
};
```

### 解析器、发送流程与卡片状态

1. **网址识别规则**：识别以 `http://`、`https://` 或 `www.` 开头且主机名带点号和至少两位顶级域名的地址（跳过 `localhost:3000` 或残缺的 `https://x`）。`CurrentText` 与 `LinkUnfurlMessage.Text` 始终保留原始输入或粘贴的地址字符串。
2. **`Resolver` 与失败重试**：返回 `null` 时链接标记为 `LinkUnfurlStatus.Failed`（保留在行内且不展开卡片，点击胶囊或调用 `Retry(id)` 可重新发起抓取）。若用户移除链接或提前发送消息，传入的 `CancellationToken` 会自动取消。
3. **`SendHandler` 提交状态**：按 `Enter` 或点击发送按钮会触发 `SendRequested` 并等待 `SendHandler` 完成；请求期间输入框只读、发送按钮显示加载旋转器，成功后清空草稿并显示 1.6 s 对勾状态，抛出异常则在底部展示 `role="alert"` 错误提示并保留当前文本。
4. **手动展开与命令式控制**：将 `AutoExpand` 设为 `false` 可让解析完成的链接先收起在胶囊中，等待点击或 `Alt+Enter` 展开；可通过 `LinkAccent` 自定义展开链接的高亮色，并通过 `OnReady` 调用 `Paste`、`ExpandPreview`、`CollapsePreview`、`TogglePreview`、`RemoveLink`、`Clear`、`Replay` 与 `Send`。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **胶囊到卡片的连续形变**：单一物理弹簧同步驱动卡片裁剪矩形与预览栏高度——宽度领先扩展（`1 − (1 − p)^1.6`）、高度随后展开（`p^1.35`）、圆角从 `13` 过渡至 `18`，飞行途中浮起投影并在落定后消失。
- **向上拖拽收起**：向上拖拽卡片时 1:1 跟随手势，拖过 40% 高度或向上快速甩动即顺滑收起，未过阈值则带着当前速度弹回打开态。
- **动效等级**：全程由 `UIClock` 驱动且动画帧零 DOM 重建；在 **Reduced**、**Off** 或 `IsPaused = true` 模式下卡片直接展开/收起，加载扫光转为静态微色调。

## 无障碍与键盘

- 基于 `ITextInputClient` 的多行编辑器由 `Label` 命名并关联 `Labels.KeyHint` 作为操作说明；行内链接胶囊作为原子单位，一次 `Backspace` 或 `Delete` 即可整体删除。
- 收起的卡片移出命中测试与 Tab 顺序（若收起时焦点位于卡片内则自动退回编辑器）；`aria-live="polite"` 状态区播报链接添加、解析完成、卡片展开/折叠与移除事件，发送失败则播报强制性错误警告。

| 按键 | 操作 |
| --- | --- |
| `Space`（紧跟有效网址后） | 将紧邻的有效网址自动转换为加载中行内链接胶囊。 |
| `Alt+Enter` | 展开或折叠光标前方最近一个链接的预览卡片。 |
| `Backspace` / `Delete` | 光标紧邻链接胶囊时，一次性删除整个行内链接。 |
| `Shift+Enter` | 在消息输入框中插入换行符。 |
| `Enter` | 发送消息并执行 `SendHandler`。 |
| `ArrowLeft` / `ArrowRight` / `Home` / `End` | 在普通文本与原子链接胶囊间移动编辑光标。 |
| `Tab` / `Shift+Tab` | 在输入框、已展开卡片的操作按钮（折叠、移除、标题链接）、示例胶囊与发送按钮间导航。 |

## API 参考

`LinkUnfurl` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoExpand` | `bool` | `true` | 解析完成后是否立即自动展开预览卡片（设为 `false` 时需手动触发展开）。 |
| `AutoPlay` | `bool` | `true` | 挂载 `1.1s` 后若未交互且未暂停，是否自动填入首个示例链接演示。 |
| `IsPaused` | `bool` | `false` | 禁用自动演示、冻结加载扫光并令卡片瞬时展开与收起。 |
| `Label` | `string` | `"Message #trail-club"` | 多行消息输入框的无障碍名称。 |
| `Labels` | `LinkUnfurlLabels` | `Default` | 可本地化与自定义的提示文案、按钮标签与读屏播报模板。 |
| `LinkAccent` | `Color?` | `null` | 已展开行内链接胶囊的高亮色调覆盖（默认取 `--arc-accent`）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 单实例动效等级覆盖（默认读取 `ArcThemeManager.MotionLevel`）。 |
| `Placeholder` | `string` | `"Message #trail-club"` | 消息内容为空时显示的占位引导文本。 |
| `Speed` | `double` | `1` | 展开形变与模拟抓取的时间倍率（范围 `0.1..10`）。 |
| `Text` | `string?` | `null` | 初始或受控消息文本（为 `null` 且启用默认示例时填充示例消息）。 |
| `Width` | `double?` | `null` | 显式指定编辑器宽度（逻辑像素，默认最大响应式宽度 `576px`）。 |
| `Samples` | `IReadOnlyList<LinkUnfurlPreview>?` | `null` | 工具栏提供的示例链接按钮列表（`null` 使用内置示例，空列表隐藏示例区）。 |
| `OnLinkResolved` | `Action<LinkUnfurlPreview>?` | `null` | 链接成功解析出预览卡片数据时触发。 |
| `OnReady` | `Action<LinkUnfurl>?` | `null` | 挂载完成后回传组件实例，用于调用 `Paste`、`Replay`、`Send` 等方法。 |
| `OnSend` | `Action<string, IReadOnlyList<LinkUnfurlPreview>>?` | `null` | 发送消息时触发，传入 `(messageText, resolvedPreviews)`。 |
| `Resolver` | `Func<string, CancellationToken, Task<LinkUnfurlPreview?>>?` | `null` | 异步抓取链接元数据的回调；返回 `null` 标记为 `Failed`，自身为 `null` 时执行 `1.15s` 模拟抓取。 |
| `SendHandler` | `Func<LinkUnfurlMessage, Task>?` | `null` | 异步发送处理器：等待期间显示旋转加载态，异常时在底部展示错误提示。 |
| `Class` | `string?` | `null` | 合并到外层包装容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配特性字典。 |
| `CurrentText` | `string` | `""` | 只读属性，当前将所有行内胶囊还原为原始网址的完整消息文本。 |
| `IsSending` | `bool` | `false` | 只读属性，指示当前是否正在等待异步 `SendHandler` 完成。 |
| `Links` | `IReadOnlyList<LinkUnfurlLink>` | `[]` | 只读属性，按文档出现顺序排列的链接对象集合。 |
| `SendError` | `string?` | `null` | 只读属性，最近一次发送失败的错误消息，无错误时为 `null`。 |

事件：`SendRequested`、`LinkAdded`、`LinkResolved`、`LinkRemoved`、`PreviewToggled`。公开方法：`Paste(string address)`、`ExpandPreview(string id)`、`CollapsePreview(string id)`、`TogglePreview(string id)`、`Retry(string id)`、`RemoveLink(string id)`、`Clear()`、`Replay()`、`Send()`。

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用扫光动画、标题上滚、图标弹出与胶囊到卡片的连续 FLIP 形变。 |
| `Reduced` | `1` | 减弱动效：关闭加载扫光动效，卡片改为瞬时展开与收起。 |
| `Off` | `2` | 关闭全部动效，输入框高度与卡片状态立即切换到位。 |

### `LinkUnfurlStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Loading` | `0` | 正在异步获取预览元数据：行内胶囊显示短地址、扫光条与呼吸地球图标。 |
| `Ready` | `1` | 预览解析成功：胶囊显示网站图标与标题，并可展开为预览卡片。 |
| `Failed` | `2` | 未能获取预览或 `Resolver` 返回 `null`：保留地址文本且无卡片，点击可重试。 |

### `LinkUnfurlLink`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 该链接胶囊在编辑器内的唯一标识符。 |
| `Url` | `string` | `—` | 规范化后的完整 URL（裸 `www.` 前自动补全 `https://`）。 |
| `Address` | `string` | `—` | 用户在消息中实际输入或粘贴的原始地址文本。 |
| `Status` | `LinkUnfurlStatus` | `Loading` | 当前解析状态（`Loading`、`Ready` 或 `Failed`）。 |
| `Preview` | `LinkUnfurlPreview?` | `null` | 解析得到的 `LinkUnfurlPreview` 实例，加载中或失败时为 `null`。 |
| `IsExpanded` | `bool` | `false` | 该链接对应的预览卡片当前是否处于展开或正在展开状态。 |

### `LinkUnfurlMessage`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | 所有行内链接还原为原始地址后的完整消息正文。 |
| `Previews` | `IReadOnlyList<LinkUnfurlPreview>` | `—` | 按链接在正文中出现顺序排列的已解析预览列表。 |

### `LinkUnfurlPreview`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Address` | `string` | `—` | 用于匹配粘贴链接的原始网址字符串。 |
| `SiteName` | `string` | `—` | 展示在卡片页眉的站点或发布方名称。 |
| `Title` | `string` | `—` | 展示在行内胶囊及卡片链接标题上的页面标题。 |
| `Description` | `string` | `""` | 显示在卡片标题下方的一至两行摘要说明。 |
| `ArtKind` | `int` | `0` | 省略 `Image` 与 `ArtworkPainter` 时使用的内置程序化插画编号。 |
| `Url` | `string` | `—` | 点击卡片标题时跳转的目标规范化 URL。 |
| `Site` | `string` | `—` | `SiteName` 的显示别名属性。 |
| `Image` | `Bitmap?` | `null` | 按 `1.91:1` 比例裁切展示的可选分享封面位图。 |
| `ImageAlt` | `string?` | `null` | `Image` 的无障碍替代文本（为空时视为装饰图）。 |
| `Favicon` | `Bitmap?` | `null` | 在行内胶囊与卡片页眉共用的 `16px` 站点图标位图。 |
| `ArtworkPainter` | `Action<DrawingContext, Rect>?` | `null` | 绘制 `1.91:1` 分享封面区域的自定义矢量回调。 |
| `FaviconPainter` | `Action<DrawingContext, Rect>?` | `null` | 绘制方形站点图标槽位的自定义矢量回调。 |
| `HasMedia` | `bool` | `false` | 指示该预览是否包含封面插画或图片媒体。 |
| `Monogram` | `string` | `—` | 未提供图标时取 `SiteName` 首字母绘制的大写缩写块。 |

### `LinkUnfurlLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `KeyHint` | `string` | `—` | 绑定为输入框无障碍描述的键盘快捷键说明文本。 |
| `Send` | `string` | `"Send"` | 空闲状态发送按钮的无障碍标签。 |
| `Sending` | `string` | `"Sending"` | `SendHandler` 运行期间发送按钮的标签与状态。 |
| `Try` | `string` | `"Try"` | 工具栏示例链接按钮组前方的前缀提示词。 |
| `SamplesGroup` | `string` | `—` | 包裹工具栏示例胶囊按钮的无障碍分组名称。 |
| `SamplePaste` | `Func<string, string>` | `—` | 尚未粘贴入消息的示例按钮无障碍标签格式。 |
| `SampleLoading` | `Func<string, string>` | `—` | 链接正在抓取中的示例按钮无障碍标签格式。 |
| `SampleCollapse` | `Func<string, string>` | `—` | 对应卡片当前已展开时示例按钮的无障碍标签格式。 |
| `SampleShow` | `Func<string, string>` | `—` | 对应卡片已解析但收起时示例按钮的无障碍标签格式。 |
| `LinkLoading` | `Func<string, string>` | `—` | 加载中行内链接胶囊的状态描述文本。 |
| `LinkReady` | `Func<string, string, string>` | `—` | 解析就绪链接胶囊的状态描述文本（`site`、`title`）。 |
| `LinkFailed` | `Func<string, string>` | `—` | 解析失败链接胶囊的状态描述文本。 |
| `Card` | `Func<string, string, string>` | `—` | 已展开预览卡片的无障碍区域名称（`site`、`title`）。 |
| `CollapsePreview` | `Func<string, string>` | `—` | 卡片收起按钮的无障碍标签。 |
| `RemoveLink` | `Func<string, string>` | `—` | 卡片移除按钮（同时删除正文链接）的无障碍标签。 |
| `AnnounceAdded` | `Func<string, string>` | `—` | 地址转换为行内链接胶囊时的实时播报格式。 |
| `AnnounceShown` | `Func<string, string, string>` | `—` | 预览卡片展开时的实时播报格式。 |
| `AnnounceReady` | `Func<string, string, string>` | `—` | 链接预览解析完成时的实时播报格式。 |
| `AnnounceCollapsed` | `Func<string, string>` | `—` | 预览卡片收起回胶囊时的实时播报格式。 |
| `AnnounceRemoved` | `Func<string, string>` | `—` | 链接及其预览卡片被移除时的实时播报格式。 |

## 相关组件

- [Mention input](/arc/mention-input)：支持 `@人员` 与 `#频道` 联想补全的行内标记输入框。
- [Token text editor](/arc/token-text-editor)：用于构建自定义嵌入式行内令牌的底层编辑器。
- [Rich text editor](/arc/rich-text-editor)：适合长篇格式文档编写的轻量富文本编辑器。
- [Hover card](/arc/hover-card)：在悬停或聚焦已发布链接时显示预览浮层。
- [Input](/arc/input)：适合单个独立 URL 表单校验的基础单行输入框。

## 源码

- `src/AwA.Arc.Special.Surfaces/Surfaces/LinkUnfurl.cs`
- NuGet 包：`AwAUI.Arc.Special`
