---
title: "分栏登录"
summary: "双栏分栏登录布局，左侧展示高对比度产品特性与客户证言，右侧嵌入完整的 SignIn 登录表单。"
---

<Demo name="Login split" />

## 何时使用

`LoginSplit` 在响应式的双栏 `BlockParts.Shell` 容器中，将左侧高对比度深色品牌栏（`bg-foreground text-background`）与右侧嵌入的 [Sign in](/arc/sign-in) 登录卡片组合在一起。左侧展示 `BrandName`、三条核心产品亮点以及客户证言卡片（`Quote`、`QuoteAuthor`、`QuoteRole`）；右侧负责凭据认证，并在登录成功后通过实时会话徽章反馈当前账号。

- **B2B SaaS 与开发者平台登录页**：在表单旁突出企业级合规、全球边缘节点延迟与细粒度权限能力，并辅以客户证言提升转化率。
- **桌面端宽屏认证入口**：在 `md` 断点以上自动切换为左右等宽双栏（`grid-cols-1 md:grid-cols-2`、`min-h-[440px]`），窄屏下垂直堆叠。
- **开箱即用的表单组合**：右侧直接复用 `SignIn` 的邮箱校验、记住我与忘记密码流程，并通过 `OnSignedIn` 与 `OnSignedOut` 实时展示或清除 `"Session active: {email}"` 状态徽章。

## 何时不用

- **左侧需要程序化透明玻璃面板、OAuth 按钮与异步回调**：请使用 [Glass split sign in](/arc/glass-split-signin)。
- **空间有限的单栏居中登录卡**：请使用 [Login centered](/arc/login-centered) 或 [Sign in](/arc/sign-in)。
- **全幅氛围背景配合半透明卡片**：请使用 [Login immersive](/arc/login-immersive)。
- **新用户注册页面**：请使用 [Sign up form](/arc/signup-form)。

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

<LoginSplit BrandName="Northwind Cloud"
            Quote="Switching our developer console to Northwind cut onboarding from three days to fifteen minutes."
            QuoteAuthor="Elena Vance"
            QuoteRole="VP of Engineering, Northstar" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var splitLogin = new LoginSplit
{
    BrandName = "Northwind Cloud",
    Quote = "\"Onboarding dropped from three days to fifteen minutes after migrating to Arc.\"",
    QuoteAuthor = "Elena Vance",
    QuoteRole = "VP of Engineering, Northstar",
    Class = "max-w-4xl mx-auto",
};
```

### 结构与响应式布局

1. **外壳容器（`arc-block-login-split`）**：在 `BlockParts.Shell` 内部构建 `grid-cols-1 md:grid-cols-2 min-h-[440px]` 响应式网格。
2. **左侧品牌与背书栏**：采用 `bg-foreground text-background` 与 `p-7` 内边距，由上至下分为三层：
   - 品牌标识行（强调色徽章内的 `ArcIcons.Sparkles` 图标与 `BrandName`）。
   - 价值主张标题（`"Ship reliable interfaces faster with built-in telemetry and auth."`）与三条带图标的特性列表（`ShieldCheck`、`Zap`、`Users`）。
   - 描边证言卡片（`border-background/15 bg-background/5`），展示 `Quote`、基于 `QuoteAuthor` 生成的小号 `Avatar`、`QuoteAuthor` 及 `QuoteRole`。
3. **右侧表单栏**：居中放置无外框的 `SignIn` 实例（标题 `"Welcome back"`），在 `OnSignedIn` 触发后显示绿点状态徽章（`"Session active: {email}"`），并在 `OnSignedOut` 触发后清除该徽章。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 双栏与单栏的切换由响应式网格断点控制；表单交互、忘记密码视图切换以及状态徽章更新由内置 `SignIn` 与 `Badge` 按 `ArcThemeManager.MotionLevel` 驱动。

## 无障碍与键盘

- **色彩对比度**：左侧面板采用成对的 `bg-foreground` 与 `text-background` 语义令牌，在浅色与深色外观下均保持高可读性。
- **表单无障碍继承**：输入框标签关联、错误高亮、`Remember me` 复选框、忘记密码切换以及 `BlockAnnouncer` 状态播报均由右侧内嵌的 `SignIn` 提供。
- **键盘导航**：`Tab` / `Shift+Tab` 可直接流经右侧 `SignIn` 表单中的邮箱、密码、记住我、忘记密码链接与登录按钮。

## API 参考

`LoginSplit` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `BrandName` | `string` | `"Arc Platform"` | 左侧品牌标志旁显示的产品或品牌名称。 |
| `Quote` | `string` | `"\"Switching our developer console to Arc cut our onboarding setup time from three days to fifteen minutes.\""` | 左侧证言卡片中展示的客户引语文本。 |
| `QuoteAuthor` | `string` | `"Elena Vance"` | 证言作者姓名，同时用于生成小号 `Avatar` 缩写。 |
| `QuoteRole` | `string` | `"VP of Engineering, Northstar"` | 显示在作者姓名下方的职位或公司名称。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [Glass split sign in](/arc/glass-split-signin)：带程序化玻璃艺术面板、OAuth 按钮与异步回调的分栏登录卡片。
- [Sign in](/arc/sign-in)：`LoginSplit` 右侧内嵌的独立单栏邮箱密码登录表单。
- [Login](/arc/login)：可在 Compact、Centered、Split 与 Immersive 间切换的认证布局展示页。
- [Login centered](/arc/login-centered)：居中卡片布局，内置 SSO 按钮与魔术链接切换。
- [Login immersive](/arc/login-immersive)：全幅背景加半透明磨砂卡片的沉浸式登录布局。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Auth/LoginSplit.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
