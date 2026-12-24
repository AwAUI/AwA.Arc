---
title: "团队切换器"
summary: "多租户工作区切换器：触发器显示品牌标识与套餐，弹出菜单支持搜索、角色与 Cmd/Ctrl+1..9 快捷键，并内置创建或加入工作区表单。"
---

<Demo name="Interactive Playground" />

## 何时使用

`TeamSwitcher` 放在应用侧边栏顶部或页眉中，让用户在自己所属的组织、团队、项目或店铺之间切换。触发器展示当前工作区的徽标、名称与套餐行（如 `"Enterprise · 214 members"`）。打开弹出菜单后，用户可按名称、套餐或角色实时筛选工作区，查看由 `0.24 s` 弹簧驱动的平滑高亮行与 `Cmd/Ctrl+1..9` 快捷键提示，并能在不离开页面的情况下内嵌创建新工作区或凭邀请码加入。

- **多租户 SaaS 应用**：同一个账号隶属于多个组织、团队或工作环境，共享同一套应用外壳。
- **账号、项目或店铺选择器**：需要快速搜索筛选、展示用户角色并提供数字快捷键跳转。
- **就地创建工作区或接受邀请**：直接在切换器弹出层内完成新建团队或输入邀请码加入。

## 何时不用

- **表单里的简短静态选项列表**：请改用 [Select](/arc/select) 或 [Segmented control](/arc/segmented-control)。
- **跨路由与全局命令导航**：请使用 [Command palette](/arc/command-palette)。
- **同一份数据的多视图切换**：请使用 [Tabs](/arc/tabs)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与增长类控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

将 `Value`（或 `SelectedId`）设为当前激活的工作区 ID，可控制是否显示内嵌创建和加入入口：

```xml
@using AwA.Arc.Special.Ai

<TeamSwitcher
    Value="acme"
    AllowCreate="true"
    AllowJoin="true" />
```

### C# 代码配置与异步恢复

将 `SwitchHandler`、`CreateHandler` 与 `JoinHandler` 接入你的会话与工作区 API。`SwitchHandler` 执行期间，触发器会立即交叉淡化为目标工作区并显示闪烁的 `"Switching…"` 与加载旋转圈；若任务抛出异常，组件会自动回滚到原工作区并显示 4 秒的危险态错误提示：

```csharp
using AwA.Arc.Special.Ai;

var switcher = new TeamSwitcher
{
    Value = "acme",
    Workspaces =
    [
        new("acme", "Acme", "Enterprise", 214, "Admin") { Logo = ArcIcons.Building2 },
        new("acme-labs", "Acme Labs", "Pro", 12, "Owner"),
    ],
    SwitchHandler = (ws, ct) => sessionService.SwitchWorkspaceAsync(ws.Id, ct),
    CreateHandler = async (name, ct) =>
    {
        var created = await workspaceApi.CreateAsync(name, ct);
        return new TeamSwitcherWorkspace(created.Id, created.Name, "Free", 1, "Owner");
    },
    JoinHandler = (invite, ct) => workspaceApi.JoinByInviteAsync(invite, ct),
    OnValueChanged = e => navigation.GoHome(e.Id),
    OnWorkspaceAdded = e => myWorkspaces.Add(e.Workspace),
};
```

## 示例

### 异步切换与错误恢复

打开失败模拟开关后，可以看到触发器先交叉淡化为目标工作区并进入闪烁的 `"Switching…"` 与 `LoaderCircle` 旋转态；当 `SwitchHandler` 抛出异常时，显示 Danger `CircleAlert` 错误提示并平滑回退到上一个工作区。

<Demo name="Async Switch & Error Recovery" />

### TeamSwitcherTile 品牌标志与首字母徽标

`TeamSwitcherTile` 在保留式 `DrawingSurface` 上独立绘制工作区图块：传入纯色 `TileBackground` 时自动依据 WCAG 对比度选择亮色或暗色前景色，未指定底色时则根据工作区 `Name` 稳定哈希映射到 Accent 与 Series 1–4 色调。

<Demo name="TeamSwitcherTile Brand Marks & Monograms" />

## 结构与状态

1. **触发器**：高度 `52 px`、水平填满容器（常规侧栏内最多约 `360 px`）的按钮，内含 `32 px` 的 `TeamSwitcherTile`、工作区名称、套餐与成员数行，以及在异步切换时变为旋转 `LoaderCircle` 的上下双箭头。
2. **搜索框**：输入时按 `Name`、`Plan` 或 `Role` 原地过滤列表，全程零 DOM 重建；方向键移动高亮时焦点始终留在输入框。若无匹配项，按 `Enter` 会直接打开创建表单并预填搜索文本。
3. **工作区列表行**：每行高 `48 px`（超出 6 行自动滚动），包含 `28 px` 图块、单行截断的名称与套餐行、角色标签、`⌘1..9` / `Ctrl 1..9` 快捷键帽，以及当前工作区的描边对勾。
4. **操作行**：分隔线下方的 `Create workspace`（`AllowCreate`）与 `Join with invite`（`AllowJoin`）。
5. **内嵌创建与加入视图**：在保持相同面板高度的前提下以 `±6 px` 方向位移交叉淡化切换，并在输入框下方展示校验错误。

