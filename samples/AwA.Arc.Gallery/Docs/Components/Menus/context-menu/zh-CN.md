---
title: "上下文菜单"
summary: "右键触发、干净锚定在指针位置的上下文操作菜单浮层。"
---

<Demo name="File Tiles" />

## 何时使用

上下文菜单将针对单个对象的次要操作收纳在右键（或 macOS 上的 `Control+点击`）手势之后，让主界面保持整洁。文件卡片、仪表板卡片或表格行在静止时只展示内容本身，当用户右键点击时，菜单会在指针位置精确展开。

- **共享资料库中的文件与资源**：在文件卡片上提供“复制链接”“重命名”“移到文件夹”和“删除文件”，而将上传和新建按钮留在顶部工具栏中。
- **分析仪表板中的指标卡片**：为卡片附加“复制图表”“导出 CSV”和“从仪表板移除”，无需在每张卡片上都放置可见的更多按钮。
- **账单或订单列表记录**：在点击打开详情的列表行上提供“复制发票编号”“重发收据”和“作废发票”等低频操作。
- **开发者与日志检查器**：在 JSON 节点或日志条目上提供“复制值”“复制路径”和“按此键筛选”等面向当前节点的指令。

## 何时不用

- **用户必须无需猜测手势即可发现的操作**：请使用带有可见触发按钮的 [下拉菜单](/arc/dropdown-menu)，确保键盘与触控用户能直接找到入口。
- **以触控滑动揭示操作的列表行**：请使用 [滑动操作](/arc/swipe-actions)，更符合移动端列表交互习惯。
- **一个默认主操作搭配少量备选项**：请使用 [拆分按钮](/arc/split-button)，让主操作保持一键直达。
- **账户资料与会话退出入口**：请使用 [用户菜单](/arc/user-menu)，它将头像触发器与身份头部信息结合在一起。
- **为表单字段选择输入值**：请使用 [选择器](/arc/select)、[组合框](/arc/combobox) 或 [单选组](/arc/radio-group)，而不是命令菜单。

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

将任意交互目标区域包裹在 `<ContextMenu>` 内，并通过 `Items` 传入 `ArcMenuItem` 列表。

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<ContextMenu Items="@fileActions">
    <div class="flex w-56 flex-col gap-2.5 rounded-[18px] border border-border-subtle bg-surface p-4 shadow-resting cursor-context-menu">
        <text class="text-sm font-medium text-foreground">Q3 report.pdf</text>
        <text class="text-xs text-muted">PDF · 2.4 MB — right-click</text>
    </div>
</ContextMenu>

