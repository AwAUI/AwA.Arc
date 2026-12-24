---
title: "推荐奖励卡 Referral card"
summary: "双向奖励推荐卡片：复制或多渠道分享邀请链接，以邮箱标签批量发送邀请，并实时跟踪邀请从已邀请、已注册到已赚取的漏斗推进、金额累加与里程碑解锁。"
---

<Demo name="Interactive Playground" />

## 何时使用

`ReferralCard` 将完整的双向推荐激励闭环凝聚在一张卡片中。顶部展示邀请激励（如 `"Give $20, get $20"`），中间提供域名弱化、邀请码高亮的分享链接输入框（带 Copy → Check 形变与三渠道分享按钮）以及支持实时校验和批量粘贴的固定高度邮箱标签栏；下方三个等宽滚动数字统计 `Invited`、`Signed up` 与 `Earned`，分段进度条跟踪距离下一项额外奖励的进度，邀请列表则在好友转化时原位更新状态。

- **账户设置、账单页或新手引导清单**：为每位工作区成员提供专属邀请链接与一键邮件批量邀请入口。
- **推荐收益与里程碑追踪**：直观展示累计已赚取金额与解锁更高奖励所需的付费转化人数。

## 何时不用

- **带角色和权限管理的团队成员邀请**：请使用 [Team members](/arc/team-members)。
- **多列联盟分销台账或打款明细**：请使用 [Table](/arc/table)。
- **无需漏斗追踪的纯链接分享**：组合 [Input](/arc/input) 与 [Copy button](/arc/copy-button) 即可。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题 Token 与增长控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// 在你的 UIRoot 挂载时：
ArcTheme.Attach(root);
```

将后端按时间倒序排列的推荐记录传入 `Referrals`，并配置 `InviteHandler` 异步发送批量邮箱；正常返回代表发送成功，抛出异常则保留已输入的邮箱标签并在内联提示栏显示错误原因。若将 `Referrals` 与 `Simulation` 均置为 `null`，卡片显示空状态（计数归零、提示 `"No invites yet"`，且 `Reward` 为 `0` 时标题显示 `"Invite friends"`）。

```xml
@using AwA.Arc.Special.Ai

<ReferralCard InviteLink="@($"https://arc.app/r/{_referralCode}")"
              Reward="20"
              Currency="USD"
              Referrals="@_referrals"
              Milestone="@(new ReferralMilestone(5, "3 months free Pro", "Applied automatically to your next invoice"))"
              InviteHandler="@SendInvitesAsync"
              OnShareRequested="@HandleShareRequested"
              OnMilestoneReached="@(m => TrackMilestone(m.Reward))" />
