---
title: "用户菜单"
summary: "带在线状态圆点、账户头部块与个人操作的紧凑头像胶囊触发器。"
---

<Demo name="Top Bar" />

## 何时使用

用户菜单是应用顶栏或侧边栏顶部专用的账户入口。它将紧凑的胶囊触发器（展示已登录用户的首字母头像、可选在线状态圆点与截断后的姓名）与浮起的账户菜单面板结合在一起，集中呈现身份头部信息以及个人资料、账单、API 密钥和退出登录等常用入口。

- **SaaS 与管理后台顶栏**：将“个人资料与偏好”“账单与套餐”“API 密钥”和“退出登录”收进右上角头像背后，避免挤占页面工具栏空间。
- **团队协作与运维工作区**：通过 `StatusColor` 一目了然地展示当前成员的在线、离开或忙碌状态。
- **紧凑导航头部**：通过 `Initials` 自定义缩写，或调整 `Side` / `Align` 让面板从顶栏右侧或侧边栏左下角向内干净展开。

## 何时不用

- **与当前登录账户无关的通用页面或表格命令**：请使用带标签按钮触发器的 [下拉菜单](/arc/dropdown-menu)。
- **针对单个文件、表格行或卡片的右键菜单**：请使用 [上下文菜单](/arc/context-menu)。
- **仅展示用户头像或协作者头像组**：请使用 [头像](/arc/avatar) 或 [在线头像堆叠](/arc/presence-stack)。
- **包含完整表单的多区块账户设置**：请将表单放进 [抽屉](/arc/drawer) 或独立设置页面，并在用户菜单中提供跳转入口。
- **表单中的值选择**：请使用 [选择器](/arc/select) 或 [组合框](/arc/combobox)。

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

<UserMenu Name="Maya Lin"
          Email="maya@arc.design"
          StatusColor="bg-success"
          Items="@accountItems" />

@code {
    IReadOnlyList<ArcMenuItem> accountItems =>
    [
        new ArcMenuItem("profile", "个人资料与偏好", "⌘,", ArcIcons.User, OnClick: OpenProfile),
        new ArcMenuItem("billing", "账单与套餐", Icon: ArcIcons.CreditCard, OnClick: OpenBilling),
        ArcMenuItem.Separator("user-sep"),
        new ArcMenuItem("signout", "退出登录", "⇧⌘Q", ArcIcons.LogOut, Danger: true, OnClick: SignOut),
    ];
}
```

### C# 组合用法

```csharp
new UserMenu
{
    Name = "Maya Lin",
    Email = "maya@arc.design",
    StatusColor = "bg-success",
    Side = Side.Bottom,
    Align = PopperAlign.End,
    Items =
    [
        new ArcMenuItem("profile", "个人资料与偏好", "⌘,", ArcIcons.User, OnClick: OpenProfile),
        new ArcMenuItem("billing", "账单与套餐", Icon: ArcIcons.CreditCard, OnClick: OpenBilling),
        ArcMenuItem.Separator(),
        new ArcMenuItem("signout", "退出登录", "⇧⌘Q", ArcIcons.LogOut, Danger: true, OnClick: SignOut),
    ],
};
```

## 示例

### 在线状态

通过 `StatusColor` 传入任意语义 Tailwind 背景类（如 `bg-success`、`bg-warning`、`bg-danger`）或原始 CSS 颜色字符串，即可在触发器头像与菜单头部头像的右下角显示状态圆点。

<Demo name="Presence" />

## 结构与状态

1. **胶囊触发器**（`data-slot="arc-user-menu-trigger"`）：`rounded-pill` 样式按钮（`border-border bg-surface shadow-resting`），内含 `28px`（`size-7`）头像、最多 `9rem` 宽的截断 `Name` 以及 `ChevronDown` 箭头图标。
2. **头像与首字母**（`data-slot="arc-user-menu-avatar"`）：未显式指定 `Initials` 时，控件自动从 `Name` 提取大写首字母（多词取首尾词首字母，单词取前两个字符，空值显示 `"?"`）。
3. **在线状态圆点**：当 `StatusColor` 非空时，在头像右下角渲染带 `2px` `ring-surface` 描边的 `10px`（`size-2.5`）圆点（`aria-hidden="true"`）。
4. **账户头部块**（`data-slot="arc-user-menu-header"`）：位于至少 `14.5rem` 宽的浮起面板顶部，展示 `36px`（`size-9`）大头像、`Name` 与可选 `Email`，底部带细分隔线。
5. **操作行**：在账户头部之下渲染标准 `ArcMenuItem` 菜单行，具备共享滑动高亮、可选图标、快捷键提示与危险着色。

### 文案规范与最佳实践

- 账户导航项保持在 **2–5 项**；复杂设置请链接到独立设置页，不要在菜单中堆砌表单。
- 始终将“退出登录”放在列表最末，置于 `ArcMenuItem.Separator()` 之后并设置 `Danger: true`。
- 仅在产品确实维护并展示在线状态时设置 `StatusColor`，否则留空以保持头像简洁。
- 触发器位于顶栏右侧时使用 `Align = PopperAlign.End`（默认）；若置于左侧边栏底部，可改为 `PopperAlign.Start`。

### 组合属性与设计令牌

所有 AwA.Arc 控件共享统一的 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到触发按钮，`Rest` 透传未匹配属性到触发按钮，`Ref` 暴露已挂载的 `Element`。

本组件引用的令牌：`--arc-accent`、`--arc-accent-foreground`、`--arc-border`、`--arc-border-subtle`、`--arc-danger`、`--arc-foreground`、`--arc-muted`、`--arc-secondary`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-warning`。

