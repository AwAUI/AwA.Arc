---
title: "选项卡"
summary: "Pill 与 Line 两种样式的选项卡组件，协调激活触发器与对应面板内容。"
---

<Demo name="Playground" />

## 何时使用

`Tabs` 将同一实体或页面的相关信息划分为多个平行分组，方便用户在原地快速切换视图。

- **详情页分区**：例如在项目详情页切换“概览 / 成员 / 设置 / 活动日志”。
- **图表或代码视图切换**：在“预览 / 代码”或“日 / 周 / 月”之间切换内容面板。

## 何时不用

- **需要跨页面路由跳转的主导航**：使用侧边栏或顶部导航栏。
- **仅切换一个小控件的状态值而不切换大面板**：使用 [Segmented control](/arc/segmented-control)。
- **需要更流畅的 BlurSwap 面板过渡动效**：使用 [Fluid tab control](/arc/fluid-tab-control)。

## 用法

```bash
dotnet add package AwAUI.Arc
```

```xml
@using AwA.Arc

<Tabs Value="@_tab.Value" ValueChanged="@(v => _tab.Value = v)">
    <TabsList>
        <TabsTrigger Value="overview">概览</TabsTrigger>
        <TabsTrigger Value="activity">动态</TabsTrigger>
    </TabsList>
    <TabsContent Value="overview">概览内容</TabsContent>
    <TabsContent Value="activity">动态内容</TabsContent>
</Tabs>
```

## API 参考

Public properties and callbacks on `Tabs`:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultValue` | `string?` | `null` | Initial value used before the host application or user changes it. |
| `Value` | `string?` | `null` | Current value controlled by the component. |
| `Variant` | `TabsVariant` | `TabsVariant.Pill` | Visual style of the tab strip (Pill or Line). |
| `ValueChanged` | `Action<string>?` | `null` | Callback fired whenever the active tab changes. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## 配套类型

### `TabsVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Pill` | `0` | Segmented pill container with elevated active trigger. |
| `Line` | `1` | Minimal bottom-bordered tab strip with accent underline. |

## 源码

- `src/AwA.Arc.Primitives/Navigation/Tabs.cs`
- NuGet 包：`AwAUI.Arc`
