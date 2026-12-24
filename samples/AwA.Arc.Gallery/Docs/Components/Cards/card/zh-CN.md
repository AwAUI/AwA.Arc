---
title: "卡片"
summary: "模块化 Arc 表面容器，包含 Header、Title、Description、Content 与 Footer 插槽。"
---

<Demo name="Playground" />

## 何时使用

`Card` 为设置项、摘要信息、预览面板与表单分组提供一致的内边距、边框、圆角与可选浮起阴影。

- **仪表板信息分组**：将相关指标、说明与操作收拢在清晰边界内。
- **引导与设置区块**：搭配 `CardHeader`、`CardTitle`、`CardDescription`、`CardContent` 与 `CardFooter` 形成稳定视觉层级。

## 何时不用

- **仅需展示单个核心 KPI 与趋势涨跌徽章**：使用 [Metric card](/arc/metric-card)。
- **空数据引导页**：使用 [Empty state](/arc/empty-state)。
- **点击头部展开/收起正文**：使用 [Expandable card](/arc/expandable-card)。

## 用法

```bash
dotnet add package AwAUI.Arc
```

```xml
@using AwA.Arc

<Card Elevated="true">
    <CardHeader>
        <CardTitle>账单摘要</CardTitle>
        <CardDescription>当前订阅周期的用量与应付金额。</CardDescription>
    </CardHeader>
    <CardContent>本月已调用 12,480 次 API。</CardContent>
    <CardFooter>
        <Button Variant="ButtonVariant.Primary">查看账单</Button>
    </CardFooter>
</Card>
```

## API 参考

Public properties and callbacks on `Card`:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Elevated` | `bool` | `false` | Applies bg-surface-raised and shadow-raised instead of resting chrome. |
| `Interactive` | `bool` | `false` | Enables pointer cursor and hover border/shadow transitions. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Optional click handler; automatically enables interactive styling. |
| `Children` | `NodeList?` | `null` | Modular CardHeader, CardTitle, CardDescription, CardContent, and CardFooter slots. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the card container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## 源码

- `src/AwA.Arc.Primitives/Cards/Card.cs`
- NuGet 包：`AwAUI.Arc`
