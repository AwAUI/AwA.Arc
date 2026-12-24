---
title: "卡片展开文章"
summary: "编辑风格的故事卡片网格：通过共享元素 FLIP 弹簧物理顺滑生长为居中长文阅读面板，下拉或按 Esc 可飞回原位。"
---

<Demo name="CardToArticle" />

## 何时使用

`CardToArticle` 将一组图文故事卡片与文章阅读层连成一体。每张卡片按照宽度等比例绘制裁切头图、底部渐暗遮罩、磨砂标签胶囊、均衡换行标题与阅读时长，使卡片与文章头图在两种尺度下保持完全一致的几何构图。点击任意卡片时，阅读面板会沿临界阻尼弹簧直接从卡片位置长大展开，背景模糊虚化，正文错峰上浮，右上角弹出磨砂关闭按钮；向下拉动、按 `Escape` 或点击关闭按钮即可沿原路径飞回并准确落回网格槽位。

- **期刊杂志、博客与通讯专栏**：让文章阅读像浏览卡片的自然延续，避免页面生硬跳转。
- **产品内更新故事与专题指南**：读者点击卡片查看详尽说明后，能够丝滑回到原浏览位置。
- **触控友好的阅读体验**：文章滚动到顶部后继续下拉即可自然关闭阅读面板。

## 何时不用

- **包含数十篇文章的长信息流或归档页**：网格无虚拟化分页机制，长列表请改用带独立路由的 [Blog grid](/arc/blog-grid) 或列表页。
- **不以大图封面为主的纯文本卡片**：形变效果依赖相同 `AspectRatio` 的封面图衔接；纯文字卡片请使用 [Card](/arc/card) 或 [Expandable card](/arc/expandable-card)。
- **需要交互输入或表单编辑**：阅读面板专为长文与只读 `BodyNode` 展示设计，表单请放入 [Dialog](/arc/dialog) 或 [Bottom sheet](/arc/bottom-sheet)。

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

