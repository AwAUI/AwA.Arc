---
title: "居中登录"
summary: "居中卡片式登录布局，内置 GitHub 与 Google 单点登录按钮、邮箱/密码输入框以及魔术链接模式切换。"
---

<Demo name="Login centered" />

## 何时使用

`LoginCentered` 在柔和的浅灰背景舞台（`bg-surface-muted/40`）中央呈现一张结构紧凑的 `max-w-sm` 登录卡片，整合了品牌标志与标题、并排的 `GitHub` / `Google` 第三方登录按钮、邮箱密码表单，以及可在密码登录和无密码魔术链接之间切换的切换按钮。

- **独立 SaaS 或云产品登录页**：通过 `BrandName` 指定产品名，即可将居中的登录体验直接放入 `/login` 页面。
- **同时提供 SSO 与邮箱凭据的工作区**：在经典邮箱表单上方提供一键 `GitHub` 与 `Google` 入口，并允许用户随时切换为发送魔术链接。
- **需自带外层舞台框的嵌入式认证区**：卡片外框与内边距开箱即用，可直接嵌入全屏页面或宽标签页中。

## 何时不用

- **需要双栏配图、产品卖点或客户证言**：请使用 [Glass split sign in](/arc/glass-split-signin) 或 [Login split](/arc/login-split)。
- **需要铺满画面的氛围背景与通行密钥按钮**：请使用 [Login immersive](/arc/login-immersive)。
- **仅需裸卡片（含“记住我”和独立的忘记密码流程）**：请使用 [Sign in](/arc/sign-in)。
- **需要收件箱等待、重发倒计时与链接过期刷新流程**：请使用 [Magic link sign-in](/arc/magic-link-sign-in)。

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

<LoginCentered BrandName="Northwind Cloud" Class="min-h-[520px]" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var centeredLogin = new LoginCentered
{
    BrandName = "Northwind Cloud",
    Class = "min-h-[520px] w-full",
};
```

### 结构与状态

1. **外层居中舞台（`arc-block-login-centered`）**：带边框与圆角（`rounded-surface`）的弱化背景容器（`bg-surface-muted/40`、`p-8`），使内部卡片保持居中。
2. **卡片头部**：`size-10` 品牌图标徽章（`ArcIcons.Sparkles`）、`"Sign in to {BrandName}"` 标题与 `"Continue with SSO or your workspace email."` 副标题。
3. **SSO 按钮网格**：`grid-cols-2` 排列的 `GitHub` 与 `Google` 次级按钮，点击后会立即更新状态横幅（`"Signed in with GitHub SSO"` / `"Signed in with Google Workspace"`）。
4. **分隔线与凭据字段**：`"or continue with email"` 分隔线、邮箱输入框（默认 `"maya@acme.dev"`，`InputType = "email"`），以及密码输入框 `PasswordField`（默认 `"ArcDesign2026!"`，切换至魔术链接模式时隐藏）。
5. **主操作与模式切换**：全宽主按钮（`"Continue"` 或 `"Email magic link"`）与下方的幽灵按钮（`"Sign in with a magic link instead"` / `"Use password instead"`）。
6. **内联提示横幅**：邮箱为空或缺少 `@` 时显示 `AlertTone.Danger` 错误提示（`"Enter a valid email address first."`）；校验通过后展示 `AlertTone.Success` 成功横幅。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 在密码登录、魔术链接模式与提示横幅之间切换时，由 AwAUI 响应式重建驱动更新，并继承底层 `Button`、`Input`、`PasswordField` 与 `Alert` 对 `ArcThemeManager.MotionLevel` 的响应策略。

## 无障碍与键盘

- **实时状态播报**：将可视 `Alert` 与隐藏的 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）同步，确保校验错误与登录成功消息均能被屏幕阅读器朗读。
- **表单语义**：邮箱框设置 `InputType = "email"`，`PasswordField` 内置掩码与显隐切换，所有按钮均呈现清晰的键盘焦点环。
- **键盘导航**：使用 `Tab` / `Shift+Tab` 依次在 `GitHub`、`Google`、邮箱框、密码框（可见时）、主按钮及模式切换按钮间移动，按 `Enter` 或 `Space` 激活聚焦按钮。

## API 参考

`LoginCentered` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `BrandName` | `string` | `"Arc Cloud"` | 渲染在卡片标题（`"Sign in to {BrandName}"`）中的产品或品牌名称。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [Login](/arc/login)：可在 Compact、Centered、Split 与 Immersive 间切换的认证布局展示页。
- [Login immersive](/arc/login-immersive)：全幅背景加半透明磨砂卡片的沉浸式登录布局。
- [Sign in](/arc/sign-in)：独立单栏邮箱密码登录卡片，含“记住我”与忘记密码视图。
- [Magic link sign-in](/arc/magic-link-sign-in)：含查看收件箱、重发倒计时与过期链接刷新的多阶段魔术链接流程。
- [Glass split sign in](/arc/glass-split-signin)：带透明玻璃艺术绘制与客户证言的分栏登录卡片。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Auth/LoginCentered.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
