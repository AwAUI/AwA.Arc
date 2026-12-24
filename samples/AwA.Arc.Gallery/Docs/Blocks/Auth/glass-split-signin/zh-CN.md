---
title: "玻璃分栏登录"
summary: "分栏式登录卡片，左侧呈现程序绘制的扇形透明玻璃面板与客户证言，右侧提供完整的邮箱、密码与第三方登录表单。"
---

<Demo name="Glass split sign in" />

## 何时使用

`GlassSplitSignIn` 提供开箱即用的分栏认证卡片：左侧通过 `DrawingSurface` 程序化绘制受 Cycles 光学启发的扇形透明玻璃面板与客户证言，右侧承载完整的邮箱、密码与 OAuth 登录表单。组件内置客户端格式校验、带弹簧展开效果的内联错误提示，以及开箱即可演示的异步登录模拟，方便在接入真实后端前直接验证交互。

- **SaaS 与开发者工具入口页**：在紧凑表单旁展示高质感品牌视觉与真实客户证言，提升首屏信任感。
- **同时支持单点登录与密码的产品**：在常规邮箱密码表单上方配置有序的第三方登录提供商（内置 `google`、`github` 图标，也支持自定义标识），并配套密码可见性切换与忘记密码流程。
- **需要明暗主题双图适配的品牌页**：通过 `Image`（`GlassSplitImage`）传入浅色与深色模式专用的竖版图片覆盖默认玻璃渲染，同时保留左下角留白区域的证言排版。
- **从原型平滑过渡到生产认证**：先利用内置模拟延迟测试加载态、错误提示与登录成功动画，再接入 `OnSignIn` 和 `OnProvider` 回调。

## 何时不用

- **模态框或无需配图的紧凑卡片**：只需要单栏表单时，请使用 [Sign in](/arc/sign-in) 或 [Login centered](/arc/login-centered)。
- **无密码的邮箱登录流程**：需要发送一次性登录链接时请使用 [Magic link sign-in](/arc/magic-link-sign-in)，需要六位验证码时请使用 [OTP input](/arc/otp-input)。
- **新用户注册页面**：需要姓名、密码强度指示条与条款勾选时，请使用 [Sign up form](/arc/signup-form)。
- **侧重产品特性列表而非玻璃视觉的分栏页**：左侧需要展示卖点条目与客户引用时，请使用 [Login split](/arc/login-split)。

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

