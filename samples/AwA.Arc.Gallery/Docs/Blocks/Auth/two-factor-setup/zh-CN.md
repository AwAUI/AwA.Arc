---
title: "两步验证设置"
summary: "三步两步验证配置向导：选择身份验证器应用或短信、扫描真实的 otpauth 二维码或复制手动密钥、确认六位验证码并保存备用恢复码。"
---

<Demo name="Two-factor setup" />

## 何时使用

`TwoFactorSetup` 在 `max-w-xl` 的 `BlockParts.Shell` 卡片中通过三步 `Stepper`（**Method**、**Confirm**、**Backup codes**）引导用户开启两步验证。在身份验证器应用模式下，它会渲染包含真实 `otpauth://totp/{Issuer}:{AccountEmail}?secret={secret}&issuer={Issuer}` 地址的 `QrCode` 二维码，并在旁侧提供可一键复制去空格密钥的 `CopyButton`；在短信模式下支持输入手机号，随后统一经过六位验证码确认并展示一次性 `RecoveryCodes`。

- **账户安全设置弹窗或页面**：在用户的安全控制台内直接开启 TOTP 或短信二次验证。
- **团队强制安全合规引导**：在用户注册或首次登录后要求绑定第二验证因子。
- **高可测性配置流程**：提供可读二维码、手动密钥回退、`"Fill demo code"` 快捷填入及 `"Copy all"` 恢复码复制。

## 何时不用

- **登录阶段要求输入六位一次性验证码**：请使用 [OTP input](/arc/otp-input)。
- **展示两步验证开启状态与活跃会话列表**：请使用 [Security settings](/arc/security-settings)。
- **无密码邮件链接登录**：请使用 [Magic link sign-in](/arc/magic-link-sign-in)。
- **仅需展示二维码而不包含向导步骤**：请直接使用 [QR code](/arc/qr-code)。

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

<TwoFactorSetup Issuer="Northwind"
                AccountEmail="robin@northwind.dev"
                TotpSecret="JBSW Y3DP EHPK 3PXP"
                OnDone="@HandleEnrollmentDone" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var twoFactor = new TwoFactorSetup
{
    Issuer = "Northwind",
    AccountEmail = user.Email,
    TotpSecret = "JBSW Y3DP EHPK 3PXP",
    RecoveryCodes =
    [
        "NW42-81KD", "NW73-19MX", "NW29-55QT", "NW91-10PL",
        "NW64-72VN", "NW18-44RW", "NW85-63ZB", "NW50-29HY",
    ],
    OnDone = () => securityService.CompleteTwoFactorSetup(),
};
```

### 结构与步骤

1. **标题与步进条**：展示盾牌图标、`"Two-factor authentication"` 标题、`"Protect {AccountEmail} with a second verification factor"` 说明、状态徽章（默认 `"Setup"`，第 2 步变为 `BadgeVariant.Success` `"2FA Enabled"`），以及三步 `Stepper`（`Method`、`Confirm`、`Backup codes`）。
2. **第 0 步 — Method（选择验证方式）**：
   - 顶部的 `SegmentedControl` 在 `"Authenticator app"`（`totp`）与 `"SMS message"`（`sms`）之间切换。
   - **身份验证器应用**：响应式双列布局（`grid-cols-1 sm:grid-cols-2`），左侧为 `156px` `QrCode`（编码 `otpauth://totp/{Issuer}:{AccountEmail}?secret={secretNoSpaces}&issuer={Issuer}`），右侧展示格式化 `TotpSecret` 与复制去空格密钥的 `CopyButton`。
   - **短信验证**：展示 `"Mobile phone number"` 输入框（默认 `"+1 (415) 555-0192"`）及短信提醒说明。
   - 点击 `"Continue to verify"` 进入确认步骤。
3. **第 1 步 — Confirm（确认六位验证码）**：提供等宽字体 `"Verification code"` 输入框、`"Back"` 幽灵按钮、`"Fill demo code"`（自动填入 `"654321"`）以及 `"Verify & enable"` 主按钮（校验去除首尾空白后为 6 位纯数字字符 `char.IsAsciiDigit`，否则提示 `"Enter a 6-digit confirmation code."`）。
4. **第 2 步 — Backup codes（保存备用恢复码）**：展示 `AlertTone.Success` 成功横幅（`"Two-factor authentication is active"`）、`grid-cols-2 sm:grid-cols-4` 排列的等宽恢复码网格、`"I have saved my recovery codes"` 复选框、按换行符拼接全部恢复码的 `"Copy all"` `CopyButton`、返回第 0 步并清空验证码与完成状态的 `"Reconfigure"` 按钮，以及在勾选已保存复选框后启用的 `"Done"` 主按钮（点击后触发 `OnDone` 并将按钮文案更新为 `"All set"`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 在 `totp` 与 `sms` 模式间切换、推进 `Stepper` 步骤以及触发复制反馈时通过 AwAUI 响应式重建更新，并继承 `SegmentedControl`、`Stepper`、`CopyButton`、`Checkbox` 与 `Button` 对 `ArcThemeManager.MotionLevel` 的响应策略。

## 无障碍与键盘

- **二维码可访问标签**：`QrCode` 设置了 `AccessibleLabel = "Authenticator app QR code for {AccountEmail}"`，旁侧的手动密钥文本也支持选中与键盘可达的 `CopyButton` 复制。
- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）在验证码位数不足或两步验证启用成功（`"Two-factor authentication enabled"`）时播报通知。
- **键盘导航**：`Tab` / `Shift+Tab` 依次流经方式切换 `SegmentedControl`、密钥 `CopyButton` 或手机号输入框、步骤导航按钮、验证码输入框、已保存确认复选框、`"Copy all"`、`"Reconfigure"` 与 `"Done"` 按钮。

## API 参考

`TwoFactorSetup` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccountEmail` | `string` | `"maya@acme.dev"` | 显示在副标题、编码进 `otpauth://` 二维码 URI 及二维码无障碍标签中的账户邮箱。 |
| `Issuer` | `string` | `"ArcCloud"` | 编码进 `otpauth://totp/{Issuer}:{AccountEmail}` URI 的服务发行方名称。 |
| `TotpSecret` | `string` | `"JBSW Y3DP EHPK 3PXP"` | 以等宽字体展示的 Base32 手动配置密钥（在 URI 与 `CopyButton` 复制内容中会自动去除空格）。 |
| `RecoveryCodes` | `IReadOnlyList<string>` | 8 个默认恢复码（`"ARC4-91KD"` … `"ARC5-29HY"`） | 最终步骤展示并由 `"Copy all"` 按钮复制的一次性备用恢复码集合。 |
| `OnDone` | `Action?` | `null` | 在确认勾选 `"I have saved my recovery codes"` 后点击 `"Done"` 按钮时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [OTP input](/arc/otp-input)：用于登录校验的六位数字验证码输入卡片。
- [Security settings](/arc/security-settings)：展示两步验证状态与活跃会话管理的安全设置页面。
- [QR code](/arc/qr-code)：用于渲染 `otpauth://` 地址的底层二维码矩阵原语。
- [Copy button](/arc/copy-button)：用于复制手动密钥和恢复码的一键复制按钮。
- [Multi-step form](/arc/multi-step-form)：同样基于 `Stepper` 的四步工作区配置向导。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Auth/TwoFactorSetup.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
