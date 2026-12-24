---
title: "头像组"
summary: "带表面描边与自动 +N 溢出计数徽标的紧凑重叠头像堆叠。"
---

<Demo name="Team" />

## 何时使用

`AvatarGroup` 以紧凑的重叠排布展示一组人员头像（例如共享文档编辑者、代码评审人或项目负责人），并将可见头像数量限制在 `Max` 以内，超出的成员自动折叠为 `+N` 计数徽标，从而在团队有 4 人或 40 人时保持一致的界面占位。

- **文档与项目卡片头部**：在有限宽度内展示核心协作者，直观传达协作规模。
- **表格中的多经办人列**：结合 `Size="@ControlSize.Small"` 与 `Max="3"`，在窄列内清晰呈现多人归属。
- **带独立状态点的自定义头像列表**：当成员需要各自展示在线状态或显式首字母时，可通过 `Children` 传入 `<Avatar ... />` 子节点，同时继续享受统一的描边环与 `+N` 折叠能力。

## 何时不用

- **仅展示单个人物**：请直接使用 [头像](/arc/avatar)。
- **需要展示实时查看者活动环、悬停姓名胶囊与可点击展开 "+N" 成员列表**：请使用 [在线成员堆叠](/arc/presence-stack)。
- **需要完整对比姓名、角色或提供单人操作按钮**：请使用 [表格](/arc/table) 或 [团队成员](/arc/team-members)。
- **从通讯录搜索并勾选多名成员**：请使用 [多选框](/arc/multi-select)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

传入 `(string Name, string? Src)` 元组集合 `Items`，或直接在内部提供 `Avatar` 子节点：

```xml
@using AwA.Arc

<AvatarGroup Max="4" Size="@ControlSize.Medium" Items="@team" />

@code {
    IReadOnlyList<(string Name, string? Src)> team =>
    [
        ("Maya Lin", null),
        ("Devon Park", null),
        ("Nora Sato", null),
        ("Liam Brooks", null),
        ("Elena Vance", null),
        ("Theo Grant", null),
    ];
}
```

### 编程式 C# 用法

```csharp
using AwA.Arc;

var group = new AvatarGroup
{
    Max = 4,
    Size = ControlSize.Medium,
    Items =
    [
        ("Maya Lin", null),
        ("Devon Park", null),
        ("Nora Sato", null),
        ("Liam Brooks", null),
        ("Elena Vance", null),
        ("Theo Grant", null),
    ],
};
```

## 示例

### 尺寸与人数上限

重叠负边距（`-space-x-2` / `-space-x-2.5` / `-space-x-3`）、头像直径及 `+N` 溢出徽标尺寸会随 `ControlSize.Small`、`ControlSize.Medium` 与 `ControlSize.Large` 自动适配。

<Demo name="Sizes & Limits" />

## 结构与状态

1. **分组容器**（`data-slot="arc-avatar-group"`，`role="group"`）：采用 `inline-flex items-center` 布局并按 `Size` 应用对应负水平间距。
2. **头像槽位**（`data-slot="arc-avatar-item"`）：为每个可见 `Avatar`（或子节点）包裹 `ring-2 ring-surface` 描边环，使重叠边缘清晰可辨。
3. **溢出计数徽标**（`data-slot="arc-avatar-overflow"`）：当成员总数大于 `Max`（且 `Max > 0`）时渲染，以等宽数字 `tabular-nums` 显示 `+{overflow}`，并附带 `aria-label="{overflow} more"`。

### 变体与尺寸

| 尺寸 | 重叠间距 | 头像 / 溢出徽标直径 | 溢出文字字号 |
| --- | --- | --- | --- |
| `ControlSize.Small` | `-space-x-2` | 32 px（`size-8`） | `text-xs` |
| `ControlSize.Medium` | `-space-x-2.5` | 40 px（`size-10`） | `text-xs` |
| `ControlSize.Large` | `-space-x-3` | 48 px（`size-12`） | `text-sm` |

### 组合与外壳属性

`AvatarGroup` 优先使用非空的 `Items` 生成头像，否则使用 `Children`（`NodeList`），并通过 `Class` 向根容器合并自定义 Tailwind 类名。

### 设计令牌

本组件及其渲染的 `Avatar` 子节点引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 无障碍与键盘

- 根节点标注 `role="group"`，每个可见 `Avatar` 保留自身的 `role="img"` 与 `aria-label`，溢出徽标标注 `aria-label="{N} more"`。
- `AvatarGroup` 为不可聚焦的展示容器；若用户需要针对单个成员执行键盘操作，请在旁边提供列表或操作按钮。

## 响应式与性能说明

- **受控的 DOM 节点数量**：无论团队总人数多少，仅会实例化 `Math.Min(Max, count)` 个头像节点和最多一个 `+N` 徽标；将 `Max` 设为 `0` 时将展示全部成员且不显示溢出徽标。

## API 参考

`AvatarGroup` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Max` | `int` | `4` | 折叠为 `+N` 徽标前最多显示的头像数量（设为 `0` 表示不截断）。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 同时应用于由 `Items` 生成的头像与溢出计数徽标的尺寸。 |
| `Items` | `IReadOnlyList<ValueTuple<string, string?>>?` | `null` | 便捷的 `(Name, Src)` 元组列表，自动渲染为带描边环的 `Avatar` 节点。 |
| `Children` | `NodeList?` | `null` | 未传入 `Items` 时使用的自定义 `Avatar` 子节点列表。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加 Tailwind 类名。 |

## 配套类型

### `ControlSize`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑型 32 px 头像与溢出徽标，重叠间距为 `-space-x-2`。 |
| `Medium` | `1` | 标准 40 px 头像与溢出徽标，重叠间距为 `-space-x-2.5`（默认）。 |
| `Large` | `2` | 醒目型 48 px 头像与溢出徽标，重叠间距为 `-space-x-3`。 |

## 相关组件

- [头像](/arc/avatar)：带确定性 OKLCH 色彩映射、首字母回退与状态圆点的圆形身份标识。
- [在线成员堆叠](/arc/presence-stack)：带活动状态光环、悬停浮标与可展开 `+N` 成员列表的实时协作头像组。
- [用户菜单](/arc/user-menu)：用于当前登录用户的交互式账号菜单触发器。
- [徽标](/arc/badge)：支持 7 种语义变体与可选状态圆点的紧凑药丸标签。
- [状态点](/arc/status-dot)：带区分度几何形状与同步脉冲动画的独立状态标记。

## 源码

- `src/AwA.Arc.Primitives/Avatars/AvatarGroup.cs`
- NuGet 包：`AwAUI.Arc`
