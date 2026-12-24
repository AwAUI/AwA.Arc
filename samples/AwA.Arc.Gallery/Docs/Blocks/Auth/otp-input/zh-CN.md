---
title: "一次性验证码输入"
summary: "六位数字验证码校验流程，支持独立格位自动跳格、数字粘贴自动分配、重发计数以及验证成功状态。"
---

<Demo name="OTP input" />

## 何时使用

`OtpInput` 在紧凑的 `max-w-sm` `BlockParts.Shell` 卡片内实现了六位一次性验证码校验流程。六个 `3–3` 分组的等宽输入格支持纯数字过滤、输入后自动跳至下一格、整段或部分粘贴分配、完整键盘导航（`ArrowLeft`、`ArrowRight`、`Home`、`End`、空位 `Backspace` 回删与 `Enter` 提交）、长度校验并触发 `OnVerify` 回调，最终切换到 `"Code verified"` 确认页面。

- **邮件或短信验证码登录**：在发送六位验证码后向用户确认 `Destination` 收到的校验码。
- **二次验证挑战界面**：在居中卡片中收集身份验证器生成的六位动态口令，并附带重发触发器。
- **测试与预览演示**：通过内置 `"Paste {DemoCode}"` 快捷按钮（默认 `"482916"`）一键填满六个格位。

## 何时不用

- **用户凭记忆输入的密码或口令**：请使用 [Password field](/arc/password-field)。
- **通过邮件点击链接完成无密码登录**：请使用 [Magic link sign-in](/arc/magic-link-sign-in)。
- **从零配置两步验证（含二维码扫描与备用恢复码）**：请使用 [Two-factor setup](/arc/two-factor-setup)。
- **普通单行文本输入**：请使用 [Input](/arc/input)。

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

<OtpInput Destination="robin@northwind.dev"
          DemoCode="482916"
          OnVerify="@HandleCodeVerified" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var otp = new OtpInput
{
    Destination = "robin@northwind.dev",
    DemoCode = "482916",
    OnVerify = code => authService.VerifyOtpAsync(code),
};
```

### 结构与输入行为

1. **标题区**：展示 `"Enter verification code"` 与 `"We sent a 6-digit code to {Destination}."`。
2. **六位输入格**：六个 `size-11`（`44px`、`min-w-0 shrink-0`）等宽 `Input` 格位，中间以短破折号 `–` 分隔为两组；每个格位设置 `inputmode="numeric"` 与 `maxlength="7"`（多预留 1 位以避免向已填格位直接输入或粘贴时被截断），自动过滤非数字字符。
3. **自动跳格、覆盖输入与粘贴分配**：在索引 `0..4` 的格位输入单个数字后，会自动更新或覆盖当前格并把焦点移至下一格；从任意格位粘贴 6 位及以上完整数字串时会从第 1 格（`0..5`）填满全部六位，粘贴 2–5 位部分数字时则从当前聚焦格位起顺次填入并把焦点移至 `min(idx + length, 5)`，所有输入均会清除已有错误提示。
4. **校验与辅助操作**：在任意格位按 `Enter` 或在未满 6 位时点击 `"Verify code"`，所有格位边框变为 `border-danger` 并弹出 `"Enter all 6 digits to verify."` 危险提示框；点击 `"Paste {DemoCode}"` 填入示例码；点击 `"Resend code"` 递增重发次数（`"Resent ({n})"`）。
5. **已验证状态**：六位校验通过后调用 `OnVerify(code)`，卡片切换至 `"Code verified"` 确认视图，并提供 `"Try another code"` 重置按钮。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 格位焦点高亮、校验提示横幅以及输入态与 `"Code verified"` 状态之间的切换通过 AwAUI 响应式重建更新，并遵循 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）。

## 无障碍与键盘

- **格位标注**：六个格位分别设置 `aria-label="Digit 1"` 至 `"Digit 6"`，并通过 `inputmode="numeric"` 呼出触屏数字键盘。
- **状态实时播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）播报校验错误（`"Enter all 6 digits to verify."`）与验证通过（`"Verification code accepted"`）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `0`–`9` | 在当前格位输入或替换数字，并自动将焦点移至下一格（`0`–`4`）。 |
| `Backspace` | 在已填格位删除当前数字；在空格位（`1`–`5`）清空前一格的数字并将焦点移回前一格。 |
| `ArrowLeft` / `ArrowRight` | 在 `0..5` 范围内将焦点移至上一格或下一格。 |
| `Home` / `End` | 直接将焦点跳转至第 1 格（`Digit 1`）或第 6 格（`Digit 6`）。 |
| `Enter` | 提交并校验当前六位验证码，效果等同于点击 `"Verify code"`。 |
| `Ctrl+V` / `Cmd+V` | 粘贴 6 位及以上数字时从任意格位触发都会从头填满六格；粘贴 2–5 位数字时从当前格位起顺次填充。 |
| `Tab` / `Shift+Tab` | 在六个格位、`"Verify code"`、`"Paste {DemoCode}"` 与 `"Resend code"` 之间移动焦点。 |

## API 参考

`OtpInput` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DemoCode` | `string` | `"482916"` | 点击 `"Paste {DemoCode}"` 快捷按钮时自动填入的六位示例验证码。 |
| `Destination` | `string` | `"maya@acme.dev"` | 显示在副标题及验证成功文案中的目标邮箱或地址说明。 |
| `OnVerify` | `Action<string>?` | `null` | 点击 `"Verify code"` 且满 6 位通过校验后触发，传入完整的 6 位验证码字符串。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [Two-factor setup](/arc/two-factor-setup)：完整的两步验证启用流程，含二维码、手动密钥复制、验证码确认与恢复码。
- [Magic link sign-in](/arc/magic-link-sign-in)：带重发冷却与过期刷新的无密码邮件链接登录流程。
- [Sign in](/arc/sign-in)：带忘记密码视图的邮箱密码登录卡片。
- [Password field](/arc/password-field)：支持掩码与显隐切换的密码输入原语。
- [Input](/arc/input)：通用单行文本输入原语。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Auth/OtpInput.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
