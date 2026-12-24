---
title: "手风琴 (Accordion)"
summary: "支持单项或多项展开的折叠区块列表，配有旋转指示箭头与简洁分隔线。"
---

<Demo name="Default" />

## 何时使用

`Accordion` 是一列带标题的可折叠行，每一行的内容面板都在原位展开。它适合读者通过标题快速扫读、只在关注处展开阅读的内容结构，既控制了页面整体长度，又让读者始终停留在当前上下文中。

- **帮助中心与账单常见问题**：在同一页面回答“之后可以更改套餐吗？”“退款如何计算？”等问题，让用户无需跳转页面即可逐条对比答案。
- **带分组说明的设置页面**：将“数据保留策略”或“单点登录配置”等详细后果与说明收进可折叠标题后，保持页面主控件清晰可见。
- **结账与订单核对**：将“收货地址”“支付方式”和“税务明细”设为折叠行，用户只需展开需要确认或修改的那一项。
- **开发者文档侧边说明**：将“速率限制”“分页规则”与“Webhook 重试”堆叠在接口文档旁，每项内放简短说明与代码片段。

## 何时不用

- **单个独立的带边框摘要卡片**（包含标题、描述和状态徽章）：请使用[可展开卡片](/arc/expandable-card)，它提供带完整表面样式与可点击标题栏的卡片容器。
- **同一组数据的并列切换视图**（例如账号的“概览”“用量”“发票”）：请使用[选项卡 (Tabs)](/arc/tabs)，通过标签栏在互斥面板之间切换。
- **只需“展开/收起”开关的单段长文本**：请使用[可展开文本](/arc/expandable-text)；若需要截断任意富组件内容，请使用[可展开内容](/arc/expandable-content)。
- **必须按固定顺序完成的流程**：请使用[步骤条 (Stepper)](/arc/stepper)来指示分步进度。
- **需要按列对齐、对比或排序的记录行**：请使用[表格 (Table)](/arc/table)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与基础控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<Accordion DefaultValue="free-plan" Collapsible="true" class="w-full max-w-xl">
    <AccordionItem Value="free-plan"
                   Title="免费版包含哪些内容？"
                   Subtitle="项目数量、协作者与版本历史">
        <text>无限项目、3 位协作者，以及 7 天版本历史记录。</text>
    </AccordionItem>
    <AccordionItem Value="change-plans" Title="之后可以更改套餐吗？">
        <text>可以。套餐变更立即生效，差价会按比例计入下一期账单。</text>
    </AccordionItem>
    <AccordionItem Value="refunds" Title="退款如何处理？">
        <text>年付套餐可在购买后 30 天内申请全额退款。</text>
    </AccordionItem>
</Accordion>
```

### C# 代码用法

```csharp
using AwA.Arc;

var openSection = new State<string>("free-plan");

