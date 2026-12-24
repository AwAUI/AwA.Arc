---
title: "登录表单"
summary: "独立的单栏邮箱与密码登录卡片，内置记住我选项、忘记密码重置视图、输入校验以及登录成功状态。"
---

<Demo name="Sign in" />

## 何时使用

`SignIn` 是一张基于 `BlockParts.Shell` 的紧凑型（`max-w-sm`）单栏登录卡片。它提供邮箱与密码格式校验、`"Remember me"` 复选框以及原地切换的 `"Forgot password?"` 密码重置流程；校验通过后触发 `OnSignedIn` 回调并进入展示 `"Sign out"` 按钮的已登录确认态，点击退出时复位状态并触发 `OnSignedOut`。

- **对话框、弹出层或侧边栏**：无需额外外层舞台或分栏背景，直接嵌入轻量级凭据登录表单。
- **组合式登录页核心表单**：可作为右侧表单嵌入双栏结构（如 [Login split](/arc/login-split) 的做法），或放进布局切换展示器（如 [Login](/arc/login)）。
- **纯凭据认证路由**：不需要第三方 OAuth 按钮或魔术链接切换时，聚焦邮箱、密码与自助重置密码。

## 何时不用

- **需要并列展示 GitHub / Google 单点登录按钮**：请使用 [Login centered](/arc/login-centered) 或 [Glass split sign in](/arc/glass-split-signin)。
- **需要全幅氛围背景与通行密钥按钮**：请使用 [Login immersive](/arc/login-immersive)。
- **无密码邮件链接或六位验证码登录**：请使用 [Magic link sign-in](/arc/magic-link-sign-in) 或 [OTP input](/arc/otp-input)。
- **新用户注册**：请使用 [Sign up form](/arc/signup-form)。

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

<SignIn Title="Sign in to Northwind"
        Subtitle="Enter your work email and password to continue."
        OnSignedIn="@HandleSignedIn"
        OnSignedOut="@HandleSignedOut" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var signIn = new SignIn
{
    Title = "Sign in to Northwind",
    Subtitle = "Enter your workspace credentials to continue.",
    OnSignedIn = email => sessionService.StartSession(email),
    OnSignedOut = () => sessionService.EndSession(),
};
```

### 结构与状态

1. **登录表单视图**：渲染 `Title`、`Subtitle`、`"Email"` 输入框（默认 `"maya@acme.dev"`，`InputType = "email"`）、`"Password"` `PasswordField`（默认 `"ArcDesign2026!"`）、`"Remember me"` 复选框（默认勾选）、`"Forgot password?"` 文字按钮以及占满宽度的 `"Sign in"` 主按钮。
2. **客户端校验**：点击 `"Sign in"` 时校验去除首尾空白的邮箱非空且包含 `@`（`"Please enter a valid work email address."`），且密码长度不少于 6 个字符（`"Password must be at least 6 characters."`），同时为出错字段设置 `Invalid = true` 并显示 `AlertTone.Danger` 错误横幅。
3. **忘记密码视图**：点击 `"Forgot password?"` 原地切换至 `"Reset your password"`，校验邮箱后显示 `AlertTone.Success` 的 `"Reset link sent"` 提示，并提供 `"Back to sign in"` 返回按钮。
4. **已登录视图**：验证通过后触发 `OnSignedIn(email)`，展示 `"Signed in"`、`"Welcome back, {email}."` 与 `"Sign out"` 退出按钮；点击 `"Sign out"` 后退出已登录视图并触发 `OnSignedOut`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 登录表单、忘记密码视图、校验提示与已登录确认页之间的切换通过 AwAUI 响应式重建驱动，按钮与输入原语遵循 `ArcThemeManager.MotionLevel` 设置。

## 无障碍与键盘

- **错误字段高亮**：校验失败时自动对对应 `Input` 或 `PasswordField` 设置 `Invalid = true` 并显示危险色 `Alert`。
- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）在出现校验错误或登录成功（`"Signed in as {email}"`）时向屏幕阅读器播报。
- **键盘导航**：`Tab` / `Shift+Tab` 依次移动经过邮箱、密码、密码显隐开关、`"Remember me"` 复选框、`"Forgot password?"` 与 `"Sign in"` 按钮；按 `Enter` 或 `Space` 激活当前按钮或切换复选框。

## API 参考

`SignIn` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Subtitle` | `string` | `"Enter your workspace credentials to continue."` | 显示在 `Title` 下方的副标题说明文案。 |
| `Title` | `string` | `"Sign in to your account"` | 显示在登录卡片顶部的主标题。 |
| `OnSignedIn` | `Action<string>?` | `null` | 登录校验通过时触发，传入去除首尾空白的邮箱字符串。 |
| `OnSignedOut` | `Action?` | `null` | 在已登录确认视图中点击 `"Sign out"` 按钮时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [Login split](/arc/login-split)：在产品卖点与客户证言旁嵌入 `SignIn` 表单的双栏登录布局。
- [Login centered](/arc/login-centered)：居中卡片布局，增加 GitHub/Google 单点登录按钮与魔术链接切换。
- [Glass split sign in](/arc/glass-split-signin)：带程序化玻璃艺术面板与异步 `OnSignIn` / `OnProvider` 回调的分栏登录卡片。
- [Sign up form](/arc/signup-form)：配套账户注册卡片，带密码强度指示条与条款勾选。
- [Login](/arc/login)：可在 Compact、Centered、Split 与 Immersive 间切换的认证布局展示页。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Auth/SignIn.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