<GlassSplitSignIn Brand="Northwind"
                  Title="Sign in to Northwind"
                  Description="Pick up where your team left off."
                  DefaultEmail="maya@northwind.com"
                  Providers='@(["google", "github"])'
                  Quote="We moved four teams onto Northwind in a week. Reviews that took days now close before lunch."
                  Author='@(new GlassSplitAuthor("Sofia Ramirez", "Head of Product, Northwind"))'
                  OnSignIn="@HandleSignInAsync"
                  OnProvider="@HandleProviderAsync" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var signIn = new GlassSplitSignIn
{
    Brand = "Northwind",
    Title = "Sign in to Northwind",
    Description = "Welcome back. Pick up where your team left off.",
    DefaultEmail = "maya@northwind.com",
    Providers = ["google", "github"],
    OnSignIn = async credentials =>
    {
        await authService.SignInWithPasswordAsync(credentials.Email, credentials.Password);
    },
    OnProvider = async provider =>
    {
        await authService.StartOAuthAsync(provider);
    },
    OnForgotPassword = () => emailService.TriggerResetToast(),
    OnCreateAccount = () => router.Navigate("/signup"),
};
```

### 结构

1. **视觉面板（`arc-glass-split-media`）**：当 `Image` 为 `null` 时，在 `DrawingSurface` 上绘制蓝紫、珊瑚红与琥珀色光场之上的四层倒角透明玻璃面板；传入 `Image` 时则展示对应主题图片。
2. **证言叠加层（`arc-glass-split-quote`）**：当视口宽度达到 `760px` 且 `ShowQuote` 为 `true`、`Quote` 非空时，在视觉面板左下角平缓区域（`max-w-[264px]`）展示引语与 `Author` 头像/首字母、姓名及职位。
3. **品牌头部（`arc-glass-split-brand`）**：并排显示 `Logo`（默认为 Halden 叠层面板 SVG 标志）与 `Brand` 名称。
4. **第三方登录区（`arc-glass-split-providers`）**：以 1 列或 2 列网格呈现 OAuth 按钮（`google` 与 `github` 自带 CC0 矢量图标，其余标识自动首字母大写）及 `"or continue with email"` 分隔线；将 `Providers` 设为空列表即可整体隐藏。
5. **凭据表单（`arc-glass-split-form`）**：包含邮箱输入框、带 `"Forgot password?"` 按钮与显隐切换按钮（`ArcBlurSwap` 图标）的密码框、基于 `ArcSpringDisclosure` 的内联错误槽位，以及占满宽度的 `Sign in` 主按钮。
6. **礼貌实时脚注与条款提示**：脚注区（`aria-live="polite"`）通过 `ArcBlurSwap` 在 `"New to {Brand}? Create an account"` 与密码重置已发送提示之间切换；底部展示条款说明。
7. **登录成功视图（`arc-glass-split-signed-in`）**：展示 `48x48` `DrawingSurface` 细线圆环对勾动画、`"You're signed in"` 标题、已登录账号或方式，以及 `"Sign out / Try again"` 重置按钮。

### 校验、模拟与状态

- **客户端校验**：提交时校验邮箱非空且格式合法（`"Enter your email address."` / `"Enter a valid email address."`）、密码至少 8 位（`"Enter your password."` / `"Password must be at least 8 characters."`），自动聚焦首个出错字段，并在继续输入时清除错误。
- **忙碌状态**：`OnSignIn` 或 `OnProvider` 执行期间，触发按钮展示加载指示器，其余输入框与按钮自动禁用，防止重复提交。
- **异常处理**：在 `OnSignIn` 或 `OnProvider` 中抛出异常时，异常 `Message` 会直接显示在密码框下方的内联错误区域。
- **默认模拟行为**：未提供 `OnSignIn` 时，提交会模拟 `900ms` 异步请求，拒绝 `"password"`（提示 `"That email and password don't match."`）并放行其他 8 位及以上密码；未提供 `OnProvider` 时，点击提供商按钮会模拟 `650ms` 跳转并进入已登录状态。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-radius-control`, `--arc-radius-surface`, `--arc-scrim`, `--arc-surface`

### 响应式行为

- 根容器启用 `@container` 容器查询，依据所在容器宽度而非窗口宽度切换布局。
- 容器宽度达到 `760px` 及以上（`@[760px]`）时呈双栏 `grid-cols-2` 布局（最大宽度 `1200px`，最小高度 `720px`），展示完整玻璃面板与左下角证言；达到 `1080px` 及以上时表单侧水平内边距增至 `px-16`。
- 低于 `760px`（`@max-[759px]`）时折叠为单栏，顶部视觉面板压缩为 `112px` 横条并隐藏证言，确保表单优先展示。

## 动效

- **阶段交叉淡入淡出**：在表单态与已登录态之间切换时，退出阶段播放渐隐动画（**Full** 为 `170ms`，**Reduced** 为 `135ms`），**Off** 模式下立即切换。
- **圆环对勾绘制**：进入已登录态后延迟 `90ms` 启动 `DrawingSurface` 动画，通过 `UIClock` 与 `ArcMotionPresets.Smooth` 弹簧曲线绘制圆环与对勾；在 **Reduced** 或 **Off** 模式下直接呈现完成态。
- **微交互**：内联校验错误通过 `ArcSpringDisclosure`（`ArcSpring.Smooth` / `ArcSpring.Quick`）弹性展开与收起；密码显隐图标与脚注提示通过 `ArcBlurSwap` 切换。

## 无障碍与键盘

- **地标与实时区域**：根容器标记为 `Role.Region`，`aria-label` 默认取 `Title`（为空时回退至 `"Sign in"`）。内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）向读屏器播报登录成功、表单校验错误与重置链接发送状态。
- **字段语义**：邮箱与密码标签通过 `For` 关联对应输入框；校验失败时自动设置 `aria-invalid="true"` 与指向错误区域的 `aria-describedby`。
- **密码显隐按钮**：暴露 `aria-pressed`、指向密码框 ID 的 `aria-controls`，并在 `"Show password"` 与 `"Hide password"` 之间切换 `aria-label`。
- **键盘交互**：`Tab` / `Shift+Tab` 依次流经 OAuth 按钮、邮箱、`"Forgot password?"`、密码、显隐切换、`Sign in` 与 `"Create an account"`；在邮箱或密码框按 `Enter` 可直接提交。