## 动效

- 遵循 `ArcThemeManager.MotionLevel`：
  - **Full**：通过 `animate-arc-menu-in` / `animate-arc-menu-out` 展开与收起账户面板，菜单行错峰进入，高亮滑块以弹簧在行间平滑移动。
  - **Reduced**：回退为短促的淡入淡出，不产生空间位移。
  - **Off**：立即切换展开与高亮状态。

## 无障碍与键盘

- **ARIA 属性**：触发按钮接入 `Popover.Trigger`（包含 `aria-haspopup` 与 `aria-expanded`），装饰性在线状态圆点带有 `aria-hidden="true"`，菜单面板使用 `Role.Menu` 配合 `Role.MenuItem` 行与 `Role.Separator` 分隔线。
- **键盘导航**：在触发按钮上按 `Enter` 或 `Space` 打开面板；`FocusScope` 支持在菜单内部用 `Tab` 或方向键循环切换可用项；按 `Escape` 或点击外部区域关闭菜单并将焦点交还触发按钮。
- 当 `Name` 为空或仅为缩写时，请通过 `Rest` 为触发器提供清晰的 `aria-label`。

## API 参考

`UserMenu` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `""` | 显示在触发胶囊与菜单头部中的用户名称，同时用于自动推导默认首字母。 |
| `Email` | `string?` | `null` | 显示在菜单头部 `Name` 下方的次要邮箱信息。 |
| `Initials` | `string?` | `null` | 可选的显式首字母缩写，用于覆盖根据 `Name` 的自动推导。 |
| `StatusColor` | `string?` | `null` | 头像在线状态圆点的 Tailwind `bg-*` 工具类或 CSS 颜色值；为 `null` 时隐藏圆点。 |
| `Items` | `IReadOnlyList<ArcMenuItem>?` | `null` | 渲染在个人资料头部下方的账户操作与分隔线列表。 |
| `Side` | `Side` | `Side.Bottom` | 发生视口碰撞翻转前的首选展开边。 |
| `Align` | `PopperAlign` | `PopperAlign.End` | 沿触发器交叉轴的对齐方式（`Start`、`Center`、`End`）。 |
| `Class` | `string?` | `null` | 合并到触发按钮的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到触发按钮元素的未匹配属性字典。 |

## 配套类型

### `ArcMenuItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | 用于列表协调的可选稳定键值。 |
| `Label` | `string` | `""` | 菜单行展示的文本标签。 |
| `Shortcut` | `string?` | `null` | 显示在行尾的可选快捷键提示。 |
| `Icon` | `SvgDocument?` | `null` | 显示在标签左侧的可选 `16px` Lucide 图标。 |
| `Danger` | `bool` | `false` | 应用危险语义文字与高亮样式（常用于退出登录）。 |
| `IsSeparator` | `bool` | `false` | 为 `true` 时渲染 `1px` 水平分隔线（使用 `ArcMenuItem.Separator()`）。 |
| `IsEnabled` | `bool` | `true` | 控制该项是否可被高亮与点击激活。 |
| `OnClick` | `Action?` | `null` | 菜单关闭后激活该项时执行的回调。 |

## 相关组件

- [下拉菜单](/arc/dropdown-menu)：带图标、快捷键提示、分隔线与危险操作着色的浮起 Arc 菜单表面。
- [上下文菜单](/arc/context-menu)：锚定在指针位置的右键上下文操作菜单。
- [头像](/arc/avatar)：用于列表或页头的独立用户照片或首字母徽章。
- [在线头像堆叠](/arc/presence-stack)：带实时状态指示的多协作者头像堆叠。

## 源码

- `src/AwA.Arc.Primitives/Menus/UserMenu.cs`
- NuGet 包：`AwAUI.Arc`
