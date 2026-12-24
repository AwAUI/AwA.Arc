---
title: "安全设置"
summary: "账户安全检查评分、内联修改密码、两步验证开关与已登录会话管理，全部在原位完成。"
---

<Demo name="Security settings" />

## 何时使用

`SecuritySettings` 将账户核心安全控制集中到同一个 `BlockParts.Shell` 面板（`arc-block-security-settings`）中。它会实时计算账户安全评分（`0`–`100`），通过标题徽章与安全检查 `Progress` 进度条直观呈现，并将内联改密（附带 `PasswordStrength`）、两步验证 `Switch` 以及活跃设备会话列表组合在一起，用户无需跳转页面即可逐项加固账户安全。

- **SaaS 或开发者平台安全中心**：直接嵌入 [Settings page](/arc/settings-page) 或独立安全设置路由，让用户在一屏内查看安全态势评分、启停 TOTP 两步验证、更换密码并注销不再使用的设备会话。
- **实时安全评分反馈**：开启两步验证（`+35`）、更新密码（`+10` vs `+5`）或清理多余设备使会话数不超过两个（`+10` vs `+5`）后，总分即时重算并在 `>= 85` 时将进度条与徽章从 `Warning` 切换为 `Success`。
- **原位内联修改密码**：点击 `"Change password"` 会在行下方展开包含 `PasswordField` 与 `PasswordStrength`（`ShowLabel = true`）的表单面板，输入不少于 8 位密码后即可点击 `"Save new password"` 提交。
- **活跃会话排查与注销**：列出当前与历史 `SessionEntry` 设备，按设备类型展示 `ArcIcons.Laptop` / `ArcIcons.Smartphone` 图标、`"Current"` 徽章、单台注销按钮以及批量 `"Sign out others"` 操作。

## 何时不用

- **首次绑定两步验证的二维码扫描与备用恢复码流程**：请使用 [Two-factor setup](/arc/two-factor-setup) 提供的三步向导。
- **未登录状态下的登录或注册表单**：请使用 [Sign in](/arc/sign-in)、[Login](/arc/login) 或 [Signup form](/arc/signup-form)。
- **其他表单中的独立密码输入项**：请直接组合使用 [Password field](/arc/password-field) 与 [Password strength](/arc/password-strength)。
- **工作区角色权限配置或历史审计日志**：权限分配请使用 [Roles and permissions](/arc/roles-permissions)，按时间线回溯操作日志请使用 [Timeline](/arc/timeline) 或 [Activity feed](/arc/activity-feed)。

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

<SecuritySettings Class="max-w-3xl mx-auto" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var security = new SecuritySettings
{
    Class = "max-w-3xl",
};
```

### 结构与交互状态

1. **顶部标题栏（`BlockParts.HeaderBar`）**：展示 `ArcIcons.ShieldCheck` 图标、`"Security settings"` 标题、`"Review account posture, credentials, and active device sessions"` 副标题，以及实时评分徽章（`"Score {score}/100"`，`score >= 85` 为 `BadgeVariant.Success`，否则为 `BadgeVariant.Warning`）。
2. **安全检查进度条**：渲染 `AwA.Arc.Progress`（`Max = 100`，`ShowLabel = true`），评分达到 `85` 以上显示 `"Strong account protection"`，否则提示 `"Enable 2FA to reach recommended security"`。
3. **密码行与内联改密面板**：默认展示 `"Last changed 64 days ago"`（保存后变为 `"Updated just now"`）与 `"Change password"` / `"Close"` 按钮；展开后显示 `PasswordField`、`PasswordStrength`（`ShowLabel = true`）以及需满足至少 8 个字符才启用的 `"Save new password"` 按钮。
4. **两步验证开关行**：展示 `"Two-factor authentication"`、`"Enabled"` / `"Off"` 状态徽章、说明文案以及即时生效的 `Switch`。
5. **已登录会话列表**：展示 `"Signed-in sessions ({count})"` 标题，当会话数大于 `1` 时提供 `"Sign out others"` 幽灵按钮；每条 `SessionEntry` 行显示设备图标、设备名称、位置与活跃时间，当前会话标注 `"Current"` 徽章，其他会话提供 `"Sign out"` 按钮。
6. **底部状态栏与播报**：展示最近一次安全操作提示，并同步通过 `BlockAnnouncer` 播报。

### 设计令牌

本区块及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## 动效

- `SecuritySettings` 通过内置的 `Progress`、`PasswordStrength`、`Switch`、`Badge` 与 `Button` 响应 `ArcThemeManager.MotionLevel`：**Full** 播放进度条填充、密码强度条与开关滑块过渡；**Reduced** 退化为短促透明淡变；**Off** 立即更新评分、展开面板与会话列表。

## 无障碍与键盘

- **礼貌实时播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）在密码更新、两步验证开关切换、单台设备注销及批量 `"Signed out of all other devices"` 时播报状态通知。
- **清晰文字语义与长度约束**：安全评分、两步验证状态和当前设备标记均同时提供语义色调与明确文本标签（`"Score {score}/100"`、`"Enabled"` / `"Off"`、`"Current"`），密码长度不足 8 位时 `"Save new password"` 保持禁用。
- **键盘导航**：`Tab` / `Shift+Tab` 依次移动至 `"Change password"`、展开后的 `PasswordField` 与 `"Save new password"`、两步验证 `Switch`、`"Sign out others"` 以及各行的 `"Sign out"` 按钮；`Space` 或 `Enter` 激活当前焦点控件。

## API 参考

`SecuritySettings` 的公开属性（继承 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器外壳上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根渲染元素的未匹配特性集合。 |

## 配套类型

### `SecuritySettings.SessionEntry`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于行 `Key` 与移除过滤的唯一会话标识。 |
| `Device` | `string` | `—` | 显示在会话行上的设备与系统名称（例如 `"MacBook Pro · macOS 15"`）。 |
| `Location` | `string` | `—` | 显示在设备名称下方的城市与地区信息。 |
| `LastSeen` | `string` | `—` | 相对活跃时间文本（例如 `"Active now"` 或 `"18m ago"`）。 |
| `Current` | `bool` | `—` | 标记当前正在使用的设备并显示 `"Current"` 徽章，同时隐藏 `"Sign out"` 按钮。 |

## 相关组件

- [Two-factor setup](/arc/two-factor-setup)：包含二维码扫描、六位验证码确认与恢复码的三步两步验证向导。
- [Password field](/arc/password-field)：带可见性切换的密码输入原语。
- [Password strength](/arc/password-strength)：内联改密表单所使用的实时密码强度条。
- [Settings page](/arc/settings-page)：带分区导航栏与保存条的完整设置页外壳。
- [Billing overview](/arc/billing-overview)：展示套餐卡片、付款方式编辑器与发票历史的账单概览。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Settings/SecuritySettings.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
