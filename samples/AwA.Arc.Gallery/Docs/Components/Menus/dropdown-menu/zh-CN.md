---
title: "下拉菜单"
summary: "带图标、快捷键提示、分隔线与危险操作着色的浮起 Arc 菜单表面。"
---

<Demo name="Actions" />

## 何时使用

下拉菜单将一小组命令收纳在带有明确标签的可见按钮之后。与上下文菜单不同，下拉菜单的触发器直接位于工具栏、页头或列表行中，用户无需猜测手势即可发现可用操作；选中某一项后执行回调并关闭浮层。

- **数据表格中的行级溢出操作**：将重命名、复制、归档和删除收进每行末尾的菜单按钮，使表格保持清爽。
- **管理页头的次要命令**：将导出、分享和打印集中在主操作按钮旁边的单个菜单中。
- **工具栏边界的视图与导出菜单**：配合 `Side` 与 `Align` 锚定在工具栏边缘，避免菜单超出窗口边界。
- **分享与协作菜单**：通过前置图标、禁用项与快捷键提示清晰组织复制链接、邮件邀请与嵌入代码等命令。

## 何时不用

- **一个默认主操作搭配少量备选项**：请使用 [拆分按钮](/arc/split-button)，让主操作一键直达，次要命令留在下拉菜单中。
- **无需可见按钮、在指针位置右键弹出的命令**：请使用 [上下文菜单](/arc/context-menu)。
- **头像背后的账户资料、状态与退出登录入口**：请使用 [用户菜单](/arc/user-menu)。
- **需要携带数值与校验状态的表单选择**：请使用 [选择器](/arc/select) 或 [组合框](/arc/combobox)。
- **始终可见且并排对比的互斥选项**：请使用 [分段控制器](/arc/segmented-control) 或 [按钮组](/arc/button-group)。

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

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <DropdownMenu Trigger="@actionsTrigger" Items="@actionsItems" />
    <DropdownMenu Trigger="@shareTrigger" Items="@shareItems" />
</div>

@code {
    Node actionsTrigger => new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["操作"],
    };

    IReadOnlyList<ArcMenuItem> actionsItems =>
    [
        new ArcMenuItem("rename", "重命名", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        new ArcMenuItem("dup", "复制", "⌘D", ArcIcons.Copy, OnClick: Duplicate),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "删除", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ];

    Node shareTrigger => new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["分享"],
    };

    IReadOnlyList<ArcMenuItem> shareItems =>
    [
        new ArcMenuItem("link", "复制链接", "⇧⌘C", ArcIcons.Link, OnClick: CopyLink),
        new ArcMenuItem("pdf", "导出 PDF", Icon: ArcIcons.Download, IsEnabled: false),
    ];
}
```

### C# 组合用法

```csharp
new DropdownMenu
{
    Side = Side.Bottom,
    Align = PopperAlign.Start,
    SideOffset = 6f,
    Trigger = new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = [new Text("操作")],
    },
    Items =
    [
        new ArcMenuItem("rename", "重命名", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        new ArcMenuItem("dup", "复制", "⌘D", ArcIcons.Copy, OnClick: Duplicate),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "删除", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ],
};
```

## 示例

### 位置与对齐

配置 `Side`（`Top`、`Bottom`、`Left`、`Right`）和 `Align`（`Start`、`Center`、`End`），使菜单在工具栏边缘或底部栏附近稳妥展开；当可用视口空间不足时，浮层会自动翻转到对侧。

<Demo name="Placement & Alignment" />

```xml
@using AwA.Arc

<DropdownMenu Side="@Side.Top"
              Align="@PopperAlign.End"
              SideOffset="8f"
              Trigger="@moreTrigger"
              Items="@moreItems" />

