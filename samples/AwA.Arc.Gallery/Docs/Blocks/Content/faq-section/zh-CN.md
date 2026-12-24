---
title: "常见问题区块"
summary: "支持手风琴、主题侧栏与可搜索展开列表三种视图切换，并带有实时匹配计数徽章的常见问题解答区块。"
---

<Demo name="FAQ section" />

## 何时使用

`FaqSection` 将一组 `FaqEntry` 问答条目组织为带有实时搜索框与三种布局切换（`Accordion`、`Topic Rail` 与 `Searchable List`）的自助解答区块。访客可以逐条展开答案、按主题胶囊与条目计数分类浏览，或在输入关键词时同步检索问题、答案与主题并即时查看匹配条数。

- **定价与产品官网**：在用户联系销售之前集中解答授权模式、部署方式与计费周期问题。
- **按主题归类的帮助入口**：使用 `TopicRail` 模式按 `Licensing`、`Architecture`、`Motion`、`Support` 等主题分栏筛选。
- **偏向快速扫读的长问答列表**：切换为 `SearchableList` 双栏卡片模式，随着输入直接查看展开后的完整答案。

## 何时不用

- **非问答形态的通用折叠面板**：请直接使用 [Accordion](/arc/accordion)。
- **需要富文本、代码块与多级目录的完整帮助中心**：请使用 [Knowledge base](/arc/knowledge-base)。
- **访客未能找到答案需要人工沟通时**：请在下方衔接 [Contact section](/arc/contact-section)。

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

<FaqSection Heading="Questions about billing"
            Subheading="Plans, invoices, team seats, and cancellation terms." />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var faq = new FaqSection
{
    Heading = "Platform FAQ",
    Subheading = "Answers about NativeAOT builds, theming, and enterprise support.",
    Items =
    [
        new("q1", "Billing", "Can I switch between monthly and annual billing?", "Yes. Upgrades and billing-cadence changes prorate automatically on your next invoice."),
        new("q2", "Billing", "Do you offer academic or open-source discounts?", "Verified open-source maintainers and university labs receive 50% off team plans."),
        new("q3", "Security", "Where is workspace data stored?", "All tenant data is encrypted at rest in your chosen US or EU region."),
    ],
};
```

### 结构与布局模式

1. **顶部标题栏**：显示 `ArcIcons.CircleHelp` 图标、`Heading`、`Subheading`，以及三个布局模式切换胶囊（`Accordion`、`Topic Rail`、`Searchable List`）。
2. **搜索与匹配计数栏**：包含 `SearchField`（`"Search questions or topics..."`）以及实时统计徽章 `"{count} matching"`（输入搜索词后自动切换为 `BadgeVariant.Accent` 高亮）。
3. **三种展示模式（`FaqLayoutMode`）**：
   - **`Accordion`**：单栏可折叠 `Accordion`（`Collapsible = true`），默认展开 `"q1"`，每行显示问题标题与 `Topic` 副标题。
   - **`TopicRail`**：在手风琴旁增加带各主题条数计数的主题侧栏胶囊；输入搜索词时自动跨全部主题匹配。
   - **`SearchableList`**：在响应式 `grid-cols-1 md:grid-cols-2` 双栏网格中直接展开显示所有匹配的问题与答案卡片，并附带描边主题徽章。
4. **空状态提示**：无任何条目匹配时显示虚线框提示 `"No FAQ entries matched \"{query}\"."`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## 动效

- 手风琴展开收起、布局胶囊切换与 `SearchField` 交互均继承 `Accordion`、`SearchField` 与 `Badge` 对 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）的响应。
- 在 **Reduced** 模式下过渡退化为短时淡入淡出且无位移变化；在 **Off** 模式下所有状态立即切换。

## 无障碍与键盘

- **可聚焦搜索框与实时计数**：`SearchField` 提供完整键盘可达的搜索与清空操作，右侧 `Badge` 随每次按键即时更新匹配条数。
- **语义化折叠控件**：在 `Accordion` 与 `TopicRail` 模式下，每个问题项通过 `AccordionItem` 暴露标准的按钮与展开状态语义。
- **键盘导航**：`Tab` / `Shift+Tab` 可依次遍历标题栏布局胶囊、`SearchField`、主题侧栏胶囊及手风琴问题行；按 `Enter` 或 `Space` 切换布局、选中主题或展开/收起答案。

## API 参考

`FaqSection` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Frequently asked questions"` | 显示在区块顶部标题栏的主标题。 |
| `Subheading` | `string` | `"Everything you need to know about licensing, NativeAOT, theming, and support."` | 显示在主标题下方的副标题说明。 |
| `Items` | `IReadOnlyList<FaqEntry>?` | `null` | 问答条目集合；为 `null` 或空时展示内置 6 条示例问题。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `FaqLayoutMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Accordion` | `0` | 单栏手风琴模式，点击问题可逐条展开或收起答案。 |
| `TopicRail` | `1` | 主题侧栏模式，在手风琴旁展示带条目计数的主题导航胶囊。 |
| `SearchableList` | `2` | 双栏卡片列表模式，直接展开显示问题与答案以便快速浏览搜索结果。 |

### `FaqEntry`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 唯一标识符，作为 `AccordionItem.Value` 用于保持展开状态。 |
| `Topic` | `string` | `—` | 主题分类标签，用于徽章、手风琴副标题及 `TopicRail` 分组过滤。 |
| `Question` | `string` | `—` | 问题标题，展示在所有视图中并参与搜索匹配。 |
| `Answer` | `string` | `—` | 纯文本回答内容，参与搜索匹配并在展开或列表视图中显示。 |

## 相关组件

- [Accordion](/arc/accordion)：用于非问答类折叠内容的基础手风琴组件。
- [Search field](/arc/search-field)：区块内复用的独立搜索输入框。
- [Knowledge base](/arc/knowledge-base)：当答案需要长篇结构化指南时的多文章帮助中心。
- [Contact section](/arc/contact-section)：为未能自助解答的访客提供联系表单与支持渠道。
- [Changelog feed](/arc/changelog-feed)：支持搜索与按月筛选的产品更新日志。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/FaqSection.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
