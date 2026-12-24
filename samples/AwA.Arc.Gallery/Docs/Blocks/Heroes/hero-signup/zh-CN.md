---
title: "首屏注册"
summary: "带有大号居中标题与原地校验确认邮箱表单的落地页首屏，铺设安静的点阵背景与头像社会证明行。"
---

<Demo name="Hero signup" />

## 何时使用

当落地页的首屏核心转化目标是收集邮箱地址（如候补名单、内测邀请或抢先体验）时，可以使用 `HeroSignup`。顶部强调色徽章标明阶段，居中主副标题阐明产品价值，下方邮箱输入框与 `"Join waitlist"` 按钮完成校验与原地确认并递增排队人数，底部配合 `AvatarGroup` 头像行与程序化绘制的点阵 `DrawingSurface` 背景。

- **候补名单或抢先体验页**：页面首屏只有一个直接目标——留下工作或个人邮箱。
- **产品正式发布前的预热页**：将简洁的价值主张与社会证明（头像堆叠和等待人数）放在同一屏内。
- **无需重型配图的轻量首屏**：通过零空闲消耗的静态点阵画布营造精致质感与层次。

## 何时不用

- **用户登录或密码注册**：需要密码、验证码或第三方登录时，请使用 [登录（Sign in）](/arc/sign-in) 或 [注册表单（Signup form）](/arc/signup-form)。
- **需要展示往期内容的新闻通讯订阅**：请使用 [邮件订阅（Newsletter signup）](/arc/newsletter-signup)，它提供 3 层期刊堆叠预览与异步提交回调。
- **展示实时仪表盘或分诊界面的首屏**：请使用 [首屏区块（Hero section）](/arc/hero-section) 或 [极光首屏（Aurora hero）](/arc/hero-aurora)。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册一次 Arc 主题令牌与营销区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<HeroSignup Eyebrow="EARLY ACCESS · FALL 2026"
            Headline="Build native-speed apps with web-grade velocity"
            Subheadline="Join engineering leaders getting first access to the AwA.Arc desktop & web component suite." />
```

### 命令式 C# 用法

```csharp
var hero = new HeroSignup
{
    Eyebrow = "PRIVATE BETA · AUTUMN 2026",
    Headline = "Release notes your whole team reads",
    Subheadline = "Get early access to AwA.Arc blocks, charts, and theme tokens.",
    Class = "rounded-surface overflow-hidden",
};
```

## 结构与状态

### 结构组成

1. **点阵背景（`DrawingSurface`）**：以 `22 px` 间距在画布上绘制 `BorderStrong`（45% 不透明度）的 `1.3 px` 圆点矩阵（`pointer-events-none`、`opacity-60`）。
2. **眉标与主副标题**：顶部带状态圆点的强调 `Badge` 显示 `Eyebrow`，随后居中展示 `Headline` 与 `Subheadline`。
3. **候补名单表单与原地确认**：
   - **默认态**：邮箱 `Input`（`Placeholder = "you@company.com"`、`InputType = "email"`）搭配 `"Join waitlist"` 主按钮；输入文字时会自动清除错误提示。
   - **校验失败态**：检查去空格后的字符串是否包含 `@` 及后续带 `.` 的域名；不通过时在输入框下方以 `--arc-danger` 和警告图标显示 `"Please enter a valid work or personal email address."`。
   - **确认态**：将表单原地替换为绿色成功横幅（`"You're on the list! Confirmation sent to {email}"`）与 `"Add another"` 重置按钮。
4. **社会证明行**：以 `ControlSize.Small` 的 `AvatarGroup`（`Max = 4`）搭配格式化人数计数（初始 `"4,280 engineers & designers waiting"`，提交后 `+1`）。
5. **无障碍播报区（`BlockAnnouncer`）**：加入成功时播报 `"Waitlist spot reserved for {email}"`。

### 组合与外壳属性

`HeroSignup` 支持 AwAUI 外壳规范：`Class` 将额外工具类合并至 `BlockParts.Shell`（`arc-block-hero-signup`），`Rest` 透传未匹配属性。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **零开销静态点阵**：背景点阵通过 `DrawingSurface` 一次绘制完成，无空闲帧定时器，静态驻留时不消耗 CPU/GPU 资源。
- **即时原地状态切换**：提交合法邮箱后立即切换为成功确认条并更新候补人数。

## 无障碍与键盘

- **实时区域通知**：`BlockAnnouncer` 在邮箱加入成功时向辅助技术播报 `"Waitlist spot reserved for {email}"`。
- **清晰的输入与错误语义**：输入框设置 `InputType = "email"`，错误信息同时使用危险色文字和 `ArcIcons.CircleAlert` 图标提示。
- **装饰画布穿透**：点阵背景标记为 `pointer-events-none`，不拦截任何鼠标或触控点击。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在邮箱输入框与 `"Join waitlist"` 按钮（确认后为 `"Add another"`）之间移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦的 `"Join waitlist"` 或 `"Add another"` 按钮。 |

## API 参考

`HeroSignup` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Eyebrow` | `string` | `"EARLY ACCESS · FALL 2026"` | 展示在顶部强调徽标中的短语文本。 |
| `Headline` | `string` | `"Build native-speed apps with web-grade velocity"` | 居中展示在表单上方的主标题文案。 |
| `Subheadline` | `string` | `"Join engineering leaders getting first access to the AwA.Arc desktop & web component suite."` | 主标题下方的补充说明文案。 |
| `Class` | `string?` | `null` | 合并到组件外壳的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 相关组件

- [首屏区块（Hero section）](/arc/hero-section)：支持在实时仪表盘、工作流路由与编辑排版三种阶段间切换的 SaaS 首屏。
- [极光首屏（Aurora hero）](/arc/hero-aurora)：带动态极光背景与可交互分诊工单窗口的全幅首屏。
- [邮件订阅（Newsletter signup）](/arc/newsletter-signup)：与 3 层过往期刊堆叠卡片联动的编辑风邮箱订阅区块。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Heroes/HeroSignup.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
