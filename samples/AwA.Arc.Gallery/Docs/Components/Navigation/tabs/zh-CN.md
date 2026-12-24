---
title: "标签页"
summary: "支持 Pill 与 Line 两种风格的可组合标签页容器，具备滑动激活指示器、方向感知面板切换及 ForceMount 状态保留。"
---

<Demo name="Default" />

## 何时使用

`Tabs` 将同一对象的页面或卡片拆分为多个并列视图（例如客户详情中的概览、动态与设置）。标签栏固定在面板上方，用户每次查看其中一个视图，同时保留整个页面的上下文信息。

- **CRM 与客户详情页**：在持久显示的账户抬头下方划分概览、订单、发票与备注面板，切换视图时不丢失当前对象上下文。
- **工作区与项目设置**：组织通用、成员、账单等互为并列的设置页面，而非按顺序执行的步骤。
- **按状态筛选同一数据源**：在同一张发票或任务列表上方提供“全部”“未结”“逾期”“已付”标签切换。
- **需要声明式插槽或保留隐藏状态**：通过组合 `<TabsList>`、`<TabsTrigger>` 与 `<TabsContent>` 灵活定制内部节点，或使用 `ForceMount` 保留非激活面板中的输入状态。

## 何时不用

- **无独立内容面板的紧凑选项切换**（如按日/周/月切换）：请使用[分段控制器](/arc/segmented-control)。
- **由单个集合数据驱动且内置方向键导航**：若希望直接传入 `FluidTabItem` 列表并获得图标、徽标与 `BlurSwap` 面板，请使用[流式标签页](/arc/fluid-tab-control)。
- **适合同屏顺序阅读或同时展开多个的折叠段落**：请使用[手风琴](/arc/accordion)。
- **对单组集合进行分页浏览**：请使用[分页](/arc/pagination)。
- **必须按顺序完成的向导步骤**：请使用[步骤条](/arc/stepper)。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册一次 Arc 主题令牌与控件：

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

<Tabs DefaultValue="overview" Variant="@TabsVariant.Pill" class="w-full max-w-lg">
    <TabsList>
        <TabsTrigger Value="overview" Icon="@ArcIcons.LayoutGrid">Overview</TabsTrigger>
        <TabsTrigger Value="activity" Icon="@ArcIcons.Activity">Activity</TabsTrigger>
        <TabsTrigger Value="settings" Icon="@ArcIcons.Settings">Settings</TabsTrigger>
        <TabsTrigger Value="archived" Disabled="true">Archived</TabsTrigger>
    </TabsList>
    <TabsContent Value="overview">
        <text>Revenue is up 12% this quarter. Three new regions went live and churn held steady.</text>
    </TabsContent>
    <TabsContent Value="activity">
        <text>Maya merged "Billing v2" · 2h ago</text>
    </TabsContent>
    <TabsContent Value="settings">
        <Switch Label="Email digests" DefaultChecked="true" />
    </TabsContent>
</Tabs>
```

### 编程式 C# 用法

```csharp
using AwA.Arc;
using AwAUI.UI;

var tabs = new Tabs
{
    DefaultValue = "overview",
    Variant = TabsVariant.Pill,
    Children =
    [
        new TabsList
        {
            Children =
            [
                new TabsTrigger { Value = "overview", Icon = ArcIcons.LayoutGrid, Children = ["Overview"] },
                new TabsTrigger { Value = "activity", Icon = ArcIcons.Activity, Children = ["Activity"] },
                new TabsTrigger { Value = "settings", Icon = ArcIcons.Settings, Children = ["Settings"] },
                new TabsTrigger { Value = "archived", Disabled = true, Children = ["Archived"] },
            ],
        },
        new TabsContent { Value = "overview", Children = [new Text("Revenue is up 12% this quarter.")] },
        new TabsContent { Value = "activity", Children = [new Text("Maya merged Billing v2 · 2h ago")] },
        new TabsContent { Value = "settings", Children = [new Switch { Label = "Email digests", DefaultChecked = true }] },
    ],
};
```

### 结构剖析

1. **`Tabs`**（`data-slot="arc-tabs"`）：根容器，统一管理受控/非受控状态（`Value` / `DefaultValue` / `ValueChanged`）、触发器注册顺序及切换方向（`prev` / `next`），并通过 `Tabs.Scope` 向后代共享上下文。
2. **`TabsList`**（`data-slot="arc-tabs-list"`，`role="tablist"`，`aria-orientation="horizontal"`）：横向触发器容器，内置滑动指示器（`data-slot="arc-tabs-indicator"`，`aria-hidden="true"`），通过 `ArcLayoutWatch` 与 `SetStyleOverrides` 实时定位。
3. **`TabsTrigger`**（`data-slot="arc-tabs-trigger"`，`role="tab"`）：触发按钮，支持可选 `16px` 前置 `Icon` 与标签文本，自动绑定 `aria-selected`、`aria-controls` 与 `data-state="active"|"inactive"`。
4. **`TabsContent`**（`data-slot="arc-tabs-content"`，`role="tabpanel"`）：按 `Value` 匹配激活的内容面板，通过 `aria-labelledby` 关联对应触发器，激活时设置 `TabIndex = 0`。

### 受控状态与 `ForceMount`

- **受控 / 非受控**：由外部视图模型或路由管理当前标签时传入 `Value` 与 `ValueChanged`；由组件自行维护时设置 `DefaultValue`。
- **保留非激活面板状态**：在 `TabsContent` 上设置 `ForceMount="true"`，切走标签时仅通过 `display: none` 与 `aria-hidden="true"` 隐藏面板而不卸载子节点，适合保留复杂表单输入或内部滚动位置。

## 示例

### 线条变体

使用 `TabsVariant.Line` 渲染带底边框的极简标签条，配合底部前景色滑动指示条，适合页面级区块切换。

<Demo name="Line Variant" />

```xml
@using AwA.Arc

