---
title: "联系区块"
summary: "带字段校验并可切换为提交确认页的联系表单，右侧搭配支持渠道卡片与带实时当地时间的全球办公室卡片。"
---

<Demo name="Contact section" />

## 何时使用

`ContactSection` 采用双栏布局，将左侧带即时校验的联系表单与右侧直接联系渠道及实时当地时间办公室卡片结合在一起。访客填写姓名、工作邮箱、咨询主题与留言（支持实时字数统计）并提交后，表单区会切换为包含访客姓名与邮箱的确认视图；右侧各办公室卡片则根据 `UtcOffsetHours` 自动换算 `HH:mm` 当地时间并标注 `"Open"` 或 `"Offline"` 状态。

- **产品官网“联系我们”与销售咨询页**：同时提供表单入口、响应 SLA 说明与全球工作室信息。
- **企业级支持门户**：让客户在提交工单、发送邮件（`support@arc.dev`）或加入社区 Discord 之间自由选择。
- **跨时区团队或代理商主页**：向访客直观呈现不同地区办公室的办公时间与当前营业状态。

## 何时不用

- **只需要收集邮箱用于订阅简报**：请使用 [Newsletter signup](/arc/newsletter-signup)。
- **需要分多个步骤填写的长表单或准入问卷**：请使用 [Multi-step form](/arc/multi-step-form)。
- **常见问题可在页面上自助解决**：建议先展示 [FAQ section](/arc/faq-section)，再引导未解决的用户进入联系表单。
- **需要以点阵世界地图和晨昏线展示全球团队分布**：请使用 [Offices map](/arc/offices-map)。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册 Arc 主题令牌与营销区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<ContactSection Heading="Talk with the Arc team"
                Subheading="Average reply under two business hours for enterprise and support inquiries." />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var contact = new ContactSection
{
    Heading = "Get in touch",
    Subheading = "Our solutions engineering team replies within one business day.",
    Offices =
    [
        new("San Francisco", "548 Market St, Suite 41200", -7, "Mon–Fri · 9am–6pm PT"),
        new("London", "14 Finsbury Square, EC2A 1BR", 1, "Mon–Fri · 9am–6pm BST"),
        new("Tokyo", "Shibuya Scramble Square 24F", 9, "Mon–Fri · 10am–7pm JST"),
    ],
};
```

### 结构与校验规则

1. **顶部标题栏**：左侧呈现邮件图标与 `Heading`、`Subheading` 文案。
2. **左栏——带校验的联系表单**：
   - **Your name（`Input`）**：去除首尾空白后至少 2 个字符，否则提示 `"Please enter your name."`。
   - **Work email（`Input`，`InputType = "email"`）**：必须包含 `@` 且域名部分包含 `.`，否则提示 `"Please enter a valid work email address."`。
   - **Topic（`Select`）**：内置四个路由主题（`Enterprise & licensing`、`Technical support`、`Partnerships & agencies`、`Security & compliance`）。
   - **How can we help?（`Textarea`）**：4 行高度、`MaxLength = 600` 并开启 `ShowCount = true`，至少需要 10 个字符。
   - **提交确认态**：校验通过后切换为绿色对勾与 `"Message received"` 确认卡片，展示联系人姓名与邮箱，并提供 `"Send another message"` 重置按钮。
3. **右栏——支持渠道与全球工作室**：
   - 上方双列展示 `Email support`（`support@arc.dev` · `2h avg SLA`）与 `Live Discord`（`discord.gg/arc-ui` · `14k builders`）渠道卡片。
   - 下方根据 `DateTime.UtcNow.AddHours(office.UtcOffsetHours)` 计算每个 `ContactOffice` 的当地 `HH:mm` 时间（`tabular-nums`）与营业徽章（当地时间 `9` 点至 `18` 点之间显示 `"Open"`，其余显示 `"Offline"`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-raised`

## 动效

- 表单控件（`Input`、`Select`、`Textarea`、`Button`）与状态徽章均继承 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）的焦点环、悬停和按压过渡效果。
- 提交成功后切换为 `"Message received"` 确认卡片由响应式重建驱动，无多余布局跳动。

## 无障碍与键盘

- **实时状态播报**：成功提交后会更新 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`），播报 `"Contact form submitted for {name}"`。
- **行内错误提示**：校验失败时在提交按钮上方展示带 `ArcIcons.CircleAlert` 图标的 `danger` 提示条，并在用户继续编辑字段时自动清除错误。
- **明确的营业状态文本**：办公室卡片不仅通过圆点颜色，还通过 `"Open"` / `"Offline"` 文本徽章与营业时间文字表达状态。
- **键盘导航**：`Tab` / `Shift+Tab` 依次流经 `Your name`、`Work email`、`Topic`（`Select`）、`How can we help?`（`Textarea`）以及 `"Send message"`（或提交后的 `"Send another message"`）按钮。

## API 参考

`ContactSection` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Talk with the Arc team"` | 显示在区块顶部标题栏的主标题。 |
| `Subheading` | `string` | `"Average reply under two business hours for enterprise and support inquiries."` | 显示在主标题下方的副标题说明。 |
| `Offices` | `IReadOnlyList<ContactOffice>?` | `null` | 右栏展示的工作室列表；为 `null` 或空时展示旧金山、伦敦与东京三个默认办公室。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `ContactOffice`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `City` | `string` | `—` | 办公室卡片标题显示的城市名称。 |
| `Address` | `string` | `—` | 城市下方展示的街道地址（窄屏自动截断省略）。 |
| `UtcOffsetHours` | `int` | `—` | 用于换算当地 `HH:mm` 时钟和营业状态（`09:00–18:00`）的 UTC 小时偏移量。 |
| `Hours` | `string` | `—` | 面向访客展示的工作时间说明（如 `"Mon–Fri · 9am–6pm PT"`）。 |

## 相关组件

- [Offices map](/arc/offices-map)：带天文日光晨昏线与可点击城市信标的点阵世界地图。
- [FAQ section](/arc/faq-section)：提供手风琴、主题导航与实时搜索的常见问题解答区块。
- [Newsletter signup](/arc/newsletter-signup)：仅需收集订阅邮箱时的轻量订阅卡片。
- [Multi-step form](/arc/multi-step-form)：适合多步骤向导或复杂收集流程的分步表单。
- [Team showcase](/arc/team-showcase)：带部门筛选和可展开简介的团队介绍网格。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/ContactSection.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