@code {
    Node moreTrigger => new Button { Variant = ButtonVariant.Ghost, Children = ["更多"] };
    IReadOnlyList<ArcMenuItem> moreItems =>
    [
        new ArcMenuItem("inspect", "检查令牌", Icon: ArcIcons.Code),
        new ArcMenuItem("export", "导出 JSON", Icon: ArcIcons.Download),
    ];
}
```

## 结构与状态

1. **触发器**（`Trigger`）：任意 AwAUI 节点（通常为 `Secondary` 或 `Ghost` 变体的 Arc `Button`），由 `Popover.Trigger` 包装（`data-slot="arc-dropdown-trigger"`）。
2. **菜单表面**（`data-slot="arc-menu-content"`）：最小宽度 `13rem`（`208px`）的 `rounded-panel` 浮起面板，带 `border-border`、`bg-surface-raised` 与 `shadow-floating`。
3. **滑动高亮条**：共享的胶囊滑块（`rounded-[20px]`）会在悬停或聚焦的菜单行之间平滑滑动，而不是为每行单独绘制背景。
4. **菜单项**：`36px` 高的行，包含可选 `16px` 前置图标、单行截断文本以及右对齐的 `Shortcut` 提示。
5. **分隔线与危险项**：`ArcMenuItem.Separator()` 绘制 `1px` `bg-border-subtle` 分隔线；`Danger: true` 使行文本、图标和激活高亮均呈危险语义色。

### 交互状态与受控模式

- **非受控 / 受控**：使用 `DefaultOpen` 设置初始状态，或绑定 `Open` 与 `OpenChanged` 由外部状态同步控制展开。
- **禁用项**：将 `IsEnabled` 设为 `false` 时，该行以 `opacity-45` 弱化显示，禁用指针事件并跳过悬停高亮。
- **触发器切换防抖**：菜单打开期间再次点击触发器会直接收起菜单，不会因外部点击检测而重复弹出。

### 文案规范与最佳实践

- 每组建议控制在 **2–7 个命令**；更长的列表应改用支持搜索的 [组合框](/arc/combobox) 或独立设置页。
- 命令标签以动词开头（如“导出 JSON”“复制链接”），破坏性操作需在标签中写明对象（如“删除项目”而非“删除”）。
- 当 `Trigger` 仅使用图标（如 `...` 更多按钮）而无可见文本时，请务必在触发按钮的 `Rest` 或 `Attributes` 中补充描述性 `aria-label`。
- 将破坏性命令统一放在菜单底部 `ArcMenuItem.Separator()` 之后，并设置 `Danger: true`。

### 组合属性与设计令牌

所有 AwA.Arc 控件共享统一的 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到菜单表面，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

本组件引用的令牌：`--arc-accent`、`--arc-border`、`--arc-border-subtle`、`--arc-danger`、`--arc-foreground`、`--arc-muted`、`--arc-secondary`、`--arc-surface`、`--arc-surface-raised`。

## 动效

- 遵循 `ArcThemeManager.MotionLevel`：
  - **Full**：浮层面板使用 `animate-arc-menu-in` / `animate-arc-menu-out` 进出，菜单行以 `35 ms` 错峰出现（最多前五项），高亮滑块以轻快弹簧跟随指针或键盘焦点。
  - **Reduced**：仅保留短促的透明度淡入淡出，移除缩放与错峰位移。
  - **Off**：立即展开、切换高亮并关闭。

## 无障碍与键盘

- **ARIA 属性**：浮起面板设置 `Role.Menu`，关闭时设置 `aria-hidden="true"`；菜单行使用 `Role.MenuItem`（危险项带 `data-danger="true"`），分隔线使用 `Role.Separator`。
- **键盘与关闭**：`FocusScope` 在打开的菜单内循环焦点导航，按 `Enter`/`Space` 激活当前行并先关闭菜单再触发 `OnClick`；按 `Escape` 或点击外部区域由 `DismissableLayer` 自动关闭。
- 若触发器使用无文字图标按钮，请务必提供描述性 `aria-label`。

## API 参考

`DropdownMenu` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Trigger` | `Node?` | `null` | 点击后切换菜单展开状态的锚点元素。 |
| `Items` | `IReadOnlyList<ArcMenuItem>?` | `null` | 在浮层面板内渲染的菜单项与分隔线列表。 |
| `Side` | `Side` | `Side.Bottom` | 发生视口碰撞翻转前的首选展开方向。 |
| `Align` | `PopperAlign` | `PopperAlign.Start` | 沿触发器交叉轴的对齐方式（`Start`、`Center`、`End`）。 |
| `SideOffset` | `float` | `6f` | 触发器与菜单浮层之间的像素间距。 |
| `Open` | `bool?` | `null` | 受控展开状态；配合 `OpenChanged` 保持状态同步。 |
| `DefaultOpen` | `bool` | `false` | 非受控模式（`Open == null`）下的初始展开状态。 |
| `OpenChanged` | `Action<bool>?` | `null` | 菜单展开状态变化时触发的回调。 |
| `Class` | `string?` | `null` | 合并到菜单浮层根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到菜单浮层根元素的未匹配属性字典。 |

## 配套类型

### `ArcMenuItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | 用于列表项协调的可选稳定标识符。 |
| `Label` | `string` | `""` | 菜单行展示的命令文本。 |
| `Shortcut` | `string?` | `null` | 显示在行尾的可选快捷键提示。 |
| `Icon` | `SvgDocument?` | `null` | 显示在标签前的可选 `16px` Lucide 图标。 |
| `Danger` | `bool` | `false` | 为破坏性命令应用危险语义文字与高亮样式。 |
| `IsSeparator` | `bool` | `false` | 为 `true` 时渲染 `1px` 水平分隔线（使用 `ArcMenuItem.Separator()`）。 |
| `IsEnabled` | `bool` | `true` | 控制该项是否可被高亮与激活。 |
| `OnClick` | `Action?` | `null` | 菜单关闭后激活该项时调用的回调。 |

### `Side` 与 `PopperAlign` (enums)

| 类型 | 取值 | 说明 |
| --- | --- | --- |
| `Side` | `Top`、`Right`、`Bottom`、`Left` | 碰撞翻转前相对触发器的首选展开边。 |
| `PopperAlign` | `Start`、`Center`、`End` | 沿所选 `Side` 交叉轴的对齐方式。 |

## 相关组件

- [上下文菜单](/arc/context-menu)：锚定在指针位置的右键上下文操作菜单。
- [用户菜单](/arc/user-menu)：带在线状态圆点、账户头部块与个人操作的紧凑头像触发器。
- [径向菜单](/arc/radial-menu)：自绘扇区底盘的环形命令菜单，支持键盘导航。
- [拆分按钮](/arc/split-button)：主操作按钮搭配次要下拉菜单的组合组件。

## 源码

- `src/AwA.Arc.Primitives/Menus/DropdownMenu.cs`
- NuGet 包：`AwAUI.Arc`
