---
title: "表情回应 (Reactions)"
summary: "可点击切换高亮状态并伴随计数更新与弹簧冲击动效的回应胶囊栏。"
---

<Demo name="Default" />

## 何时使用

`Reactions` 渲染一组支持自动换行的紧凑回应胶囊，每个胶囊包含表情符号、可选短标签与等宽数字计数器。用户无需撰写完整回复即可一键表态，胶囊会即时切换强调色高亮并增减计数。

- **版本发布说明与变更日志**：在更新摘要下方放置 `"Ship it"`、`"Love"`、`"Fast"` 等回应按钮，让团队成员快速反馈。
- **状态更新与事故通报**：提供 `"Watching"` 或 `"Thanks"` 一键确认，让作者不必等待文字回复就能知道消息已触达。
- **设计评审与代码审查评论**：在评论卡片下方直观呈现点赞或赞同计数，避免讨论串被大量“+1”淹没。
- **只读或已锁定讨论串**：配合 `Disabled="true"` 保留历史回应计数展示，同时禁止继续点击切换。

## 何时不用

- **需要表达文字观点、提问或附带作者回复**：请使用[评论串 (CommentThread)](/arc/comment-thread)或[聊天串 (ChatThread)](/arc/chat-thread)。
- **仅展示不可交互的静态数量或指标滚动数字**：请使用[徽章 (Badge)](/arc/badge)或[动画计数器 (AnimatedCounter)](/arc/animated-counter)。
- **从候选列表中单选某个状态或优先级**：请使用[选择器 (Select)](/arc/select)、[组合框 (Combobox)](/arc/combobox)或[变形选择器 (MorphSelect)](/arc/morph-select)。
- **触控列表行上的归档、置顶或删除动作**：请使用[滑动操作 (SwipeActions)](/arc/swipe-actions)。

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

<Reactions Items="_items" OnToggle="HandleToggle" />

@code {
    readonly ReactionItem[] _items =
    [
        new("fire", "🔥", "已发布", Count: 12, Reacted: true),
        new("heart", "❤️", "喜爱", Count: 8),
        new("rocket", "🚀", "飞快", Count: 5),
        new("eyes", "👀", "关注中", Count: 3),
    ];

    void HandleToggle(ReactionItem updated)
        => Console.WriteLine($"{updated.Id}: reacted={updated.Reacted}, count={updated.Count}");
}
```

### C# 代码用法

```csharp
using AwA.Arc;

var items = new State<IReadOnlyList<ReactionItem>>(
[
    new("fire", "🔥", "已发布", Count: 12, Reacted: true),
    new("heart", "❤️", "喜爱", Count: 8),
    new("rocket", "🚀", "飞快", Count: 5),
]);

