---
title: "分享面板"
summary: "就地变形的分享体验：分享按钮弹簧伸展为 384 px 分享面板，支持链接复制、权限手风琴、异步渠道发布与头像飞入收件人标签，发送后收拢为带“撤销”与“完成”的 304 px 确认卡片，并在手机端自动变为可拖拽底部面板。"
---

<Demo name="ShareSheet" />

## 何时使用

`ShareSheet` 是放置在页头或工具栏中的分享触发按钮，点击后同一块表面直接伸展为完整的分享卡片。相比弹出割裂的新窗口，胶囊触发器会平滑扩张成 `384 px` 面板，包含 `Title` 标题、去除协议前缀的可复制 `Link` 行（带绿色 `Copied` / `Retry` 反馈）、可折叠 `AccessLevels` 权限列表、带异步旋转状态的 `Channels` 发布渠道、基于 OKLCH 随机种子生成渐变头像且选中后头像飞入上方标签行的 `People` 联系人，以及带数字滚动的发送按钮；发送成功后收拢为包含 `Undo` 和 `Done` 的 `304 px` 确认卡。在 `<= 520 px` 视口（`SheetOnPhones`）下自动转为可下拉关闭的底部抽屉面板。

- **高频传阅的协同内容**：文档、白板或设计稿头部栏的就地分享入口。
- **链接权限与联系人一站式分发**：在同一张卡片内复制链接、调整访问权限并发送给常用同事。
- **两到三个异步发布渠道**：邮件、团队群聊或动态发布按钮，各自独立反馈加载与结果。

## 何时不用

- **只需要复制链接地址**：在链接旁放置轻量的 [Copy button](/arc/copy-button) 即可。
- **精细的逐人权限角色管理或通讯录检索**：请配合 [Dialog](/arc/dialog) 使用 [Share access](/arc/share-access)。
- **纯去向列表且无需选择收件人**：使用 [Dropdown menu](/arc/dropdown-menu) 或 [Popover](/arc/popover) 更简洁。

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