<CardToArticle Items="@_stories"
               OpenItemId="@_openId"
               AspectRatio="1.5"
               OpenItemChanged="@HandleOpenChanged" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var stories = new CardToArticle
{
    AspectRatio = 4.0 / 3.0,
    ColumnBreakpoint = 520.0,
    Items =
    [
        new CardToArticleItem(
            Id: "dawn-ridge",
            Tag: "Field guide",
            Title: "Walking the ridge before first light",
            Meta: "4 min read",
            Author: "Noor Haddad",
            Published: "Oct 12",
            Body: "The trail begins where the cedar fence meets the fog.\n\n> Patience is the lightest thing you can pack.")
        {
            ImageAlt = "Misty coastal ridge at dawn",
        },
    ],
    OpenItemChanged = args => eventLog.Add($"{args.OldId} -> {args.NewId} ({args.Reason})"),
};
```

### 结构、正文排版与受控状态

- **网格与阅读面板**：容器宽于 `ColumnBreakpoint`（默认 `520px`）时呈双列（间距 `16px`），不高于该宽度时自动切换单列（间距 `12px`），整体最大宽度 `680px`（可通过 `Width` 覆盖）。打开的文章通过 `Portal` 挂载在 `55%` 模糊背景遮罩之上，顶部配备 `3px` 强调色阅读进度条、头图、作者署名栏（支持 `Avatar` 位图或首字母圆形徽章）、正文及 `36px` 磨砂关闭按钮。
- **正文格式与自定义内容**：`CardToArticleItem.Body` 按空行分段，以 `"> "` 开头的段落渲染为带强调色竖线的引文。也可设置 `BodyNode` 嵌入任意 AwAUI 节点，或借助 `BodyData` + `BodyTemplate` 构建强类型模板。
- **受控与命令式控制**：双向绑定或控制 `OpenItemId`（关闭时为 `null`），通过 `OpenItemChanged` 获取包含 `CardToArticleChangeReason` 的状态变化详情，或直接调用 `Open(id)` 与 `Close()`。全部提示文案可通过 `Labels`（`CardToArticleLabels`）本地化。

### 下拉关闭手势

- **鼠标与手写笔**：拖拽文章顶部头图即可下拉；释放距离超过 `120px` 或向下甩动速度超过 `600 px/s` 即关闭，否则弹簧回弹。
- **触摸与滚轮**：滚动到文章顶部后继续下拉，或在顶部通过滚轮/触控板向上滚动（按 `0.6×` 距离换算下拉），越过 `120px` 即关闭文章。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **共享元素 FLIP 弹簧**：打开时文章面板沿 `0.52s` 临界阻尼弹簧直接从被点击卡片的位置盒长出，同步对正文做逆向缩放抵消并补偿非等比缩放圆角；关闭时沿 `0.44s` 弹簧飞回卡片最新测量位置，并在半途打断时完整保留当前速度实现顺滑掉头。
- **错峰进场节奏**：遮罩在 `350ms` 内淡入，正文延迟 `135ms` 后上浮 `16px` 淡入，关闭按钮延迟 `175ms` 后弹出。
- **动效等级**：遵循 `MotionLevel`、`ReducedMotion` 或 `ArcThemeManager.MotionLevel`。**Reduced** 下停用悬停抬升与飞跃形变并改为原地淡入淡出（下拉手势仍跟随手指）；**Off** 下所有开关立即到位。

## 无障碍与键盘

- 每张故事卡片作为按钮暴露由 `Labels.CardName` 生成的名称及 `aria-expanded`；展开后的文章面板作为模态对话框（`role="dialog"`、`aria-modal="true"`）以 `Labels.ArticleName` 命名，头图替代文本取自 `ImageAlt`。
- 打开文章时焦点自动移入弹窗内部，关闭时准确归还给触发该文章的源卡片。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在网格卡片间移动焦点，或将焦点约束在已打开的文章对话框内。 |
| `Enter` / `Space` | 打开聚焦的故事卡片，或在文章内激活关闭按钮。 |
| `ArrowUp` / `ArrowDown` | 将文章正文向上或向下滚动 `40px`。 |
| `PageUp` / `PageDown` | 将文章正文向上或向下翻滚约一屏高度。 |
| `Home` / `End` | 跳至文章开头或末尾。 |
| `Escape` | 关闭当前文章并返回焦点至对应卡片。 |

## API 参考

`CardToArticle` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AspectRatio` | `double` | `1.333` | 卡片与文章头图共用的宽高比（默认 `4:3`）。 |
| `ColumnBreakpoint` | `double` | `520` | 网格从双列切换为单列的容器宽度阈值（逻辑像素）。 |
| `DismissOnBackdropClick` | `bool` | `true` | 点击文章面板外侧的模糊遮罩是否关闭文章。 |
| `Labels` | `CardToArticleLabels` | `Default` | 可自定义与本地化的关闭按钮、卡片及对话框无障碍名称集合。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 单实例动效等级覆盖（默认读取 `ArcThemeManager.MotionLevel`）。 |
| `OpenItemId` | `string?` | `null` | 受控当前打开的故事 `Id`（关闭时为 `null`）。 |
| `ReducedMotion` | `bool?` | `null` | 便捷的减弱动效布尔覆盖属性。 |
| `Width` | `double?` | `null` | 显式容器宽度（逻辑像素，默认自适应 `100%` 并限制最大 `680px`）。 |
| `Items` | `IReadOnlyList<CardToArticleItem>?` | `null` | 按网格顺序展示的故事集合（默认使用内置 4 篇示例故事）。 |
| `BodyTemplate` | `Func<object?, Node?>?` | `null` | 根据 `CardToArticleItem.BodyData` 构建正文节点的可选模板函数。 |
| `OnOpenItemChanged` | `Action<CardToArticleItem?>?` | `null` | 展开文章改变时触发，传入新打开的 `CardToArticleItem` 或 `null`。 |
| `OpenItemChanged` | `Action<CardToArticleOpenChangedEventArgs>?` | `null` | 展开状态改变时触发，附带 `OldId`、`NewId` 与触发原因 `Reason`。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配特性字典。 |
| `CurrentOpenItemId` | `string?` | `null` | 只读属性，当前逻辑上处于打开状态的故事 `Id`。 |
| `OpenItem` | `CardToArticleItem?` | `null` | 只读属性，当前打开的 `CardToArticleItem` 实例。 |

