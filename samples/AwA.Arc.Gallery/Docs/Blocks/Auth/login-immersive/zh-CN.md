---
title: "沉浸式登录"
summary: "全幅氛围背景登录布局，中央呈现半透明磨砂玻璃卡片、系统运行状态徽章、凭据表单与通行密钥按钮。"
---

<Demo name="Login immersive" />

## 何时使用

`LoginImmersive` 将登录表单置于全幅氛围背景（`.arc-app-immersive-bg`）中央的半透明磨砂卡片（`bg-surface/90`、`backdrop-blur-md`、`shadow-floating`）中，同时整合品牌标识、实时服务状态徽章、邮箱密码表单以及一键通行密钥入口。

- **面向消费者或创意工作室的产品入口**：通过 `BrandName` 与 `Headline` 塑造沉浸式品牌首屏，同时保持表单高对比度与易读性。
- **支持通行密钥与传统密码双路径的登录页**：在主按钮 `Sign in` 旁直接提供带指纹图标的 `Passkey` 按钮。
- **需要展示服务健康状态的云控制台**：卡片顶部内置 `"All systems operational"` 状态徽章，让用户在登录前即可确认系统可用性。

## 何时不用

- **需要双栏玻璃艺术画或产品卖点对比**：请使用 [Glass split sign in](/arc/glass-split-signin) 或 [Login split](/arc/login-split)。
- **需要 GitHub / Google 单点登录按钮与魔术链接切换**：请使用 [Login centered](/arc/login-centered)。
- **只需要无背景外框的紧凑卡片（含“记住我”与忘记密码）**：请使用 [Sign in](/arc/sign-in)。
- **无密码邮件链接或六位验证码流程**：请使用 [Magic link sign-in](/arc/magic-link-sign-in) 或 [OTP input](/arc/otp-input)。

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

<LoginImmersive BrandName="Northwind Studio"
                Headline="Welcome back to your workspace"
                Class="min-h-[540px]" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var immersiveLogin = new LoginImmersive
{
    BrandName = "Northwind Studio",
    Headline = "Step back into your workspace",
    Class = "min-h-[540px] w-full",
};
```

### 结构与状态

1. **全幅背景舞台（`arc-block-login-immersive`）**：应用 `.arc-app-immersive-bg`，默认最小高度 `440px`、内边距 `p-10`，带圆角与 1 px 边框。
2. **磨砂玻璃卡片**：最大宽度 `max-w-md`，使用 `bg-surface/90`、`backdrop-blur-md`、`border-border/80` 与 `shadow-floating` 悬浮阴影。
3. **品牌与状态栏**：左侧展示 `ArcIcons.Sparkles` 与全大写的 `BrandName`，右侧展示 `BadgeVariant.Success` 圆点徽章（`"All systems operational"`）。
4. **标题与凭据字段**：呈现 `Headline`（`text-xl font-semibold`）、`"Passkey, SSO, or email credentials supported."` 副标题、`"Email"` 输入框（默认 `"maya@acme.dev"`）以及 `"Password"` `PasswordField`（默认 `"ArcDesign2026!"`）。
5. **操作按钮与反馈横幅**：并排放置 `"Sign in"` 主按钮与 `"Passkey"` 次级按钮。提交时校验邮箱包含 `@` 且密码不少于 6 个字符；校验失败显示 `AlertTone.Danger` 横幅，登录或 Touch ID 通行密钥验证成功显示 `AlertTone.Success` 横幅。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 提示横幅出现与按钮交互状态由 AwAUI 响应式重建驱动，并继承 `Button`、`Input`、`PasswordField` 与 `Alert` 对 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）的支持。

## 无障碍与键盘

- **状态播报**：校验错误、会话登录成功与 Touch ID 通行密钥验证消息均同步输出到 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）。
- **字段语义**：邮箱输入框设置 `InputType = "email"`，`PasswordField` 支持键盘可达的密码掩码与显隐切换，并在所有控件上保留 OKLCH 高对比焦点环。
- **键盘导航**：`Tab` / `Shift+Tab` 在邮箱、密码、密码显隐开关、`Sign in` 与 `Passkey` 之间依次移动，按 `Enter` 或 `Space` 触发当前按钮。

## API 参考

`LoginImmersive` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `BrandName` | `string` | `"Arc Studio"` | 卡片顶部以大写样式显示的产品或品牌名称。 |
| `Headline` | `string` | `"Step back into your workspace"` | 显示在凭据字段上方的主标题文案。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [Login](/arc/login)：可在 Compact、Centered、Split 与 Immersive 间切换的认证布局展示页。
- [Login centered](/arc/login-centered)：居中卡片布局，内置 GitHub/Google 单点登录按钮与魔术链接切换。
- [Glass split sign in](/arc/glass-split-signin)：带程序化玻璃绘制与客户证言的分栏登录卡片。
- [Login split](/arc/login-split)：双栏分栏登录布局，搭配产品特性列表与客户评价。
- [Sign in](/arc/sign-in)：独立单栏邮箱密码登录卡片，含忘记密码流程。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Auth/LoginImmersive.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