<ShareSheet Title="季度设计评审"
            Link="https://example.com/doc/quarterly-review"
            Access="team"
            Align="ShareSheetAlign.End"
            AccessLevels="@(new ShareSheetAccess[]
            {
                new() { Value = "private", Label = "仅限指定成员", Description = "只有你添加的人可以查看", Glyph = ArcIcons.Lock },
                new() { Value = "team", Label = "团队成员", Description = "团队内所有人均可评论", Glyph = ArcIcons.Users }
            })"
            Channels="@(new ShareSheetChannel[]
            {
                new() { Id = "email", Label = "邮件", DoneLabel = "已发送", Glyph = ArcIcons.Mail },
                new() { Id = "chat", Label = "群聊", DoneLabel = "已推送", Glyph = ArcIcons.MessageCircle }
            })"
            People="@(new ShareSheetPerson[]
            {
                new() { Id = "ada", Name = "Ada Moreno", Role = "设计" },
                new() { Id = "ravi", Name = "Ravi Kapoor", Role = "产品" }
            })" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var sheet = new ShareSheet
{
    Title = "Q4 Design System",
    Link = "https://arc.design/s/q4-system",
    Align = ShareSheetAlign.Start,
    SendHandler = async (submission, ct) =>
    {
        await ShareWithRecipientsAsync(submission.People, submission.Access?.Value, ct);
    },
    ChannelHandler = async (channel, ct) =>
    {
        await PostToChannelAsync(channel.Id, ct);
    },
    OnSent = submission => Console.WriteLine($"已分享给 {submission.People.Count} 位成员"),
    OnSendUndone = _ => Console.WriteLine("已撤回本次分享"),
};
```

### 异步发布、锚点对齐与可选区块

- **异步发送与渠道发布**：`SendHandler` 接收 `ShareSheetSubmission`（`People`、`Access`）与 `CancellationToken`。执行期间发送按钮显示加载圈；抛出异常时显示错误提示并保留已选收件人；完成后触发 `OnSent` 并滑入带 `Undo`（触发 `OnSendUndone`）和 `Done` 的确认卡。`ChannelHandler` 同理会在通道按钮上旋转并在成功后切换为 `DoneLabel` 持续两秒。
- **剪贴板与按需裁剪区块**：不传 `Link` 或为 `AccessLevels`、`Channels`、`People` 传入空列表 `[]` 会隐藏对应区块（传 `null` 则加载内置示例数据）。`ClipboardCopyHandler` 可覆盖默认剪贴板逻辑，返回 `false` 时按钮切换为 `CopyRetry`（`"Retry"`）。
- **锚点对齐与命令式接口**：`Align` 控制面板相对按钮的展开锚点（`Start`、`End`、`Center`，并自动防溢出视口）。可通过 `IsOpen` + `OnOpenChanged` 受控管理，或调用 `Open()`、`Close()`、`Pick(person)`、`Unpick(person)`、`TogglePerson(person)`、`ChooseAccess(access)` 与 `SetAccessListOpen(bool)`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 按钮（`Button`）、分享面板（`Panel`）和确认卡（`Sent`）共用单张 `DrawingSurface` 变形容器，每帧零 DOM 重建：切换面时宽高、圆角与底色在弹簧上连续变化，内容则以模糊交叉淡化切换（按钮与面板间为缩放，面板与确认卡间为 `32 px` 横向推拉）。
- 选中成员时，其头像副本会沿弧线飞越舞台上方落入新建收件人标签；移除标签时，后续标签平滑弹簧补位。
- 发送按钮人数随增删滚动变化；未选人直接点击发送时，收件人行会触发刚性横向轻晃提醒。
- 遵循 `ArcThemeManager.MotionLevel`（或单实例 `MotionLevel`）：**Full** 启用全部弹簧变形、头像飞入、数字滚动、空提交轻晃与底部抽屉手势物理；**Reduced** 改用原地淡入淡出且不触发飞入或轻晃；**Off** 立即切换。

| 变化 | Full | Reduced | Off |
| --- | --- | --- | --- |
| 打开、确认、收拢 | 尺寸弹簧配合模糊与缩放交叉淡化 | 尺寸直接到位，面板淡入淡出 | 立即切换 |
| 面板 ↔ 确认卡片 | `32 px` 横向滑入配合模糊切换 | 透明度交叉淡化 | 立即切换 |
| 选中成员 | 头像副本飞入收件人标签 | 标签淡入 | 立即显示 |
| 发送人数数字 | 里程表数字滚动 | 直接替换 | 直接替换 |
| 未选人点击发送 | 收件人行刚性横向轻晃 | 无位移动作 | 无位移动作 |
| 手机端底部面板 | 向上滑入并跟随把手拖拽速度 | 淡入出现 | 立即出现 |

## 无障碍与键盘

- 分享按钮暴露 `aria-expanded` 与 `aria-label`；打开面板时焦点自动移至复制按钮（或首个可用控件），发送完成后焦点移至“完成”，关闭后归还分享按钮。
- 权限手风琴暴露 `role="listbox"` / `role="option"`、`aria-selected` 与漫游焦点；联系人按钮提供完整全名（`DisplayName`）与 `aria-pressed`，收件人移除按钮标明被移除人姓名。
- 复制链接、增删成员、渠道发送结果、发送失败与撤销等操作均通过礼貌型实时区域（`aria-live="polite"`）播报。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| `Enter` / `Space` | 在分享按钮上打开面板，或在面板内激活当前聚焦的控件。 |
| `Tab` / `Shift+Tab` | 依次经过关闭按钮、复制、权限行、渠道、联系人、已选标签与发送（或撤销/完成）。 |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | 当权限列表展开时，在权限选项间移动（首尾循环）。 |
| `Home` / `End` | 在展开的权限列表中跳到第一项或最后一项。 |
| `Escape` | 若权限列表展开则先收起列表，否则将面板或底部抽屉折叠回分享按钮。 |

## 响应式表现

- 浮动面板默认宽 `384 px`、确认卡片宽 `304 px`，且均自动限制不超过 `视口宽度 - 32 px`。
- 当视口宽度 `<= 520 px` 且 `SheetOnPhones="true"`（默认）时，自动切换为四周留 `8 px` 边距、带半透明遮罩的固定底部面板；向下拖拽把手超过 `120 px` 或向下轻甩即可关闭，未达阈值则弹回原位。

## API 参考

`ShareSheet` 的公开属性、回调与状态属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Q4 Design System"` | 显示在面板标题栏的项目名称（经由 `Labels.Title` 格式化）。 |
| `Link` | `string?` | `"https://arc.design/s/q4-system"` | 显示在复制行中的分享链接；设为空或 null 可隐藏该行。 |
| `Label` | `string` | `"Share"` | 胶囊触发按钮上的文本标签。 |
| `Glyph` | `SvgDocument?` | `ArcIcons.Share` | 触发按钮标签前的 24 × 24 描边图标；为 null 时仅显示文字。 |
| `Access` | `string?` | `null` | 当前选中的 `ShareSheetAccess.Value`；为空或未匹配时回退至第一项权限。 |
| `Align` | `ShareSheetAlign` | `ShareSheetAlign.Start` | 浮动面板相对触发按钮的展开对齐锚点。 |
| `SheetOnPhones` | `bool` | `true` | 当视口宽度 `<= 520 px` 时是否自动转为可拖拽底部面板。 |
| `IsOpen` | `bool?` | `null` | 可选的受控展开状态。 |
| `CloseOnOutsideClick` | `bool` | `true` | 点击浮动面板外部时是否自动折叠回按钮。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的单实例动效等级覆盖。 |
| `People` | `IReadOnlyList<ShareSheetPerson>?` | `null` | 推荐分享联系人列表；传 `null` 显示 5 位内置示例，传空列表 `[]` 隐藏该区。 |
| `AccessLevels` | `IReadOnlyList<ShareSheetAccess>?` | `null` | 链接权限选项列表；传 `null` 使用 3 项默认权限，传 `[]` 隐藏该行。 |
| `Channels` | `IReadOnlyList<ShareSheetChannel>?` | `null` | 发布渠道胶囊列表；传 `null` 使用 3 项默认渠道，传 `[]` 隐藏该行。 |
| `Labels` | `ShareSheetLabels` | `ArcLocalization` | 可自定义的文案模板与屏幕阅读器播报文本集合。 |
| `SendHandler` | `Func<ShareSheetSubmission, CancellationToken, Task>?` | `null` | 点击发送时等待的异步委托；抛出异常时显示 `Labels.SendFailed`。 |
| `ChannelHandler` | `Func<ShareSheetChannel, CancellationToken, Task>?` | `null` | 点击发布渠道时等待的异步委托；抛出异常时显示 `Labels.ChannelFailed`。 |
| `ClipboardCopyHandler` | `Func<string, Task<bool>>?` | `null` | 可选的剪贴板写入委托覆盖（返回 `false` 时显示 `Labels.CopyRetry`）。 |
| `OnAccessChanged` | `Action<string?>?` | `null` | 用户切换权限选项时触发。 |
| `OnOpenChanged` | `Action<bool>?` | `null` | 面板打开或关闭状态变更时触发。 |
| `OnLinkCopied` | `Action<string, ShareSheetAccess?>?` | `null` | 复制链接到剪贴板成功后触发。 |
| `OnChannelShared` | `Action<ShareSheetChannel>?` | `null` | 渠道异步发布成功后触发。 |
| `OnSent` | `Action<ShareSheetSubmission>?` | `null` | 发送成功完成后触发。 |
| `OnSendUndone` | `Action<ShareSheetSubmission>?` | `null` | 在确认卡片上点击“撤销”撤回上次发送时触发。 |
| `OnReady` | `Action<ShareSheet>?` | `null` | 组件挂载完成时传入实例的可选回调。 |
| `IsCurrentlyOpen` | `bool` | `—` | 面板或确认卡片当前是否处于展开状态（只读）。 |
| `CurrentFace` | `ShareSheetFaceKind` | `—` | 当前激活的视图面（`Button`、`Panel` 或 `Sent`，只读）。 |
| `IsSending` | `bool` | `—` | `SendHandler` 异步任务是否正在执行（只读）。 |
| `IsBottomSheetMode` | `bool` | `—` | 当前是否处于窄屏底部抽屉模式（只读）。 |
| `SelectedPeople` | `IReadOnlyList<ShareSheetPerson>` | `—` | 按选中顺序排列的已选收件人列表（只读）。 |
| `ChosenAccess` | `ShareSheetAccess?` | `—` | 当前生效的访问权限对象（只读）。 |
| `LastAnnouncement` | `string` | `—` | 最近一次礼貌型实时区域播报文本（只读）。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性集合。 |