### 模拟数据与空状态

当 `Workspaces` 为 `null` 时，`TeamSwitcher` 会播放内置 `Simulation`（默认通过 `TeamSwitcherSimulation.CreateDefault()` 提供演示工作区与邀请码）。显式传入 `Workspaces` 时优先使用真实列表；若将 `Workspaces` 和 `Simulation` 均设为 `null`，则显示 `"No workspace"` 空状态及创建/加入入口。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。回调均采用标准 C# 委托（`Action<T>`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

所有动效均运行在单个 `UIClock` 循环上，空闲时零计时器、零逐帧 DOM 重建，并遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：

| 变化 | 完整 (`Full`) | 减弱 (`Reduced`) | 关闭 (`Off`) |
| --- | --- | --- | --- |
| 菜单展开 / 收起 | `180 ms` 缩放 (`0.98 → 1.0`) 并淡入；`120 ms` 缩小淡出 | `120 ms` 透明度淡入淡出 | 立即完成 |
| 列表高亮条移动 | `0.24 s` 无回弹弹簧在工作区行与操作行之间滑行 | 直接跳至目标行 | 立即完成 |
| 触发器切换工作区 | 标志、名称、套餐各自 `100 ms` 淡出 / `160 ms` 淡入并上升 `2 px`；切换中闪烁与旋转圈 | `120 ms` 淡化，无闪烁 | 立即完成 |
| 打开创建或加入表单 | `100 ms` 淡出 / `160 ms` 淡入并沿切换方向平移 `±6 px` | `120 ms` 透明度淡化 | 立即完成 |

## 无障碍与键盘