<Tabs DefaultValue="tokens" Variant="@TabsVariant.Line" class="w-full max-w-lg">
    <TabsList>
        <TabsTrigger Value="tokens">Tokens</TabsTrigger>
        <TabsTrigger Value="motion">Motion</TabsTrigger>
        <TabsTrigger Value="legacy" Disabled="true">Deprecated</TabsTrigger>
    </TabsList>
    <TabsContent Value="tokens">
        <text>Semantic OKLCH ramps adapt automatically between light and dark appearances.</text>
    </TabsContent>
    <TabsContent Value="motion">
        <text>Physical spring presets respect ArcMotionLevel (Full, Reduced, Off).</text>
    </TabsContent>
</Tabs>
```

## 动效

- **指示器滑动**：`TabsList` 借助 `ArcLayoutWatch` 测量激活 `TabsTrigger` 的位置与宽度，并通过 `SetStyleOverrides` 直接更新 `translateX` 与 `width`，无需重建触发器节点。
- **方向感知面板过渡**：`Tabs` 根据触发器注册顺序计算切换方向（`data-direction="next"` 或 `"prev"`），为新激活面板应用 `animate-arc-tab-next` / `animate-arc-tab-prev`。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放滑动与面板方向动效，**Reduced** 减弱空间位移动效，**Off** 立即完成切换。

## 无障碍与键盘

- **ARIA 双向关联**：`Tabs` 为每组触发器与面板生成稳定的唯一 ID，自动连接 `aria-controls` 与 `aria-labelledby`；`TabsList` 声明 `role="tablist"` 与 `aria-orientation="horizontal"`。
- **激活与隐藏面板语义**：激活的 `TabsContent` 设置 `TabIndex = 0` 以便键盘直接进入内容区；开启 `ForceMount="true"` 的非激活面板带有 `aria-hidden="true"` 与 `display: none`。
- **纯图标触发器**：当 `TabsTrigger` 仅包含图标而无可见文本时，请通过 `Rest` 提供清晰的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在启用的 `TabsTrigger` 按钮与激活的 `TabsContent` 面板（`TabIndex = 0`）之间移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦的可用 `TabsTrigger` 并显示匹配的 `TabsContent`。 |

## API 参考

`Tabs` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string?` | `null` | 受控模式下的当前激活标签值，需与 `TabsTrigger.Value` 匹配。 |
| `DefaultValue` | `string?` | `null` | 非受控模式下的初始激活标签值。 |
| `ValueChanged` | `Action<string>?` | `null` | 激活标签切换时触发的回调，传入新的 `Value`。 |
| `Variant` | `TabsVariant` | `TabsVariant.Pill` | 标签条视觉变体（`Pill` 分段胶囊或 `Line` 底边线）。 |
| `Children` | `NodeList?` | `null` | 容器内的 `TabsList` 与 `TabsContent` 子节点。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

## 配套类型

### `TabsVariant`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Pill` | `0` | 带表面抬升感滑动胶囊指示器的分段胶囊容器。 |
| `Line` | `1` | 带底边框与 `2px` 滑动下划线指示器的极简标签条。 |

### `TabsList`（component）

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | 水平排列的 `TabsTrigger` 按钮集合。 |
| `Class` | `string?` | `null` | 合并到 `tablist` 元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到 `tablist` 元素的未匹配属性（如 `aria-label`）。 |

### `TabsTrigger`（component）

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | 将该触发器关联到对应 `TabsContent` 的唯一值。 |
| `Disabled` | `bool` | `false` | 禁用点击激活并应用 `opacity-40` 禁用样式。 |
| `Icon` | `SvgDocument?` | `null` | 渲染在标签文字左侧的可选 `16px` 图标。 |
| `Children` | `NodeList?` | `null` | 触发器标签文本或自定义行内内容。 |
| `Class` | `string?` | `null` | 合并到触发器按钮上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到触发器按钮上的未匹配属性。 |

### `TabsContent`（component）

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | 与触发该面板显示的 `TabsTrigger.Value` 匹配的值。 |
| `ForceMount` | `bool` | `false` | 为 `true` 时在非激活状态下保留节点挂载，并通过 `display: none` 与 `aria-hidden="true"` 隐藏。 |
| `Children` | `NodeList?` | `null` | 标签面板内部渲染的内容。 |
| `Class` | `string?` | `null` | 合并到面板容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到面板元素上的未匹配属性。 |

## 相关组件

- [流式标签页](/arc/fluid-tab-control)：数据驱动的胶囊/下划线标签条，内置 `BlurSwap` 面板切换与方向键导航。
- [分段控制器](/arc/segmented-control)：不带内容面板的紧凑型行内选项切换器。
- [面包屑](/arc/breadcrumb)：展示层级路径与上级返回入口的导航组件。
- [分页](/arc/pagination)：支持省略号折叠与上下页导航的页码选择器。
- [手风琴](/arc/accordion)：垂直堆叠的可折叠内容段落。

## 源码

- `src/AwA.Arc.Primitives/Navigation/Tabs.cs`
- NuGet 包：`AwAUI.Arc`