## 配套类型

### `ShareSheetPerson`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 稳定联系人标识（同时作为确定性 OKLCH 渐变头像种子）。 |
| `Name` | `string` | `""` | 显示在悬停提示和无障碍标签中的完整姓名。 |
| `Role` | `string?` | `null` | 显示在姓名下方的可选职位/角色副标题。 |
| `AccentColor` | `Color?` | `null` | 可选的生成头像渐变色调覆盖。 |
| `Avatar` | `Bitmap?` | `null` | 可选头像位图；为空时自动绘制基于 `Id` 种子的三色 OKLCH 渐变。 |
| `Tag` | `object?` | `null` | 挂载在联系人上的自定义业务载荷。 |
| `ShortName` | `string` | `—` | 提取自 `Name` 的首个词，显示在头像下方与收件人标签中。 |
| `DisplayName` | `string` | `—` | 完整显示名称，空白时回退为 `Id`。 |
| `Initials` | `string` | `—` | 根据 `Name` 提取的一位或两位首字母缩写。 |

### `ShareSheetAccess`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | 与 `ShareSheet.Access` 匹配的权限选项值。 |
| `Label` | `string` | `""` | 显示在手风琴与汇总行中的权限名称。 |
| `Description` | `string?` | `null` | 显示在标题下方的权限详细说明。 |
| `Glyph` | `SvgDocument?` | `null` | 可选的 24 × 24 权限图标。 |

