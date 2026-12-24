---
title: "邮件链接登录"
summary: "通过电子邮件一次性链接进行无密码登录：输入邮箱地址、在收件箱等待页查看重发冷却状态，并在链接过期后请求新链接。"
---

<Demo name="Magic link sign-in" />

## 何时使用

`MagicLinkSignIn` 在紧凑的 `max-w-sm` `BlockParts.Shell` 卡片内实现了完整的无密码邮件链接登录流程。用户输入工作邮箱后进入 `"Check your inbox"` 等待视图（支持重发冷却与更换邮箱），可体验或处理链接过期（`"expired"`）后的重新发送，并最终进入 `"Signed in via magic link"` 成功状态。

- **低频使用的消费者门户或后台**：用户无需记忆密码，通过 15 分钟有效的一次性邮件链接即可快速完成登录。
- **团队邀请与首次邮箱确认**：流程聚焦单个邮箱输入框与主按钮，在完成登录的同时验证邮箱所有权。
- **交互式状态机演示**：卡片内置 `"Simulate link click"` 与 `"Simulate expired"` 触发按钮，无需接入后端即可走通 `enter`、`sent`、`expired` 与 `verified` 四个阶段。

## 何时不用

- **每天高频打开、适合密码或 SSO 的工作台**：请使用 [Sign in](/arc/sign-in) 或 [Glass split sign in](/arc/glass-split-signin)。
- **需要用户在页面内回填六位数字验证码**：请使用 [OTP input](/arc/otp-input)。
- **需要在同一卡片内切换密码与魔术链接的居中布局**：请使用 [Login centered](/arc/login-centered)。
- **多步骤表单配置或新账户注册**：请使用 [Multi-step form](/arc/multi-step-form) 或 [Sign up form](/arc/signup-form)。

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

<MagicLinkSignIn Class="mx-auto" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var magicLink = new MagicLinkSignIn
{
    Class = "mx-auto",
};
```

### 结构与阶段

`MagicLinkSignIn` 在 `max-w-sm w-full` 的 `BlockParts.Shell`（`arc-block-magic-link-sign-in`）内管理四个阶段：

1. **`enter`（输入邮箱）**：展示强调色邮件图标、`"Sign in with a magic link"` 标题、`"Work email"` 输入框（默认 `"maya@acme.dev"`）以及占满宽度的 `"Send magic link"` 按钮。邮箱为空或不含 `@` 时，字段下方显示 `"Enter a valid email address."`。
2. **`sent`（查看收件箱）**：展示收件箱图标、`"Check your inbox"` 及当前邮箱与 15 分钟有效期说明，并提供 `"Simulate link click"`、`"Simulate expired"`、`"Use different email"` 和重发按钮（点击重发会递增 `_resendCount`、将 `_cooldownSec` 设为 `30` 并禁用按钮，显示 `"Resent (30s)"`）。
3. **`expired`（链接已过期）**：展示警告图标、`"That sign-in link expired"` 说明一次性链接的 15 分钟安全策略，并提供占满宽度的 `"Send fresh link"` 按钮。
4. **`verified`（登录成功）**：展示成功图标、`"Signed in via magic link"` 确认文案与 `"Start over"` 重置按钮。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 四个阶段（`enter`、`sent`、`expired`、`verified`）之间通过 AwAUI 响应式重建切换，按钮按压反馈与焦点环过渡遵循 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）。

## 无障碍与键盘

- **阶段实时播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）播报当前步骤变化（`"Magic link sign-in step: enter"` / `"sent"` / `"expired"` / `"verified"`）。
- **重发冷却可访问性**：冷却期间重发按钮设置 `Disabled = true`，并在按钮文本中直接标明剩余秒数（`"Resent (30s)"`）。
- **键盘交互**：`Tab` / `Shift+Tab` 在邮箱输入框（`InputType = "email"`）与各阶段操作按钮间移动，按 `Enter` 或 `Space` 激活聚焦按钮。

## API 参考

`MagicLinkSignIn` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [OTP input](/arc/otp-input)：六位数字验证码输入流程，支持自动跳格、粘贴与重发计数。
- [Login centered](/arc/login-centered)：居中卡片布局，支持 SSO 按钮与魔术链接模式切换。
- [Sign in](/arc/sign-in)：独立单栏邮箱密码登录卡片，含忘记密码视图。
- [Two-factor setup](/arc/two-factor-setup)：分步两步验证配置流程，包含二维码、验证码确认与恢复码。
- [Login](/arc/login)：可在 Compact、Centered、Split 与 Immersive 间切换的认证布局展示页。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Auth/MagicLinkSignIn.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