- 触发器带有 `aria-haspopup="dialog"`、`aria-expanded`、`aria-busy` 以及由 `Labels.Trigger(name, plan)` 生成的复合 `aria-label`（空状态时读作 `Labels.NoWorkspace`）。
- 工作区列表使用 `role="listbox"`，每一行使用 `role="option"` 并在当前工作区标记 `aria-selected` 与对勾图标，绝不单靠颜色传递激活状态。
- 礼貌实时区域（`aria-live="polite"`、`aria-atomic="true"`）播报切换开始、完成、模拟操作说明以及失败回退消息。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Enter` / `Space` / `ArrowDown` | 在触发器上打开弹出菜单并将焦点移至搜索框。 |
| `ArrowUp` / `ArrowDown` | 在可见工作区与创建/加入操作行之间移动高亮，两端循环。 |
| `PageUp` / `PageDown` / `Home` / `End` | 按页滚动或跳转到菜单首项/末项。 |
| `Enter` | 切换至高亮工作区、打开高亮操作，或在无匹配结果时打开并预填创建表单。 |
| `Cmd+1..9` / `Ctrl+1..9` | 焦点位于切换器内时，快速切换第 1–9 个工作区。 |
| `Escape` | 从子表单返回列表、清空搜索词或关闭菜单并将焦点还给触发器。 |
| `Tab` / `Shift+Tab` | 在可聚焦控件间移动，或离开菜单时自动关闭浮层。 |

## 响应式与性能说明

- **响应式尺寸**：触发器固定高度 `52 px` 并拉伸适配父容器；弹出菜单保证至少 `288 px` 宽度，确保放在窄侧边栏时工作区名称和套餐信息依然清晰，长文本自动单行截断（`truncate`）。
- **零重建架构**：搜索过滤、高亮弹簧滑行、触发器文案交叉淡化与内嵌表单切换均直接更新保留式 `DrawingSurface` 引擎与元素样式覆盖，绝不重建组件节点树。

## API 参考

`TeamSwitcher` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowCreate` | `bool` | `true` | 是否在菜单底部显示“创建工作区”操作行。 |
| `AllowJoin` | `bool` | `true` | 是否在菜单底部显示“通过邀请加入”操作行。 |
| `DefaultOpen` | `bool` | `false` | 首次挂载时是否默认展开菜单。 |
| `IsOpen` | `bool` | `false` | 控制弹出菜单当前的展开/关闭状态。 |
| `Labels` | `TeamSwitcherLabels` | `Default` | 标题、快捷键、校验错误与实时播报的完整本地化表。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例动效覆盖（`Full` / `Reduced` / `Off`）；为 `null` 时跟随 `ArcThemeManager`。 |
| `SelectedId` | `string?` | `null` | 受控或初始激活的工作区 ID（`Value` 的兼容别名）。 |
| `SimulatedDelay` | `TimeSpan` | `0 ms` | 未提供异步处理器时模拟切换、创建与加入的延迟时长。 |
| `Simulation` | `TeamSwitcherSimulation?` | `CreateDefault()` | 当 `Workspaces` 为 `null` 时播放的演示工作区与邀请数据；显式设为 `null` 可展示空状态。 |
| `Value` | `string?` | `null` | 当前激活的工作区 ID（`SelectedId` 别名）。 |
| `Workspaces` | `IReadOnlyList<TeamSwitcherWorkspace>?` | `null` | 按顺序展示的工作区列表；前 9 项自动获得 `Cmd/Ctrl+1..9` 快捷键。 |
| `CreateHandler` | `Func<string, CancellationToken, Task<TeamSwitcherWorkspace?>>?` | `null` | 根据名称创建工作区的异步处理器；返回新工作区即添加并切换，抛出异常则显示内联错误。 |
| `JoinHandler` | `Func<string, CancellationToken, Task<TeamSwitcherWorkspace?>>?` | `null` | 根据邀请链接或邀请码加入工作区的异步处理器；抛出异常则显示内联错误。 |
| `OnOpenChanged` | `Action<TeamSwitcherOpenChangedEventArgs>?` | `null` | 弹出菜单打开或关闭时触发。 |
| `OnReady` | `Action<TeamSwitcher>?` | `null` | 挂载完成后触发一次，传出当前 `TeamSwitcher` 实例。 |
| `OnSwitch` | `Action<TeamSwitcherWorkspace>?` | `null` | 向后兼容回调：工作区切换完成时触发。 |
| `OnSwitchFailed` | `Action<TeamSwitcherSwitchFailedEventArgs>?` | `null` | `SwitchHandler` 抛出异常并回滚时触发。 |
| `OnValueChanged` | `Action<TeamSwitcherValueChangedEventArgs>?` | `null` | 工作区切换完成时触发，包含新旧工作区信息。 |
| `OnWorkspaceAdded` | `Action<TeamSwitcherWorkspaceAddedEventArgs>?` | `null` | 通过菜单创建或加入工作区后触发。 |
| `OnWorkspaceCreated` | `Action<TeamSwitcherWorkspace>?` | `null` | 向后兼容回调：新建工作区完成时触发。 |
| `SwitchHandler` | `Func<TeamSwitcherWorkspace, CancellationToken, Task>?` | `null` | 异步工作区加载回调；抛出异常时会回滚并在触发器显示 4 秒 Danger 提示。 |
| `Class` | `string?` | `null` | 合并到最外层根节点的额外 CSS 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根节点的未匹配属性集合。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果、浮层缩放淡入与闪烁状态指示。 |
| `Reduced` | `1` | 减弱动效：仅使用简洁的 `120 ms` 透明度淡入淡出，无滑动或闪烁。 |
| `Off` | `2` | 关闭动效：浮层开关与文本替换立即完成。 |

### `TeamSwitcherAddKind`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Created` | `0` | 通过内嵌“创建工作区”表单新增。 |
| `Joined` | `1` | 通过内嵌“通过邀请加入”表单新增。 |

### `TeamSwitcherLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Trigger` | `Func<string, string, string>` | `—` | 根据工作区名称与套餐格式化触发器无障碍名称。 |
| `PlanLine` | `Func<string, int?, string>` | `—` | 格式化套餐与成员数副标题（例如 `"Enterprise · 214 members"`）。 |
| `NoWorkspace` | `string` | `"No workspace"` | 无工作区时在触发器与空列表中显示的提示文案。 |
| `Switching` | `string` | `"Switching..."` | 异步切换进行时触发器显示的闪烁文案。 |
| `Search` | `string` | `"Search workspaces..."` | 搜索输入框占位符与无障碍名称。 |
| `Workspaces` | `string` | `"Workspaces"` | 工作区列表上方显示的分组标题。 |
| `ListName` | `string` | `"Workspaces"` | 工作区 `listbox` 的无障碍 `aria-label`。 |
| `NoMatches` | `Func<string, string>` | `—` | 搜索无匹配结果时结合当前查询词生成的提示语。 |
| `NoMatchesHint` | `string` | `"Press Enter to create"` | 无匹配提示下方说明“按 Enter 创建”的辅助文本。 |
| `Shortcut` | `Func<int, bool, string>` | `—` | 第 1–9 项在 macOS (`⌘`) 或其他平台 (`Ctrl`) 上的键帽文本。 |
| `ShortcutName` | `Func<int, bool, string>` | `—` | 供读屏器朗读的快捷键名称（`"Command 1"` / `"Control 1"`）。 |
| `Current` | `string` | `"current"` | 追加在当前激活工作区行无障碍名称后的标识词。 |
| `CreateWorkspace` | `string` | `"Create workspace"` | 创建操作行标签与创建视图标题。 |
| `JoinWorkspace` | `string` | `"Join with invite"` | 加入操作行标签与加入视图标题。 |
| `Back` | `string` | `"Back"` | 创建与加入视图中返回按钮的无障碍名称。 |
| `NameLabel` | `string` | `"Workspace name"` | 创建工作区表单的字段标签。 |
| `NamePlaceholder` | `string` | `"Acme Labs"` | 创建工作区输入框的占位文本。 |
| `NameDescription` | `string` | `—` | 工作区名称输入框下方的说明文字。 |
| `Create` | `string` | `"Create"` | 创建工作区表单的提交按钮文本。 |
| `InviteLabel` | `string` | `"Invite link or code"` | 通过邀请加入表单的字段标签。 |

### `TeamSwitcherOpenChangedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsOpen` | `bool` | `—` | 菜单展开时为 `true`，收起时为 `false`。 |

### `TeamSwitcherSimulation`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Workspaces` | `IReadOnlyList<TeamSwitcherWorkspace>` | `—` | `Workspaces` 为 `null` 时按序展示的演示工作区列表。 |
| `Invites` | `IReadOnlyList<TeamSwitcherSimulationInvite>` | `—` | 模拟加入流程可接受的演示邀请码集合。 |
| `CreatedPlan` | `string?` | `"Free"` | 模拟创建工作区时赋予的默认套餐名称。 |
| `CreatedRole` | `string?` | `"Owner"` | 模拟创建工作区时赋予的默认角色名称。 |

### `TeamSwitcherSimulationInvite`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Code` | `string` | `—` | 忽略大小写匹配的邀请码（或邀请链接的最后一段路径）。 |
| `Workspace` | `TeamSwitcherWorkspace?` | `null` | 校验通过后加入的目标工作区。 |

### `TeamSwitcherSwitchFailedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Workspace` | `TeamSwitcherWorkspace` | `—` | 切换失败并回滚前尝试加载的目标工作区。 |
| `Error` | `Exception` | `—` | `SwitchHandler` 抛出的异常，其消息会在触发器上显示。 |

### `TeamSwitcherValueChangedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 新激活工作区的唯一标识 ID。 |
| `Workspace` | `TeamSwitcherWorkspace` | `—` | 当前已激活的 `TeamSwitcherWorkspace`。 |
| `Previous` | `TeamSwitcherWorkspace?` | `null` | 切换前激活的工作区，无前置时为 `null`。 |

### `TeamSwitcherWorkspace`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 工作区稳定唯一标识。 |
| `Name` | `string` | `—` | 展示在触发器与菜单列表中的工作区名称。 |
| `Plan` | `string?` | `null` | 订阅套餐名称（如 `"Enterprise"`、`"Pro"`）。 |
| `Members` | `int?` | `null` | 与套餐同行展示的可选成员数量。 |
| `Role` | `string?` | `null` | 当前用户在该工作区中的角色（如 `"Admin"`、`"Owner"`）。 |
| `Logo` | `SvgDocument?` | `null` | 替代首字母绘制在图块中的可选 `24 × 24` 品牌图标。 |
| `TileBackground` | `Color?` | `null` | 可选纯色图块背景；为 `null` 时按 `Name` 稳定映射至 Accent/Series 浅色底。 |
| `TileForeground` | `Color?` | `null` | 可选图形或字母前景色；为 `null` 时按 WCAG 相对亮度自动选取明暗墨色。 |

### `TeamSwitcherWorkspaceAddedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Workspace` | `TeamSwitcherWorkspace` | `—` | 刚创建或加入并激活的工作区实例。 |
| `Kind` | `TeamSwitcherAddKind` | `—` | 标识该工作区是通过 `Created` 还是 `Joined` 加入。 |
| `IsSimulated` | `bool` | `false` | 由内置模拟流程创建或加入时为 `true`。 |

## 相关组件

- [Dropdown menu](/arc/dropdown-menu)：锚定在触发按钮上的轻量操作菜单。
- [Popover](/arc/popover)：承载上下文控件的小型定位浮层。
- [Avatar](/arc/avatar)：带首字母回退的用户与实体头像徽标。
- [Command palette](/arc/command-palette)：面向键盘的路由与命令搜索面板。
- [Sidebar](/arc/sidebar)：常在顶部挂载团队切换器的可折叠侧边导航壳层。

## 源码

- `src/AwA.Arc.Special.Growth/Ai/TeamSwitcher.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