### `ShareSheetChannel`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 传递给 `ChannelHandler` 与 `OnChannelShared` 的渠道标识符。 |
| `Label` | `string` | `""` | 渠道胶囊按钮在静止态下的标签。 |
| `DoneLabel` | `string` | `"Done"` | 发布成功后临时显示两秒的完成文案。 |
| `Glyph` | `SvgDocument?` | `null` | 渠道按钮上的可选 24 × 24 矢量图标。 |

### `ShareSheetSubmission`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `People` | `IReadOnlyList<ShareSheetPerson>` | `—` | 点击发送时已选中的所有收件人列表。 |
| `Access` | `ShareSheetAccess?` | `—` | 提交时当前生效的访问权限级别。 |

### `ShareSheetLabels`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `Func<string, string>` | `"Share “{0}”"` | 根据 `ShareSheet.Title` 生成面板标题的格式化函数。 |
| `Close` | `string` | `"Close"` | 关闭按钮的无障碍名称。 |
| `Copy` | `string` | `"Copy"` | 链接复制按钮在静止态的文本。 |
| `Copied` | `string` | `"Copied"` | 复制成功后的确认文本。 |
| `CopyRetry` | `string` | `"Retry"` | 剪贴板写入失败或返回 `false` 时显示的重试文本。 |
| `CopyLink` | `string` | `"Copy link"` | 复制按钮的无障碍描述。 |
| `AccessList` | `string` | `"Link access"` | 权限列表容器的无障碍名称。 |
| `Channels` | `string` | `"Post to"` | 发布渠道行上方的分组标题。 |
| `ChannelFailed` | `string` | `"Failed"` | `ChannelHandler` 抛出异常时临时显示的失败文本。 |
| `Recipients` | `string` | `"Recipients"` | 已选收件人标签行的无障碍名称。 |
| `RecipientsHint` | `string` | `"Tap a person to add them"` | 尚未选择任何人时显示的引导提示。 |
| `People` | `string` | `"Suggested people"` | 推荐联系人头像行上方的标题。 |
| `Remove` | `Func<string, string>` | `"Remove {0}"` | 收件人标签移除按钮的无障碍标签模板。 |
| `Send` | `string` | `"Send"` | 未选择收件人时发送按钮的默认文本。 |
| `SendTo` | `Func<int, string>` | `"Send to {0} people"` | 选中一位或多位收件人时发送按钮的格式化文本。 |
| `Sending` | `string` | `"Sending"` | `SendHandler` 执行期间加载圈旁显示的文本。 |
| `SendFailed` | `string` | `"Not sent. Check the connection and try again."` | `SendHandler` 抛出异常时显示的失败提示。 |
| `SentTitle` | `Func<IReadOnlyList<ShareSheetPerson>, string>` | `"Shared with ..."` | 根据收件人列表生成确认卡片标题的格式化函数。 |
| `SentDetail` | `Func<ShareSheetAccess?, string>` | `"{Label} · {Description}"` | 根据所选权限生成确认卡片副标题的格式化函数。 |
| `Undo` | `string` | `"Undo"` | 确认卡片上撤销按钮的标签。 |
| `Done` | `string` | `"Done"` | 确认卡片上完成按钮的标签。 |
| `LinkCopiedAnnouncement` | `string` | `"Link copied to the clipboard"` | 链接复制成功后的无障碍播报文本。 |
| `CopyFailedAnnouncement` | `string` | `"The link could not be copied"` | 链接复制失败时的无障碍播报文本。 |
| `AddedAnnouncement` | `Func<string, string>` | `"Added {0}"` | 选中联系人时的无障碍播报模板。 |
| `RemovedAnnouncement` | `Func<string, string>` | `"Removed {0}"` | 移除联系人时的无障碍播报模板。 |
| `NobodyAnnouncement` | `string` | `"Add at least one person first"` | 未选人直接发送时的无障碍播报文本。 |
| `ChannelAnnouncement` | `Func<string, string, string>` | `"{0}: {1}"` | 渠道发布结果的无障碍播报模板。 |
| `UndoneAnnouncement` | `string` | `"Share taken back; nothing went out"` | 点击撤销后的无障碍播报文本。 |