公开方法：`Open(string id)`、`Close()`。

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整运行共享元素 FLIP 弹簧、背景模糊渐变与正文错峰浮现。 |
| `Reduced` | `1` | 减弱动效：取消悬停抬升与卡片飞跃，改为原地淡入淡出。 |
| `Off` | `2` | 关闭全部动效，文章立即打开或关闭。 |

### `CardToArticleChangeReason`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Programmatic` | `0` | 由 `OpenItemId` 变更或调用 `Open(id)`/`Close()` 触发。 |
| `Click` | `1` | 指针点击或轻触故事卡片。 |
| `Keyboard` | `2` | 按下 `Enter` 或 `Space` 激活聚焦的故事卡片。 |
| `CloseButton` | `3` | 点击文章右上角圆形关闭按钮。 |
| `Escape` | `4` | 按下 `Escape` 键关闭文章。 |
| `Drag` | `5` | 向下拉过关闭阈值或快速下甩。 |
| `Wheel` | `6` | 滚轮或触控板在文章顶部继续向上拉动超过阈值。 |
| `Backdrop` | `7` | 点击阅读面板外侧的磨砂背景遮罩。 |

### `CardToArticleItem`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 用于 `OpenItemId` 与 `Open(id)` 匹配的唯一稳定标识符。 |
| `Tag` | `string` | `""` | 显示在头图左上角的简短分类标签胶囊。 |
| `Title` | `string` | `""` | 叠加在底部暗角遮罩上的均衡标题与文章主标题。 |
| `Meta` | `string` | `""` | 显示在标题下方的简短元信息（如阅读时长）。 |
| `Author` | `string` | `""` | 文章署名栏展示的作者姓名。 |
| `Published` | `string` | `""` | 文章署名栏展示的发布日期或期号。 |
| `Body` | `string` | `""` | 文章正文（空行分段，以 `"> "` 开头的段落渲染为引文块）。 |
| `SceneIndex` | `int` | `0` | 未提供 `Image` 与 `Artwork` 时使用的内置程序化插画索引。 |
| `ImageAlt` | `string?` | `null` | 头图或插画的无障碍替代描述文本。 |
| `Image` | `Bitmap?` | `null` | 可选封面裁切位图，同时用于卡片与文章头图。 |
| `Artwork` | `Action<DrawingContext, Rect>?` | `null` | 可选自定义矢量绘制委托，直接绘制至头图区域。 |
| `Avatar` | `Bitmap?` | `null` | 可选作者头像位图（为 `null` 时渲染带序列底色的首字母圆形徽章）。 |
| `BodyNode` | `Node?` | `null` | 替代 `Body` 纯文本渲染的自定义 AwAUI 节点。 |
| `BodyData` | `object?` | `null` | 配合 `BodyTemplate` 渲染的任意强类型正文数据对象。 |

### `CardToArticleLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Close` | `string` | `"Close article"` | 文章内关闭按钮的无障碍名称。 |
| `CardName` | `Func<CardToArticleItem, string>` | `"{Title}, {Meta}"` | 生成每张网格卡片无障碍名称的委托。 |
| `ArticleName` | `Func<CardToArticleItem, string>` | `"{Title}"` | 生成展开文章模态对话框无障碍名称的委托。 |

### `CardToArticleOpenChangedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldId` | `string?` | `null` | 变更前打开的文章 `Id`（关闭状态下为 `null`）。 |
| `NewId` | `string?` | `null` | 变更后打开的文章 `Id`（关闭状态下为 `null`）。 |
| `Reason` | `CardToArticleChangeReason` | `—` | 导致本次打开状态变更的具体原因枚举。 |

## 相关组件

- [Card](/arc/card)：无头图形变的通用内容卡片容器。
- [Expandable card](/arc/expandable-card)：在原容器内就地展开详情的可展开卡片。
- [Bottom sheet](/arc/bottom-sheet)：支持拖拽关闭的独立移动端底部滑出面板。
- [Dialog](/arc/dialog)：适用于确认操作与表单输入的居中模态对话框。
- [Holo card](/arc/holo-card)：5:7 彩虹全息收藏卡，支持指针倾斜与双面翻转。

## 源码

- `src/AwA.Arc.Special.Surfaces/Surfaces/CardToArticle.cs`
- NuGet 包：`AwAUI.Arc.Special`
