---
title: "设置页"
summary: "完整的多分区设置页：左侧为账户卡片与分区导航，右侧展示所选设置分区，并在有未保存修改时显示底部保存/重置栏。"
---

<Demo name="Settings page" />

## 何时使用

`SettingsPage` 在 `BlockParts.Shell` 容器（`arc-block-settings-page`）中构建完整的多分区设置界面。左侧导航栏将实时同步的个人 `Avatar` 账户卡置于五个分区（**Profile**、**Notifications**、**Appearance**、**Billing**、**Danger zone**）上方，右侧主区域渲染当前选中分区的交互表单；一旦用户修改可编辑设置，底部即出现保存/重置栏以便统一提交或撤销变更。

- **SaaS 或团队工作区设置中心**：在响应式两栏布局（`flex-col md:flex-row`）中一站式组织个人资料、通知开关、主题与强调色配置、账单用量概览以及高危工作区删除操作。
- **变更前后显式确认**：修改显示名称、邮箱、通知开关、色彩模式或强调色会触发脏状态，在底部展示 `"You have unsaved changes"` 与 `"Reset"` / `"Save changes"` 操作按钮。
- **高危生命周期操作隔离**：将不可逆的删除操作独立收敛于 `"Danger zone"` 分区，配合 `AlertTone.Danger` 警示横幅与 `HoldToConfirm`（`"Hold to delete workspace"`）长按确认原语，避免与常规保存流程混杂。

## 何时不用

- **通过单一搜索框快速过滤并即时修改扁平偏好项**：请使用 [Settings command](/arc/settings-command)。
- **需要安全评分检查、在线改密与设备会话管理**：请使用 [Security settings](/arc/security-settings)。
- **需要完整发票下载表格、付款卡编辑或按量消费图表**：请分别使用 [Billing overview](/arc/billing-overview) 或 [Usage billing](/arc/usage-billing)。
- **仅需切换只读视图或构建整站外层导航**：无保存栏的视图切换请使用 [Tabs](/arc/tabs)，应用级导航外壳请使用 [Sidebar](/arc/sidebar)。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<SettingsPage Class="max-w-5xl mx-auto" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var settingsPage = new SettingsPage
{
    Class = "max-w-5xl",
};
```

### 结构与分区说明

1. **左侧导航栏（`md:w-60`）**：顶部为账户摘要卡（`Avatar` 在线状态点、实时显示名称与邮箱），下方为五个分区按钮（`Profile`、`Notifications`、`Appearance`、`Billing`、`Danger zone`）。当前选中项高亮显示 `bg-accent-subtle text-accent`（`Danger zone` 选中时为 `bg-danger-subtle text-danger`）。
2. **右侧分区内容区**：
   - **Profile**：`"Display name"`（`Maya Lin`）与 `"Email address"`（`maya@acme.dev`，`InputType = "email"`）输入框。
   - **Notifications**：两条 `Switch` 开关行（`"Weekly activity digest"` 与 `"Instant @mention alerts"`）。
   - **Appearance**：`"Color mode"` 分段控制器（`System`、`Light`、`Dark`）及 `"Accent palette"` 下拉选择（`Cobalt`、`Emerald`、`Violet`、`Amber`）。
   - **Billing**：两个 `BlockParts.KpiTile` 指标卡（`"Current plan"` `"Pro · $240/mo"`、`"Active seats"` `"14 / 15"`）与 `"Included API calls"` `UsageMeter`（`720,000 / 1,000,000 calls`）。
   - **Danger zone**：`AlertTone.Danger` 横幅（`"Delete workspace"`）与 `ButtonVariant.Danger` `HoldToConfirm` 长按确认按钮（`"Hold to delete workspace"`）。
3. **底部保存/重置栏与状态提示**：当 `_dirty.Value` 为 `true` 时显示 `"You have unsaved changes"`、`"Reset"`（还原默认值）与 `"Save changes"`（`ArcIcons.Check`）；保存、重置或触发删除后展示状态条并通过 `BlockAnnouncer` 播报。

### 设计令牌

本区块及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## 动效

- `SettingsPage` 通过 `.arc-app-row` 导航项（`arc-blocks-app.css` 中 `140ms var(--ease-arc-standard)` 过渡）及内嵌 `SegmentedControl`、`Switch`、`Select`、`UsageMeter` 与 `HoldToConfirm` 响应 `ArcThemeManager.MotionLevel`：**Full** 播放悬停、开关滑块与长按进度动画；**Reduced** 将行过渡简化为 `120ms` 淡变；**Off** 立即禁用过渡动画。

## 无障碍与键盘

- **礼貌实时播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）在重置、保存设置或触发删除队列时播报明确结果。
- **响应式堆叠与长按防误触**：在窄视口自动切换为上下堆叠布局（`flex-col md:flex-row`），同时危险操作必须通过 `HoldToConfirm` 持续按住指针或按键才可触发。
- **键盘导航**：`Tab` / `Shift+Tab` 依次移动至左侧分区导航按钮、当前分区的输入/开关/分段控制/下拉/长按按钮，以及底部可见时的 `"Reset"` / `"Save changes"` 按钮；`Enter` 或 `Space` 激活当前焦点控件。

## API 参考

`SettingsPage` 的公开属性（继承 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器外壳上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根渲染元素的未匹配特性集合。 |

## 相关组件

- [Settings command](/arc/settings-command)：支持关键词检索与原地调整偏好的命令面板。
- [Security settings](/arc/security-settings)：包含安全检查评分、在线改密、两步验证与设备会话的安全面板。
- [Notification preferences](/arc/notification-preferences)：支持项目级覆盖的事件-渠道通知路由矩阵。
- [Billing overview](/arc/billing-overview)：展示套餐卡片、付款方式编辑器与发票历史表格的账单概览。
- [Hold to confirm](/arc/hold-to-confirm)：保护危险区删除操作的长按确认原语。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Settings/SettingsPage.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