### `ShareSheetAlign`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `End` | `0` | 锚定按钮顶部终点角，向起点方向与下方展开。 |
| `Start` | `1` | 锚定按钮顶部起点角，向终点方向与下方展开。 |
| `Center` | `2` | 以触发按钮中心为锚点对称展开与收拢。 |

### `ShareSheetFaceKind`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Button` | `0` | 紧凑的胶囊形分享触发按钮。 |
| `Panel` | `1` | 展开的分享面板（标题、链接/权限卡片、渠道、收件人、联系人与发送）。 |
| `Sent` | `2` | 发送成功后的确认卡片（叠放头像、成功徽章、撤销与完成）。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整变形弹簧、头像飞入、数字滚动、轻晃提醒与底部抽屉物理效果。 |
| `Reduced` | `1` | 减弱动效：使用快速淡入淡出，禁用飞入、轻晃与弹簧位移动画。 |
| `Off` | `2` | 关闭动效：在各视图面与状态间立即切换。 |

## 相关组件

- [Share access](/arc/share-access)：适合在弹窗中精细管理成员与角色的完整权限控制区块。
- [Copy button](/arc/copy-button)：只需复制链接时的轻量行内按钮。
- [Action morph](/arc/action-morph)：将角落按钮变形为菜单与内嵌输入表单的控件。
- [Bottom sheet](/arc/bottom-sheet)：独立的移动端底部抽屉容器。

## 源码

- `src/AwA.Arc.Special.Surfaces/DocksTabs/ShareSheet.cs`
- NuGet 包：`AwAUI.Arc.Special`