@code {
    IReadOnlyList<ArcMenuItem> fileActions =>
    [
        new ArcMenuItem("copy", "复制链接", "⌘C", ArcIcons.Copy, OnClick: CopyLink),
        new ArcMenuItem("rename", "重命名", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        ArcMenuItem.Separator("report-sep"),
        new ArcMenuItem("delete", "删除文件", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ];
}
```

### C# 组合用法

```csharp
new ContextMenu
{
    Items =
    [
        new ArcMenuItem("copy", "复制链接", "⌘C", ArcIcons.Copy, OnClick: CopyLink),
        new ArcMenuItem("rename", "重命名", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        new ArcMenuItem("share", "分享", Icon: ArcIcons.Share2, IsEnabled: false),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "删除文件", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ],
    Children = [fileTile],
};
```

### 结构剖析

1. **目标区域**（`Children`）：渲染在带有 `select-none` 的容器（`data-slot="arc-context-menu-trigger"`）中。建议为目标设置可见的边框、表面背景或圆角，让用户明确可右键作用的边界。
2. **指针虚拟锚点**：触发右键（或 `Ctrl+左键`）时，控件会在指针坐标处记录零尺寸 `Rect(e.Position.X, e.Position.Y, 0, 0)` 并传给 `PopperAnchor`，使菜单在点击位置精准展开。
3. **浮起菜单表面**：与其他 Arc 菜单共享浮层面板（`min-w-[13rem]`、`rounded-panel`、`bg-surface-raised`、`shadow-floating`），具备 `Role.Menu` 与自动碰撞翻转（`CollisionPadding = 8`）。
4. **菜单项与滑动高亮**：每个 `ArcMenuItem` 渲染为 `36px` 高的行，支持前置 `16px` 图标、自动截断标签与右侧快捷键提示；共享的滑动高亮条会平滑跟随悬停或焦点所在行。
5. **分隔线与危险操作行**：`ArcMenuItem.Separator()` 渲染 `1px` `bg-border-subtle` 分隔线；设置 `Danger: true` 会将文字与高亮条切换为危险语义色。

### 交互状态与受控模式

- **非受控模式**：保持 `Open` 为 `null`，可通过 `DefaultOpen = true` 指定初始展开状态。
- **受控模式**：绑定 `Open` 与 `OpenChanged` 以同步展开状态，也可在外部逻辑中将 `Open` 设为 `false` 关闭菜单。
- **禁用项**：将 `ArcMenuItem` 的 `IsEnabled` 设为 `false`，该行会以 `opacity-45` 弱化显示并跳过悬停高亮与点击触发。
- **打开期间再次右键**：在目标区域的新位置再次右键时，锚点坐标会立即更新，使菜单重新定位到新指针位置。

### 文案规范与最佳实践

- 将菜单项控制在 **3–7 行**；更多命令应放入带可见按钮的 [下拉菜单](/arc/dropdown-menu) 或工具栏中。
- 使用简洁的**动词 + 对象**句式（如“复制链接”“移到回收站”），并将快捷键放在 `Shortcut` 中展示，不要混入 `Label` 文本。
- 将破坏性命令放在列表末尾、置于 `ArcMenuItem.Separator()` 之下并设置 `Danger: true`，同时明确写清被移除的对象（如“删除文件”而非仅写“删除”）。
- 由于右键菜单默认不可见，关键命令务必同时提供可见按钮或快捷键入口。

### 组合属性与设计令牌

所有 AwA.Arc 控件共享统一的 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到菜单表面，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

本组件引用的令牌：`--arc-accent`、`--arc-border`、`--arc-border-subtle`、`--arc-danger`、`--arc-foreground`、`--arc-muted`、`--arc-secondary`、`--arc-surface`、`--arc-surface-raised`。

## 动效

- 遵循 `ArcThemeManager.MotionLevel`：
  - **Full**：菜单表面使用 `animate-arc-menu-in` 与 `animate-arc-menu-out` 进出，菜单项依次以 `35 ms` 错峰进入（最多前五项），高亮滑块在各行间平滑滑行。
  - **Reduced**：回退为短促的淡入淡出，移除缩放与错峰位移。
  - **Off**：立即显示、切换高亮与关闭。

## 无障碍与键盘

- **ARIA 属性**：目标区域携带 `aria-haspopup="menu"`、`aria-expanded="true"|"false"` 与 `data-state="open"|"closed"`；浮层使用 `Role.Menu`，菜单行使用 `Role.MenuItem`，分隔线使用 `Role.Separator`。
- **模态焦点范围**：打开时 `FocusScope` 会在菜单内部循环焦点导航（支持 `Tab` 与方向键遍历可用项），`DismissableLayer` 支持按 `Escape` 或点击外部区域关闭菜单。
- 由于 `Danger` 仅通过颜色在视觉上区隔破坏性操作，请务必在 `Label` 中清晰说明删除后果。

## API 参考

`ContextMenu` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<ArcMenuItem>?` | `null` | 右键弹出菜单表面中展示的命令与分隔线集合。 |
| `Children` | `NodeList?` | `null` | 监听右键或 `Ctrl+左键` 的交互目标区域内容。 |
| `Open` | `bool?` | `null` | 受控展开状态；配合 `OpenChanged` 实现双向同步。 |
| `DefaultOpen` | `bool` | `false` | 非受控模式（`Open` 为 `null`）下的初始展开状态。 |
| `OpenChanged` | `Action<bool>?` | `null` | 菜单展开或关闭时触发的回调。 |
| `Class` | `string?` | `null` | 合并到菜单浮层根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到菜单浮层根元素的未匹配属性字典。 |

## 配套类型

### `ArcMenuItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | 用于列表协调与标识的可选稳定键值。 |
| `Label` | `string` | `""` | 菜单行展示的命令文本，超出宽度时自动省略截断。 |
| `Shortcut` | `string?` | `null` | 显示在行尾的可选快捷键提示文本（例如 `"⌘C"`）。 |
| `Icon` | `SvgDocument?` | `null` | 显示在标签左侧的可选 `16px` Lucide 图标。 |
| `Danger` | `bool` | `false` | 为破坏性命令应用危险语义文字与高亮配色。 |
| `IsSeparator` | `bool` | `false` | 为 `true` 时渲染 `1px` 水平分隔线（建议使用 `ArcMenuItem.Separator()` 构造）。 |
| `IsEnabled` | `bool` | `true` | 控制该项是否可被高亮与激活；设为 `false` 时置灰禁用。 |
| `OnClick` | `Action?` | `null` | 启用项被激活且菜单关闭后执行的回调。 |

## 相关组件

- [下拉菜单](/arc/dropdown-menu)：锚定在可见按钮触发器上的浮起 Arc 命令菜单。
- [用户菜单](/arc/user-menu)：带在线状态圆点、账户头部信息与个人操作的紧凑头像触发器。
- [径向菜单](/arc/radial-menu)：自绘扇区底盘的环形命令菜单，支持标记手势与键盘导航。
- [拆分按钮](/arc/split-button)：主操作按钮搭配次要下拉菜单的组合触发器。

## 源码

- `src/AwA.Arc.Primitives/Menus/ContextMenu.cs`
- NuGet 包：`AwAUI.Arc`