```

```csharp
var card = new ReferralCard
{
    Link = $"https://app.example.com/r/{me.Code}",
    Reward = 20,
    Currency = "USD",
    Referrals = referrals, // 最新记录在前
    Milestone = new ReferralMilestone(5, "3 months free", "Applied to your next invoice"),
    ShareMessage = "Join me and we both get $20 in credit.",
    PostShareUrlFormat = "https://social.example/share?url={url}&text={text}",
    InviteHandler = async (emails, ct) =>
    {
        using var resp = await http.PostAsJsonAsync("/api/referrals/invite", emails, ct);
        if (!resp.IsSuccessStatusCode)
        {
            throw new InvalidOperationException("Could not send the invites. Nothing was sent.");
        }
    },
    OnShareRequested = e =>
    {
        OpenExternalUrl(e.Url);
        e.Handled = true;
    },
    OnMilestoneReached = m => analytics.Track("referral_milestone_unlocked", m.Goal),
};
```

### 结构

1. **顶部激励区**：40 × 40 强调色浅底礼物徽标、由 `Reward` 与 `Currency` 自动生成的主标题（如 `"Give $20, get $20"`）及副标题说明。
2. **邀请链接与分享行**：域名弱化、邀请码前景高亮的链接文本，配合 Copy → Check 按钮以及 `Post`、`Network`、`Email` 三个分享按钮（由 `ReferralCard.BuildShareUrl` 构建目标地址）。
3. **邮箱标签输入器**：固定高度横向滚动输入栏（输入后按 `Enter`、逗号、空格或 `Tab` 自动转为标签，支持批量粘贴；格式错误的邮箱会标记警示图标并阻止发送），配合 `Send` 按钮及底部提示/错误行。
4. **转化漏斗**：以等宽数字平滑滚动的 `Invited`、`Signed up` 与 `Earned` 指标。
5. **里程碑进度条**：最多 12 格的分段胶囊，从左向右填充，达成目标后自动切换为成功色。
6. **受邀人列表**：固定高度列表，每行展示头像/首字母、邮箱、日期以及图标加文字的阶段状态（`Invited`、`Signed up`、`Earned`）。

### 实时模拟节拍

在 `Referrals` 为 `null` 时传入 `ReferralCardSimulation.CreateDefault(includeBeats: true)`，即可观看受邀好友原地从 `Invited` 依次推进到 `SignedUp` 与 `Earned`，同时累计收益数字上滚、分段里程碑条平滑填满并解锁奖励。

<Demo name="Live Simulation Beats" />

### 异步 InviteHandler 与失败恢复

接入 `InviteHandler` 后，点击 `Send` 期间按钮会显示旋转加载圈；若首次请求失败抛出异常，已暂存的邮箱标签保持原样，同时内联展示危险色警示提示，用户无需重新输入即可修正或重试。

<Demo name="Async InviteHandler with Failure Recovery" />

### 渠道分享、本地化与设计 Token

每个分享按钮都会触发 `OnShareRequested` 并传入就绪的 `Url`（由 `PostShareUrlFormat`、`NetworkShareUrlFormat` 或带 `EmailSubject` 与 `ShareMessage` 的 `mailto:` 链接生成）。在应用侧拉起链接后请设置 `e.Handled = true`；否则组件会播报模拟分享提示。替换 `Labels` 为自定义的 `ReferralCardLabels` 实例即可本地化所有标题、按钮、校验提示与阶段文案。

`ReferralCard` 支持 `Class` 与 `Rest`，其保留式绘制层消费 `--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim` 与 `--arc-surface`。

## 动效

`ReferralCard` 基于保留式 `DrawingSurface` 图层构建，通过单一 `UIClock` 循环驱动滚数、标签条、里程碑分段与列表行更新，零逐帧 DOM 重建：

| 变化 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| 漏斗数字（`Invited`、`Signed up`、`Earned`） | 600 ms 等宽数字平滑滚动 | 立即切换 | 立即切换 |
| 阶段文字、里程碑说明、分享图标与提示行 | 交叉淡化（100 ms 淡出 / 160 ms 淡入并上移 2 px） | 短时交叉淡化，无位移 | 立即切换 |
| 里程碑分段进度条 | 240 ms 从左向右填充；解锁后转为成功色 | 相同填充过渡 | 立即切换 |
| 新邀请行入场 | 固定高度列表内 0.24 秒无回弹高度弹簧 + 160 ms 淡入 | 立即出现 | 立即出现 |
| 模拟节拍播放 | 挂载后播放一次 | 以 2× 速度播放 | 以 2× 速度播放 |

## 无障碍与键盘

- **礼貌实时播报**：状态播报区会在复制链接、分享（未处理时补充 `"Simulated, nothing was posted"`）、格式校验提示、发送结果与解锁里程碑时进行朗读。
- **校验与焦点保留**：无效邮箱标签会在无障碍名称中包含错误信息，并将输入框描边设为危险色与警示图标；发送期间输入框转为只读而非禁用，确保键盘焦点稳定不丢失。
- **非纯色提示**：每个邀请阶段均配备图标与文字，里程碑进度条暴露进度语义（如 `"4 of 5 paid referrals"`）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 依次经过复制链接按钮、三个分享按钮、邮箱标签输入框、`Send` 按钮及各标签的删除按钮。 |
| `Enter` / `,` / `Space` / `Tab` | 在邮箱输入框内将当前输入转换为邮箱标签；在空白输入框内按 `Enter` 提交已暂存标签。 |
| `Backspace` | 在空白邮箱输入框内按退格键删除最后一个标签。 |
| `Cmd/Ctrl + V` | 粘贴以逗号、空格或换行分隔的多个邮箱地址时自动拆分为多个标签。 |

## API 参考

`ReferralCard` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Currency` | `string` | `"USD"` | 用于格式化 `Reward` 与已赚取总额的 ISO 4217 货币代码。 |
| `Description` | `string?` | `null` | 标题下方的副标题；为 `null` 时根据 `Reward` 与 `Labels` 自动生成。 |
| `EmailSubject` | `string?` | `null` | 通过 `ReferralShareChannel.Email` 分享时的可选邮件主题。 |
| `InviteLink` | `string` | `"https://arc.app/r/maya-84k2"` | 可分享的邀请链接（域名弱化显示，邀请码以主前景色高亮）。 |
| `Labels` | `ReferralCardLabels` | `Default` | 可见文案、输入提示、错误提示与实时播报的完整本地化表。 |
| `Link` | `string` | `"https://arc.app/r/maya-84k2"` | `InviteLink` 的别名属性。 |
| `MaxInvites` | `int` | `10` | 单次批量发送允许暂存的最大邮箱标签数量。 |
| `Milestone` | `ReferralMilestone?` | `null` | 达到指定已赚取推荐数后解锁的额外奖励里程碑。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `NetworkShareUrlFormat` | `string?` | `null` | `Network` 分享渠道的 URL 模板，支持 `{url}` 与 `{text}` 占位符。 |
| `PostShareUrlFormat` | `string?` | `null` | `Post` 分享渠道的 URL 模板，支持 `{url}` 与 `{text}` 占位符。 |
| `Reward` | `int` | `20` | 双方各获得的整额货币奖励（`20` → `"$20"`）；设为 `0` 时省略金额文本。 |
| `ShareMessage` | `string?` | `null` | 各分享渠道中随链接附带的可选推荐语。 |
| `ShowMilestone` | `bool` | `true` | 控制是否显示分段里程碑进度条区块。 |
| `Simulate` | `bool?` | `null` | 是否播放模拟节拍并推进模拟发送的漏斗阶段（`null` 在使用 `Simulation` 时默认 `true`）。 |
| `Simulation` | `ReferralCardSimulation?` | `CreateDefault()` | `Referrals` 为 `null` 时展示的模拟计划；显式设为 `null` 可呈现空卡片。 |
| `Title` | `string?` | `null` | 卡片标题；为 `null` 时根据 `Reward` 与 `Labels` 生成（如 `"Give $20, get $20"`）。 |
| `Referrals` | `IReadOnlyList<ReferralEntry>?` | `null` | 显式推荐记录列表（最新在前），驱动漏斗统计、里程碑与列表。 |
| `InviteHandler` | `Func<IReadOnlyList<string>, CancellationToken, Task>?` | `null` | 异步发送回调，内置加载圈、卸载自动取消与内联错误恢复。 |
| `OnCopyLink` | `Action<string>?` | `null` | 用户复制邀请链接时触发，传入链接字符串。 |
| `OnInvite` | `Action<string>?` | `null` | 针对发送批次中的每个邮箱地址逐个触发回调。 |
| `OnInvitesSent` | `Action<ReferralInvitesEventArgs>?` | `null` | 一批邀请发送完成（或模拟完成）后触发。 |
| `OnMilestoneReached` | `Action<ReferralMilestone>?` | `null` | 已赚取推荐数首次达成里程碑目标时触发。 |
| `OnReady` | `Action<ReferralCard>?` | `null` | 组件挂载后回调，返回当前实例。 |
| `OnShare` | `Action<ReferralShareChannel, string>?` | `null` | 点击任意分享渠道按钮时触发。 |
| `OnShareRequested` | `Action<ReferralShareEventArgs>?` | `null` | 点击分享按钮时触发并附带就绪 URL；在外部打开后请设 `Handled = true`。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整数字滚动、里程碑分段填充、高度弹簧与交叉淡化。 |
| `Reduced` | `1` | 减弱动效：短时交叉淡化，禁用滚数与行入场高度弹簧。 |
| `Off` | `2` | 关闭动效：计数、分段与新行立即切换到位。 |

