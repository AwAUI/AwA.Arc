---
title: "个人资料页"
summary: "成员个人资料页面区块，包含渐变封面横幅、带在线状态圆点的头像、支持切换编辑的简介与 KPI 指标栏，以及动态时间线与项目卡片标签页。"
---

<Demo name="Profile page" />

## 何时使用

`ProfilePage` 在单张卡片中呈现完整的成员个人资料页：顶部是带 `Avatar`（`PresenceStatus.Online`）的渐变封面横幅、姓名、职位与所在地副标题，以及 `"Edit profile"` 按钮（编辑模式下切换为 `"Cancel"` 与 `"Save profile"` 按钮）；下方采用响应式双栏布局，左侧展示简介、KPI 指标或草稿态内联编辑表单，右侧通过 `SegmentedControl` 在 `Activity` 时间线与 `Projects` 项目里程碑网格之间切换。

- **应用内个人主页与就地编辑**：无需跳转到独立的设置页面，即可在阅读模式与基于草稿状态的编辑模式（`Display name`、`Title`、`Location` 与 `Bio` 字段）之间切换。修改会暂存在草稿中，直到点击 `"Save profile"`（或在单行输入框按 `Enter`）并通过非空显示名校验后才正式保存且在顶部显示成功 `Alert`；点击 `"Cancel"` 或按 `Escape` 可放弃未保存的草稿。
- **同事概览页**：在一个紧凑页面中展示同事的个人简介、合并 PR / 评审 / 项目数三项 KPI、近期 `Timeline` 动态以及项目里程碑进度。
- **作品集或工程履历展示**：通过项目状态徽标（`BadgeVariant.Success`、`BadgeVariant.Secondary`、`BadgeVariant.Warning`）与进度条直观呈现负责的项目。

## 何时不用

- **账号安全、密码或通知偏好设置**：敏感配置与凭据管理请使用 [设置页](/arc/settings-page) 或 [安全设置](/arc/security-settings)。
- **浏览整个团队或组织**：需要按姓名、邮箱或角色搜索过滤多名成员时，请使用 [团队通讯录](/arc/team-directory) 或 [团队成员](/arc/team-members)。
- **独立的标签页切换**：仅需资料布局之外的切换器时，请使用 [标签页](/arc/tabs) 或 [分段控件](/arc/segmented-control)。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Blocks

<ProfilePage Class="max-w-5xl mx-auto" />
```

### C# 组合用法

```csharp
using AwA.Arc.Blocks;

var profile = new ProfilePage
{
    Class = "max-w-5xl mx-auto",
};
profile.Rest = new()
{
    ["aria-label"] = "成员个人资料",
};
```

### 结构

- **封面横幅（`arc-app-immersive-bg`）**：`h-28` 高度的顶部区域，在 `--arc-surface-muted` 上叠加径向 `--arc-accent-subtle` 与 `--arc-success-subtle` 渐变；内部包含 `ControlSize.Large` 尺寸的 `Avatar`、姓名、`{role} · {location}` 副标题，以及阅读模式下的次要按钮 `"Edit profile"`（编辑模式下切换为幽灵按钮 `"Cancel"` 与主按钮 `"Save profile"`）。
- **保存成功提示条**：保存编辑内容时，主体双栏上方会展示 `AlertTone.Success` 提示条，并触发 `BlockAnnouncer` 播报。
- **左侧栏（`lg:col-span-2`）**：阅读模式下展示 `"About"` 简介段落、三个 `BlockParts.KpiTile` 指标（`PRs merged`、`Reviews`、`Projects`）与联系邮箱；编辑模式下切换为绑定草稿状态的 `Input` 输入框（`Display name`、`Title`、`Location`，支持 `Enter` 提交）和 3 行高度的 `Textarea`（`Bio`）。若将 `Display name` 留空提交，输入框会标记为 `Invalid` 并显示 `"Display name cannot be empty."` 错误提示，同时保持编辑模式。
- **右侧栏（`lg:col-span-3`）**：由 `SegmentedControl` 控制在 `"activity"`（使用 `Timeline` 展示带 `TimelineTone` 的工作动态）与 `"projects"`（1 至 2 列响应式的项目卡片网格，附带 `Badge` 与 `BlockParts.ProgressBar`）之间切换。

### 响应式网格

在低于 `lg` 断点时，5 列网格会自动折叠为单列垂直堆叠，将简介/编辑面板置于 `SegmentedControl` 标签区上方。`Projects` 标签页内的项目卡片从 `sm` 断点起呈双列排列，更窄时退化为单列。

### 组合与外壳属性

`ProfilePage` 使用共享的 `arc-block-card` 外壳包裹内容。通过 `Class` 限制最大宽度或外边距，通过 `Rest` 向根元素转发 `id`、`data-*` 或 `aria-*` 属性。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **分段切换与进度条**：在 `Activity` 与 `Projects` 之间切换时，`SegmentedControl` 滑块通过 Arc 平滑弹簧移动；`Projects` 中的项目里程碑进度条通过 `.arc-block-bar` 在 320 ms 内沿 `--ease-arc-smooth` 过渡宽度。
- **减弱与关闭模式**：当 `ArcThemeManager.MotionLevel` 设为 `ArcMotionLevel.Reduced` 时，位移动效收敛为 120 ms 的透明度渐变；设为 `ArcMotionLevel.Off` 时，标签切换与编辑模式转换立即完成。

## 无障碍与键盘

- **实时保存播报**：保存个人资料时会更新 `_savedBanner` 并同步至 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），向屏幕阅读器播报已更新的用户名。
- **键盘导航**：按 `Tab` 可从 `"Edit profile"` 按钮（或编辑时的 `"Cancel"` / `"Save profile"`）依次移至表单输入框与 `SegmentedControl` 选项（可使用 `Left` / `Right` 方向键在 `Activity` 与 `Projects` 间切换）。处于编辑模式时，在 `Display name`、`Title` 或 `Location` 中按 `Enter` 可直接保存，在区块内任意位置按 `Escape` 可取消编辑并丢弃草稿。
- **语义对比度与焦点**：封面文字与简介详情使用 `--arc-foreground` 与 `--arc-text-secondary` OKLCH 令牌，确保浅色与深色主题下在渐变背景上依然具备清晰对比度。

## API 参考

`ProfilePage` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 相关组件

- [团队成员](/arc/team-members)：支持搜索、角色切换、快速邀请与移除确认的工作区成员列表。
- [邀请成员](/arc/invite-people)：包含推荐联系人标签、席位计量与待接受列表的邀请组件。
- [角色与权限](/arc/roles-permissions)：带锁定所有者权限与待保存审阅栏的角色权限矩阵。
- [时间线](/arc/timeline)：`Activity` 标签页中使用的活动流基础组件。
- [分段控件](/arc/segmented-control)：驱动 `Activity` 与 `Projects` 视图切换的胶囊选择器。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/People/ProfilePage.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