## API 参考

`GlassSplitSignIn` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Author` | `GlassSplitAuthor?` | `GlassSplitAuthor`（`"Sofia Ramirez"`、`"Head of Product, Northwind"`） | 显示在 `Quote` 下方的证言作者信息。 |
| `Brand` | `string` | `"Halden"` | 显示在品牌图标旁、脚注及已登录确认文案中的产品名称。 |
| `DefaultEmail` | `string` | `"maya@northwind.com"` | 回访用户的默认预填邮箱；传空字符串则保持空白。 |
| `Description` | `string?` | `"Welcome back. Pick up where your team left off."` | 标题下方的简短副标题；为 `null` 或空串时隐藏。 |
| `Image` | `GlassSplitImage?` | `null` | 可选的明暗双色自定义图片覆盖；为 `null` 时渲染程序绘制的透明玻璃面板。 |
| `Quote` | `string?` | `"We moved four teams onto Halden in a week. Reviews that took days now close before lunch."` | 宽屏下显示在玻璃面板左下角的客户证言；为 `null` 或空串时隐藏。 |
| `ShowQuote` | `bool` | `true` | 控制宽屏视口下是否展示客户证言叠加层。 |
| `Title` | `string` | `"Sign in to Halden"` | 表单主标题（`28px` 展示字号）及区域无障碍名称。 |
| `Providers` | `IReadOnlyList<string>` | `["google", "github"]` | 按顺序显示的第三方登录标识；传空列表可隐藏按钮网格与分隔线。 |
| `Logo` | `Node?` | `null` | 可选自定义品牌图标；默认使用 Halden 叠层面板 SVG 标志。 |
| `OnCreateAccount` | `Action?` | `null` | 点击脚注中的 `Create an account` 时触发。 |
| `OnForgotPassword` | `Action?` | `null` | 点击 `Forgot password?` 时触发，随后脚注会播报重置链接已发送。 |
| `OnProvider` | `Func<string, Task>?` | `null` | 异步 OAuth 登录回调。抛出异常会在密码框下方显示错误信息；为 `null` 时模拟 `650ms` 流程。 |
| `OnSignIn` | `Func<GlassSplitCredentials, Task>?` | `null` | 客户端校验通过后调用的异步登录回调。抛出异常会在密码框下方显示错误信息；为 `null` 时模拟 `900ms` 流程。 |
| `Class` | `string?` | `null` | 合并到根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `GlassSplitAuthor` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 证言作者的显示姓名。 |
| `Role` | `string` | `—` | 显示在作者姓名下方的职位与公司信息。 |
| `Avatar` | `string?` | `null` | 可选头像图片 URL（`http://`、`https://`、`/`、`data:`）或缩写覆盖；默认从姓名自动提取首字母。 |

### `GlassSplitCredentials` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Email` | `string` | `—` | 用户输入的去除首尾空白后的邮箱地址。 |
| `Password` | `string` | `—` | 用户输入的密码字符串。 |

### `GlassSplitImage` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Light` | `string` | `—` | 浅色外观下使用的图片路径或 URL。 |
| `Dark` | `string` | `—` | 深色外观下使用的图片路径或 URL（为空时回退至 `Light`）。 |

## 相关组件

- [Login](/arc/login)：交互式认证布局展示页，支持在 Compact、Centered、Split 与 Immersive 之间切换。
- [Login split](/arc/login-split)：双栏分栏登录布局，左侧展示产品亮点与客户评价。
- [Login immersive](/arc/login-immersive)：全幅氛围背景配合半透明磨砂卡片的沉浸式登录布局。
- [Sign in](/arc/sign-in)：独立的单栏邮箱与密码登录卡片，内置忘记密码流程。
- [Sign up form](/arc/signup-form)：带密码强度指示条与条款确认的账户注册表单。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Auth/GlassSplitSignIn.cs`
- `src/AwA.Arc.Blocks.App/Blocks/Auth/GlassSplitSignIn/GlassSplitArtworkPainter.cs`
- `src/AwA.Arc.Blocks.App/Blocks/Auth/GlassSplitSignIn/GlassSplitMarks.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