new Accordion
{
    Value = openSection.Value,
    ValueChanged = next => openSection.Value = next,
    Collapsible = true,
    Class = "w-full max-w-xl",
    Children =
    [
        new AccordionItem
        {
            Value = "free-plan",
            Title = "免费版包含哪些内容？",
            Children = [new Text("无限项目、3 位协作者，以及 7 天版本历史记录。")],
        },
        new AccordionItem
        {
            Value = "change-plans",
            Title = "之后可以更改套餐吗？",
            Children = [new Text("可以。套餐变更立即生效，差价会按比例计入下一期账单。")],
        },
    ],
};
```

## 示例

### 多项同时展开

设置 `Multiple="true"`（配合 `DefaultValues` 或受控的 `Values` + `ValuesChanged`），允许用户同时保持多个折叠项处于展开状态，方便并排对比多组信息。

<Demo name="Multiple" />

## 结构与状态

### 结构组成

1. **根容器**（`Accordion`）：设置 `data-orientation="vertical"`，并在列表上下绘制 `border-y border-border` 边界线。
2. **折叠项容器**（`AccordionItem`）：通过 `border-b border-border-subtle` 分隔各行（最后一项省略底边框），并在节点上同步 `data-state="open" | "closed"` 与 `data-disabled="true"`。
3. **标题触发器**（`role="heading"` 包裹原生 `<button type="button">`）：包含主标题 `Title`（`text-sm font-medium text-foreground`）、可选副标题 `Subtitle`（`text-xs text-secondary`）以及右侧 17 px 向下箭头（`arc-chevron`），展开时旋转 180°。
4. **折叠内容面板**（`ArcSpringDisclosure`）：内部渲染 `role="region"` 区域（`pb-4 text-sm leading-relaxed text-secondary`），并通过 `aria-labelledby` 与 `aria-controls` 与触发器关联。

### 受控与非受控状态

- **单项展开模式**（`Multiple == false`）：传入 `Value` + `ValueChanged` 实现受控状态，或传入 `DefaultValue` 由组件自行管理。当 `Collapsible` 为 `true`（默认值）时，再次点击已展开项会将其收起并把值设为 `""`；设为 `false` 时始终保留一项展开。
- **多项展开模式**（`Multiple == true`）：传入 `Values` + `ValuesChanged`（受控）或 `DefaultValues`（非受控），每一项可独立开关。
- **项键值解析**：`AccordionItem` 优先使用 `Value` 作为唯一键，若为空则依次回退到 `Title` 和自动生成的 ID。
- **禁用状态**（`Disabled`）：既可在 `Accordion` 上整组禁用，也可在单个 `AccordionItem` 上单独禁用；禁用后屏蔽点击、降低至 40% 不透明度并禁用指针事件。

### 最佳实践

- 若页面围绕单一主题展开，可将最常见的问题放在首位并用 `DefaultValue` 默认展开；若是较长的 FAQ 目录，建议保持 `DefaultValue=""` 让所有标题一目了然。
- `Title` 应使用清晰的问题句或简洁的名词短语；仅在需要补充上下文区分相似条目时使用 `Subtitle`。
- 避免将必须阅读的法律条款或含校验提示的复杂表单隐藏在折叠面板中；需要即时可见与校验聚焦的表单请直接放在页面上的[表单 (Form)](/arc/form) 中。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 内容面板高度通过 `ArcSpringDisclosure` 配合 `ArcSpring.Smooth` 弹簧平滑展开与收起，17 px 箭头同步通过 `.arc-chevron.rotate-180` 旋转 180°。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放弹簧展开与箭头旋转动效；**Reduced** 回退为无空间位移的短时交叉淡入淡出；**Off** 立即切换终态。

## 无障碍与键盘

- 每个项标题都在 `role="heading"` 内包裹原生 `<button type="button">`，并维护 `aria-expanded`（`"true"` / `"false"`）、`aria-controls` 和 `data-state`。
- 内容区使用 `role="region"` 与 `aria-labelledby` 关联触发器 ID，收起时标记 `aria-hidden="true"` 并附加 `pointer-events-none`，避免隐藏内容被误触。
- 若使用非纯文本内容自定义触发区域，请通过 `Rest` 补充清晰的 `aria-label`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在已启用的折叠项触发按钮及已展开面板内的可交互控件之间移动焦点 |
| `Enter` / `Space` | 展开或收起当前聚焦的 `AccordionItem` |

## API 参考

`Accordion` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Collapsible` | `bool` | `true` | 单项展开模式下是否允许点击已展开项将其全部收起。 |
| `DefaultValue` | `string` | `""` | 非受控单项模式下的初始展开项键值。 |
| `Disabled` | `bool` | `false` | 禁用整个手风琴组并降低触发行对比度。 |
| `Multiple` | `bool` | `false` | 是否允许同时展开多个 `AccordionItem`。 |
| `Value` | `string?` | `null` | 单项模式下的受控当前展开项键值。 |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | 非受控多项模式下的初始展开项键值集合。 |
| `Values` | `IReadOnlyList<string>?` | `null` | 多项模式下的受控展开项键值集合。 |
| `ValueChanged` | `Action<string>?` | `null` | 单项模式下展开项变更时触发，返回新键值（全部收起时为 `""`）。 |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | 多项模式下展开项集合变更时触发，返回更新后的键值列表。 |
| `Children` | `NodeList?` | `null` | 放入手风琴中的 `AccordionItem` 子节点集合。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根元素的未匹配属性字典。 |

`AccordionItem` 公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | 用于匹配 `Accordion.Value` / `Values` 的唯一键（为空时回退至 `Title` 或自动 ID）。 |
| `Title` | `string` | `""` | 显示在可点击触发行上的主标题文本。 |
| `Subtitle` | `string?` | `null` | 可选副标题，显示在 `Title` 下方。 |
| `Disabled` | `bool` | `false` | 单独禁用当前项（即使父级 `Accordion` 未禁用）。 |
| `Children` | `NodeList?` | `null` | 展开时呈现的内容子节点。 |
| `Class` | `string?` | `null` | 合并到当前项容器的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至当前项根元素的未匹配属性字典。 |

## 相关组件

- [可展开卡片](/arc/expandable-card)：点击标题栏即可平滑展开或收起正文的 Arc 卡片容器。
- [可展开文本](/arc/expandable-text)：支持内联“Show more / Show less”切换的长文本预览。
- [可展开内容](/arc/expandable-content)：带底部渐隐遮罩与切换按钮的富内容行数限制容器（`ExpandableClamp`）。
- [选项卡](/arc/tabs)：在同一位置切换多个同级内容视图。
- [滚动区域](/arc/scroll-area)：支持纵向、横向或双向滚动的受限溢出视口。
- [可调整面板](/arc/resizable-panels)：带键盘无障碍抓手的双窗格可拖拽分栏布局。

## 源码

- `src/AwA.Arc.Primitives/Expand/Accordion.cs`
- NuGet 包：`AwAUI.Arc`