new Reactions
{
    Items = items.Value,
    OnToggle = updated =>
    {
        items.Value = items.Value
            .Select(x => x.Id == updated.Id ? updated : x)
            .ToArray();
    },
};
```

## 示例

### 禁用状态

只读或锁定主题下可设置 `Disabled="true"`，以 `45%` 不透明度保留现有计数可见，同时屏蔽所有点击与键盘切换操作。

<Demo name="Disabled" />

## 结构与状态

### 结构组成

1. **分组容器**（`arc-reactions`）：默认设置 `role="group"` 与 `inline-flex flex-wrap items-center gap-1.5`，在窄栏中自动换行排布。
2. **回应胶囊**（`data-slot="arc-reaction-chip"`、`<button type="button">`）：`28 px`（`h-7`）圆角胶囊按钮，内部以 `gap-1.5` 依次排列：
   - 表情字符（`text-[13px] leading-none`）
   - 可选 `Label` 文本（`leading-none`）
   - 等宽数字计数（`tabular-nums leading-none`）
3. **高亮与默认态**：由 `data-reacted="true" | "false"` 控制——已回应胶囊呈现 `border-accent bg-accent-subtle text-foreground` 强调底纹，未回应胶囊呈现 `border-border bg-surface text-secondary` 及悬停提亮。

### 状态与数据同步

- 点击胶囊时，组件会先更新本地即时覆盖状态并触发 `OnToggle(updated)`，传入翻转后的 `ReactionItem`（`Reacted = !currentReacted`，`Count = Math.Max(0, currentCount ± 1)`）。
- 当外部传入新的 `Items` 列表引用（例如服务端返回最新计数）时，内部临时覆盖状态会自动重置为新列表状态。
- 设置 `Disabled="true"` 会为组内全部胶囊应用 `disabled:pointer-events-none disabled:opacity-45`。

### 最佳实践

- 保持每个 `ReactionItem.Id` 在持久化与刷新之间稳定不变，并设置简短清晰的 `Label`（如 `"已发布"`、`"喜爱"`），让 `aria-label` 语义明确。
- 每组建议维持在 `3–6` 个常用回应，避免选项过多导致卡片页脚拥挤。
- 务必在 `OnToggle` 中持久化或回写 `Reacted` 与 `Count`，以免重新加载后用户高亮状态丢失。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 每个胶囊持有一个独立的 `MotionValue`，点击时触发物理速度脉冲弹簧（`SpringSpec.FromPhysical(420, 17)`，脉冲速度 `6.5`，缩放系数 `0.14`），通过合成属性 `SetVisualOverride`（`ScaleX`/`ScaleY`）实现弹跳缩放，动画期间零 VDOM 重建。
- 快速连续点击会叠加脉冲速度（上限限制为 `±24.0`），带来连贯的物理回弹手感。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放物理弹簧脉冲过冲；**Reduced** 简化为颜色渐变；**Off** 立即切换状态。

## 无障碍与键盘

- 根容器默认带有 `role="group"`，每个胶囊为原生 `<button type="button">`，暴露 `aria-pressed="true" | "false"`，并在设置 `Label` 时自动生成 `aria-label="{Label} ({Count})"`。
- 建议通过 `Rest` 为 `Reactions` 设置分组名称（如 `aria-label="2026.10 版本回应"`），并为表情搭配文字 `Label`，避免纯表情对屏幕阅读器造成歧义。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在组内启用的回应胶囊按钮间移动焦点 |
| `Enter` / `Space` | 切换当前聚焦胶囊的回应状态并同步更新 `aria-pressed` 与计数 |

## API 参考

`Reactions` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | 禁用组内全部回应胶囊并将不透明度降至 `45%`。 |
| `Items` | `IReadOnlyList<ReactionItem>?` | `null` | 有序的 `ReactionItem` 描述符列表（`Id`、`Emoji`、`Label`、`Count`、`Reacted`）。 |
| `OnToggle` | `Action<ReactionItem>?` | `null` | 胶囊状态切换后触发，回调参数为更新后的 `ReactionItem` 记录。 |
| `Class` | `string?` | `null` | 合并到分组容器的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根元素的未匹配属性字典。 |

## 配套类型

### `ReactionItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于列表键控与持久化存储的稳定唯一标识。 |
| `Emoji` | `string` | `—` | 显示在胶囊最左侧的表情符号字符。 |
| `Label` | `string?` | `null` | 可选短文本标签，显示在 `Emoji` 旁并用于组合 `aria-label`。 |
| `Count` | `int` | `0` | 当前回应人数计数，以等宽数字渲染。 |
| `Reacted` | `bool` | `false` | 当前用户是否已做出该回应（控制强调色高亮与 `aria-pressed="true"`）。 |

## 相关组件

- [长按确认](/arc/hold-to-confirm)：需持续按住才能触发破坏性操作的进度填充按钮。
- [滑动操作](/arc/swipe-actions)：带前导与尾随上下文操作托盘的协同滑动列表行。
- [卡片堆叠](/arc/card-stack)：带跳过/保留印章、撤销历史与重置动画的卡片堆。
- [评论串](/arc/comment-thread)：需要文字回复与嵌套讨论时使用。
- [徽章](/arc/badge)：静态只读状态或数量标签。

## 源码

- `src/AwA.Arc.Primitives/Gestures/Reactions.cs`
- NuGet 包：`AwAUI.Arc`