### `ReferralCardLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `Func<string, string>` | `—` | 根据格式化奖励生成主标题的函数（`"Give $20, get $20"`）。 |
| `Description` | `Func<string, string>` | `—` | 根据格式化奖励生成副标题的函数。 |
| `TitleWithoutReward` | `string` | `—` | `Reward` 为 `0` 时的默认标题（`"Invite friends"`）。 |
| `DescriptionWithoutReward` | `string` | `—` | `Reward` 为 `0` 时的默认副标题。 |
| `LinkLabel` | `string` | `—` | 邀请链接区域无障碍标签。 |
| `Copy` | `string` | `—` | 复制按钮初始文案。 |
| `Copied` | `string` | `—` | Copy → Check 确认期间显示的文案。 |
| `CopyLink` | `string` | `—` | 复制邀请链接按钮的提示与无障碍名称。 |
| `LinkCopied` | `string` | `—` | 复制链接成功后的礼貌实时播报。 |
| `SharePost` | `string` | `—` | Post 分享按钮的无障碍名称。 |
| `ShareNetwork` | `string` | `—` | Network 分享按钮的无障碍名称。 |
| `ShareEmail` | `string` | `—` | Email 分享按钮的无障碍名称。 |
| `Shared` | `Func<string, string>` | `—` | 触发分享渠道后的实时播报格式化函数。 |
| `ShareSimulated` | `string` | `—` | 分享未被处理时附加在播报后的模拟提示。 |
| `EmailLabel` | `string` | `—` | 邮箱标签输入器的无障碍名称。 |
| `EmailPlaceholder` | `string` | `—` | 空邮箱输入器内的占位提示文本。 |
| `Send` | `string` | `—` | 发送邀请按钮文案。 |
| `RemoveChip` | `Func<string, string>` | `—` | 单个邮箱标签移除按钮的无障碍名称格式化函数。 |
| `NotValid` | `string` | `—` | 邮箱格式无效时的校验标记与播报文案。 |
| `HintIdle` | `string` | `—` | 邮箱输入器下方的默认空闲引导提示。 |

