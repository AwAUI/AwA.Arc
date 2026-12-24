---
title: "登录布局集合"
summary: "交互式认证布局展示区块，可在 Compact、Centered、Split 与 Immersive 构图以及登录/注册模式之间实时切换。"
---

<Demo name="Login" />

## 何时使用

`Login` 是一个组合式认证展示区块，在顶部标题栏提供两个 `SegmentedControl` 切换器，可在同一舞台区域内即时预览四种响应式认证布局（`Compact`、`Centered`、`Split`、`Immersive`）以及 `Sign in` / `Sign up` 两种模式。

- **组件库与设计系统画廊**：在一个交互外壳中集中演示 AwA.Arc 的全部主流认证页面构图。
- **后台模板选择器**：让工作区管理员在配置品牌认证页之前，直接体验不同布局与流程的效果。
- **对比评估登录与注册形态**：在紧凑卡片与居中舞台之间快速切换对比 [Sign in](/arc/sign-in) 与 [Sign up form](/arc/signup-form)。

## 何时不用

- **生产应用的实际登录路由**：生产页面请直接选用具体的认证区块（[Sign in](/arc/sign-in)、[Login centered](/arc/login-centered)、[Login split](/arc/login-split)、[Login immersive](/arc/login-immersive) 或 [Glass split sign in](/arc/glass-split-signin)），避免向终端用户暴露顶部布局切换栏。
- **纯新用户注册页**：请直接使用 [Sign up form](/arc/signup-form)。
- **独立的魔术链接或验证码步骤**：请使用 [Magic link sign-in](/arc/magic-link-sign-in) 或 [OTP input](/arc/otp-input)。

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

<Login Class="max-w-5xl mx-auto" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var showcase = new Login
{
    Class = "w-full max-w-5xl mx-auto",
};
```

### 结构与布局映射

`Login` 基于 `BlockParts.Shell`（`arc-block-login`）构建，包含以下两部分：

1. **顶部工具栏**：展示锁图标、`"Authentication layouts"` 标题与说明，以及两个 `ControlSize.Small` 规格的 `SegmentedControl`（布局切换与模式切换）。
2. **预览舞台（`p-5 bg-surface-muted/20`）**：根据当前的 `(layout, mode)` 状态渲染对应组件：

| 布局 | 模式 | 渲染组件 |
| --- | --- | --- |
| `compact` | `signin` | 居中放置的 `SignIn` 卡片 |
| `compact` | `signup` | 居中放置的 `SignupForm` 卡片 |
| `centered` | `signin` | `LoginCentered` |
| `centered` | `signup` | 居中弱化背景容器内的 `SignupForm` |
| `split` | `signin` / `signup` | `LoginSplit` |
| `immersive` | `signin` / `signup` | `LoginImmersive` |

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 切换布局或模式会触发响应式重建；顶部的 `SegmentedControl` 滑块及子级认证区块遵循全局 `ArcThemeManager.MotionLevel`（**Full**、**Reduced** 或 **Off**）。

## 无障碍与键盘

- **切换控件**：顶部两个 `SegmentedControl` 支持方向键切换选项与 `Tab` 焦点指示环。
- **子区块无障碍传递**：当前激活的认证区块（`SignIn`、`SignupForm`、`LoginCentered`、`LoginSplit`、`LoginImmersive`）各自维护独立的 `BlockAnnouncer` 实时播报区域、标签绑定与校验提示。

## API 参考

`Login` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [Login centered](/arc/login-centered)：居中卡片布局，支持 SSO 按钮、邮箱密码表单与魔术链接切换。
- [Login split](/arc/login-split)：双栏分栏登录布局，搭配产品特性列表与客户证言。
- [Login immersive](/arc/login-immersive)：全幅背景加半透明磨砂卡片的沉浸式登录布局。
- [Sign in](/arc/sign-in)：独立单栏邮箱密码登录卡片，含忘记密码视图。
- [Sign up form](/arc/signup-form)：带密码强度指示条与服务条款勾选的注册表单。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Auth/Login.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
