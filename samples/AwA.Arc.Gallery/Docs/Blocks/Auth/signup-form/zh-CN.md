---
title: "注册表单"
summary: "账户注册表单卡片，包含姓名、工作邮箱、密码强度实时评估条、服务条款勾选框、输入校验与创建成功状态。"
---

<Demo name="Sign up form" />

## 何时使用

`SignupForm` 在 `BlockParts.Shell` 中提供紧凑的（`max-w-sm`）新用户注册卡片。它采集全名、工作邮箱与密码，并在密码框下方实时渲染 `PasswordStrength` 强度指示条；通过 `Checkbox` 确认服务条款并在客户端校验全部字段后，触发 `OnAccountCreated(fullName, email)` 回调并切换至 `"Account created"` 欢迎页面。

- **自助式 SaaS 试用注册**：通过 `Title` 与 `Subtitle` 自定义引导文案（默认突出 14 天 Pro 试用无需信用卡），并在 `OnAccountCreated` 中接入后台开户逻辑。
- **需要即时密码强度反馈的注册页**：将 `PasswordStrength`（`ShowLabel = true`）直接组合在 `PasswordField` 下方，边输入边评估密码复杂度。
- **嵌套在弹窗或布局切换器中的注册表单**：可直接放入居中舞台（如 [Login](/arc/login) 的 `Sign up` 模式）或独立 `/signup` 路由。

## 何时不用

- **老用户登录**：请使用 [Sign in](/arc/sign-in)、[Login centered](/arc/login-centered) 或 [Glass split sign in](/arc/glass-split-signin)。
- **需要分步采集工作区标识、团队规模与安全策略**：请使用 [Multi-step form](/arc/multi-step-form)。
- **在自定义表单中单独使用密码组件**：请直接使用 [Password strength](/arc/password-strength) 或 [Password field](/arc/password-field)。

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

<SignupForm Title="Create your Northwind account"
            Subtitle="Start with a 14-day team trial. No credit card required."
            OnAccountCreated="@HandleAccountCreated" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var signup = new SignupForm
{
    Title = "Create your workspace account",
    Subtitle = "Start with a 14-day Pro trial. No credit card required.",
    OnAccountCreated = (fullName, email) => authService.RegisterAsync(fullName, email),
};
```

### 结构与校验规则

1. **顶部标题区**：渲染 `Title` 与 `Subtitle`。
2. **表单字段**：
   - `"Full name"` 文本输入框（默认 `"Jordan Rivera"`）。
   - `"Work email"` 邮箱输入框（`InputType = "email"`，默认 `"jordan@northstar.dev"`）。
   - `"Password"` `PasswordField`（默认 `"N0rthstar!2026"`），下方紧跟实时更新的 `PasswordStrength`（`ShowLabel = true`）。
   - `"I agree to the Terms of Service and Privacy Policy"` 复选框（默认勾选）。
3. **客户端校验顺序**：点击 `"Create account"` 时依次检查：
   - 姓名非空（`"Please enter your name."`）。
   - 邮箱非空且包含 `@`（`"Please enter a valid work email."`）。
   - 密码至少 8 位（`"Password must be at least 8 characters."`）。
   - 已勾选服务条款（`"You must accept the terms to continue."`）。
4. **注册成功态**：校验通过后调用 `OnAccountCreated(trimmedName, trimmedEmail)`，卡片切换为 `"Account created"` 欢迎界面，并提供 `"Create another"` 重置按钮。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 密码强度条随每次按键即时更新分段长度与颜色；错误提示横幅与 `"Account created"` 状态转换继承 `PasswordStrength`、`Checkbox`、`Alert` 与 `Button` 对 `ArcThemeManager.MotionLevel` 的响应。

## 无障碍与键盘

- **状态实时播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）在校验失败或账户创建完成（`"Account created for {fullName}"`）时播报提示。
- **字段语义**：所有输入字段均配明确文本标签，邮箱字段设置 `InputType = "email"`，条款复选框直接绑定标签文本以便点击与读屏器识别。
- **键盘导航**：`Tab` / `Shift+Tab` 依次移动经过姓名、工作邮箱、密码、密码显隐按钮、服务条款复选框与 `"Create account"` 按钮；按 `Space` 切换复选框，按 `Enter` 或 `Space` 触发按钮。

## API 参考

`SignupForm` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Subtitle` | `string` | `"Start with a 14-day Pro trial. No credit card required."` | 显示在 `Title` 下方的副标题说明文案。 |
| `Title` | `string` | `"Create your workspace account"` | 注册卡片顶部显示的主标题。 |
| `OnAccountCreated` | `Action<string, string>?` | `null` | 全部表单校验通过后触发，依次传入去除首尾空白的姓名与邮箱。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [Password strength](/arc/password-strength)：嵌入在密码框下方的实时密码强度评估原语。
- [Sign in](/arc/sign-in)：配套单栏登录卡片，含记住我与忘记密码流程。
- [Multi-step form](/arc/multi-step-form)：注册后的四步工作区初始化向导。
- [Login](/arc/login)：在 `Sign up` 模式下展示 `SignupForm` 的交互式认证展示页。
- [Two-factor setup](/arc/two-factor-setup)：注册完成后的两步验证启用流程。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Auth/SignupForm.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