### `ReferralCardSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Referrals` | `IReadOnlyList<ReferralEntry>` | `—` | 节拍开始前的初始推荐列表（最新在前）。 |
| `Beats` | `IReadOnlyList<ReferralCardSimulationBeat>` | `—` | 按顺序推进推荐条目阶段的定时节拍集合。 |

### `ReferralCardSimulationBeat` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Delay` | `TimeSpan` | `—` | `Full` 动效下执行此节拍前的等待时长（`Reduced` 下减半）。 |
| `Id` | `string` | `—` | 要更新的目标 `ReferralEntry.Id`。 |
| `Stage` | `ReferralStage` | `—` | 该节拍推进到的目标转化阶段。 |
| `Name` | `string?` | `—` | 目标记录尚无名称时可选补充的朋友显示名。 |

### `ReferralEntry` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 在 `Referrals` 列表更新时用于保持行身份的稳定键。 |
| `Email` | `string` | `—` | 受邀好友的邮箱地址。 |
| `Stage` | `ReferralStage` | `—` | 当前所处的转化漏斗阶段（`Invited`、`SignedUp`、`Earned`）。 |
| `Name` | `string?` | `—` | 可选的好友显示名称。 |
| `InvitedLabel` | `string?` | `—` | 覆盖 `InvitedAt` 格式化的预格式化邀请日期文本。 |
| `InvitedAt` | `DateTimeOffset?` | `—` | 发送邀请的时间戳；`InvitedLabel` 为 `null` 时通过 `Labels.Date` 格式化。 |

### `ReferralInvitesEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Emails` | `IReadOnlyList<string>` | `—` | 按提交顺序排列的已发送邮箱地址列表。 |
| `IsSimulated` | `bool` | `—` | 未配置 `InviteHandler` 且本次发送为模拟时为 `true`。 |

### `ReferralMilestone` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Goal` | `int` | `—` | 解锁该里程碑奖励所需的 `Earned` 推荐人数目标。 |
| `Reward` | `string` | `—` | 奖励主标题（例如 `"3 months free Pro"`）。 |
| `Detail` | `string?` | `—` | 显示在里程碑进度条下方的细则说明。 |

### `ReferralShareChannel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Post` | `0` | 公开社交动态分享渠道（使用 `PostShareUrlFormat`）。 |
| `Network` | `1` | 专业网络或群组分享渠道（使用 `NetworkShareUrlFormat`）。 |
| `Email` | `2` | 本机邮件客户端分享（使用 `EmailSubject` 与 `ShareMessage` 生成 `mailto:` 链接）。 |

### `ReferralShareEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Channel` | `ReferralShareChannel` | `—` | 用户点击的分享渠道类型。 |
| `Url` | `string` | `—` | 通过 `ReferralCard.BuildShareUrl` 构建的就绪分享 URL。 |
| `Link` | `string` | `—` | 完整的 `InviteLink` 链接。 |
| `Message` | `string?` | `—` | 随链接附带的可选 `ShareMessage`。 |
| `Handled` | `bool` | `—` | 应用在 `OnShareRequested` 中打开 `Url` 后设为 `true` 以抑制模拟提示。 |

### `ReferralStage` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Invited` | `0` | 已发出邀请，好友尚未注册账号。 |
| `SignedUp` | `1` | 好友已完成注册但尚未付费订阅。 |
| `Earned` | `2` | 好友完成付费订阅，双方均已获得推荐奖励。 |

## 相关组件

- [Team members](/arc/team-members)：支持角色与权限配置的工作区成员邀请管理。
- [Copy button](/arc/copy-button)：带确认反馈的独立剪贴板复制按钮。
- [Tag input](/arc/tag-input)：适用于非邮件场景的自由标签输入控件。
- [Avatar](/arc/avatar)：圆形用户头像或首字母徽标。
- [Social proof toast](/arc/social-proof-toast)：用于落地页与定价页的实时转化通知堆叠。

## 源码

- `src/AwA.Arc.Special.Growth/Ai/ReferralCard.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
