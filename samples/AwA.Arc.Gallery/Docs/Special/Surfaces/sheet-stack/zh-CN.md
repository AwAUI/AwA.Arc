---
title: "层叠弹层栈"
summary: "带景深缩放的多级模态面板栈：每层依次叠加升起并露出下层边缘，支持下拉关闭，并在宽屏断点下自动切换为居中层叠对话框。"
---

<Demo name="SheetStack" />

## 何时使用

`SheetStack` 用于组织 2–3 层的浅层模态下钻流程（例如 账户 -> 个人资料 -> 选择头像）。每压入新的一层，都会在前一层之上平滑升起，同时下方面板依次缩小 5%、逐级变暗并露出顶边一窄条（底部弹层露 `10px`，居中对话框露 `14px`），让用户直观感知当前层级深度和返回路径。容器宽度小于 `Breakpoint`（默认 `640px`）时呈现为带顶部把手、最宽 `560px` 的底部弹层；达到或超过断点时，同一份声明自动切换为 `440px` 宽的居中层叠对话框。

- **账户与偏好设置下钻**：每一项设置触发一次专注子面板选择，无需跳转整个路由。
- **带二级选择的筛选器**：从筛选总览下钻至分类或标签列表，确认后轻松返回。
- **响应式跨端一致体验**：用同一组 `Sheets` 声明同时满足移动端的拖拽抽屉与桌面端的居中弹窗体验。
- **需防止误滑掉的确认步骤**：在关键确认层级设置 `IsDismissible = false`，下拉时仅产生橡皮筋阻力并回弹，避免误触丢失。

## 何时不用

- **单层确认弹窗或独立表单**：仅有一层模态交互时，请直接使用 [Dialog](/arc/dialog)。
- **需要多档高度吸附位（Detents）的底部面板**：如地图抽屉或播放队列，请使用 [Bottom sheet](/arc/bottom-sheet)。
- **带明确步骤条的长线性流程**：多步注册或结账引导更适合 [Wizard](/arc/wizard) 或 [Multi-step form](/arc/multi-step-form)。
- **超过 3–4 层的深层页面导航**：过深层级应使用独立页面路由或带面包屑的 [Drawer](/arc/drawer)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Surfaces 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special
@using AwAUI.UI

<SheetStack IsContained="true" Sheets="@_sheets">
    <Content>
        <Button data-open-sheet="account">Open settings</Button>
    </Content>
</SheetStack>
```

### C# 示例

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var stack = new SheetStack
{
    IsContained = true,
    Mode = SheetStackMode.Auto,
    Breakpoint = 640.0,
    Sheets =
    [
        new SheetStackSheet(
            Id: "account",
            Title: "Account",
            Subtitle: "Manage workspace access",
            NextSheetId: "profile",
            NextActionLabel: "Profile")
        {
            ContentBuilder = ctx => new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new Text($"Depth: {ctx.Depth}, Mode: {ctx.ActualMode}"),
                    new AwA.Arc.Button { Attributes = { ["data-open-sheet"] = "profile" }, Children = [new Text("Edit profile")] },
                ],
            },
        },
        new SheetStackSheet(
            Id: "profile",
            Title: "Your profile",
            Subtitle: "Public display details")
        {
            BackLabel = "Details",
            IsDismissible = true,
            Footer = new AwA.Arc.Button { Variant = ButtonVariant.Primary, Children = [new Text("Save changes")] },
        },
    ],
    StackChanged = args => eventLog.Add($"{string.Join(" -> ", args.NewStack)} ({args.Reason})"),
};
```

### 结构、声明式触发器与事件

1. **遮罩与挂载方式**：默认通过 `Portal` 覆盖整个视口；设置 `IsContained = true`（或未传入 `Content` 与 `Children`）时则严格裁剪并限定在组件自身的 `CornerRadius` 容器内部。点击背景遮罩可关闭最顶层面板。
2. **页眉、可滚动正文与底栏**：从第 2 层起页眉左侧显示返回胶囊（文案优先取上一层的 `BackLabel`，否则取其 `Title`），中间显示 `Title` 与可选 `Description`，右侧为圆形关闭按钮（单层时标签为 `Labels.Close`，多层时为 `Labels.CloseAll`）。超长正文在面板内部独立滚动，页眉与右对齐 `Footer` 固定不动。
3. **声明式与命令式控制**：给任意后代按钮添加 `data-open-sheet="<id>"` 即可声明式压入目标层；也可受控绑定 `Stack`（`IReadOnlyList<string>`），或通过 `OnReady` 调用 `Push(id)`、`Pop()`、`PopTo(id)`、`Close()` 与 `SetStack(ids)`。压栈前可通过可取消的 `Pushing` 拦截，变更后通过 `StackChanged` 获取 `SheetStackChangeReason`。
4. **拖拽豁免元素**：`<input>`、`<textarea>`、`<select>`、滑块（`role="slider"`）以及带有 `data-sheet-drag-excluded="true"` 的节点均保留各自指针交互，不会误触发整层拖拽。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **景深层叠弹簧**：底部弹层沿近似临界阻尼弹簧（`ω 12, ζ 0.945`）升起，下层面板每深一级缩小 `5%`、逐级变暗并上移露出顶边（`ω 12.3, ζ 0.99`）；宽屏对话框以 `195ms` 从 `0.97×` 与下方 `18px` 处淡入落定。
- **拖拽与橡皮筋阻尼**：在顶层面板移动超过 `6px` 后进入 1:1 跟随拖拽，下拉超过 `35% + 24px` 高度或以高于 `450 px/s` 的速度下甩即可关闭；向上拖拽或 `IsDismissible = false` 时触发橡皮筋阻力并平稳弹回。
- **动效等级**：遵循 `MotionLevel` 或 `ArcThemeManager.MotionLevel`。**Reduced** 模式下改为原地交叉淡入淡出（进入约 `210ms`、退出 `140ms`）并保留手势下拉关闭；**Off** 模式下所有层级开关瞬时完成。

## 无障碍与键盘

- 当前顶层面板作为模态对话框（`role="dialog"`）以 `Title` 命名并将 `Description` 暴露为辅助说明；下层面板保留视觉外观但禁用命中测试、跳过 `Tab` 并对辅助技术隐藏。
- 新层级打开时焦点自动进入顶层并将 `Tab` 循环约束在当前层内；关闭后焦点准确退回触发该层的源控件。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在当前顶层面板内的可聚焦控件间前后循环移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦的触发按钮、返回胶囊、关闭按钮或底栏操作。 |
| `Escape` | 仅关闭弹层栈最顶层面板，并将焦点归还至打开它的控件。 |

## API 参考

`SheetStack` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Breakpoint` | `double` | `640` | `SheetStackMode.Auto` 从底部弹层切换为居中对话框的宽度断点（逻辑像素）。 |
| `CornerRadius` | `double?` | `null` | 限制在容器内渲染时的可选圆角半径（默认取 `RadiusSurface`）。 |
| `IsContained` | `bool` | `false` | 为 `true` 时遮罩与弹层限制并裁剪在当前组件边界内，而非覆盖整窗的 `Portal`。 |
| `Labels` | `SheetStackLabels` | `Default` | 可自定义与本地化的关闭、全部关闭与返回按钮无障碍文案。 |
| `MinHeight` | `double?` | `null` | 容器舞台的最小高度（逻辑像素）。 |
| `Mode` | `SheetStackMode` | `Auto` | 呈现模式覆盖（`Auto`、`Dialog` 或 `Sheet`）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 单实例动效等级覆盖（默认读取 `ArcThemeManager.MotionLevel`）。 |
| `DefaultStack` | `IReadOnlyList<string>?` | `null` | 非受控模式下初始打开的面板 `Id` 列表（最底层在前）。 |
| `Sheets` | `IReadOnlyList<SheetStackSheet>?` | `null` | 声明的各层级面板定义，每项需具备唯一 `Id`。 |
| `Stack` | `IReadOnlyList<string>?` | `null` | 受控的当前已打开面板 `Id` 列表（最底层在前）；为 `null` 时由内部管理。 |
| `Content` | `Node?` | `null` | 展示在弹层遮罩下方的底层页面内容。 |
| `OnReady` | `Action<SheetStack>?` | `null` | 挂载完成后回传组件实例，用于调用 `Push`、`Pop`、`PopTo`、`Close` 或 `SetStack`。 |
| `OnStackChanged` | `Action<IReadOnlyList<string>>?` | `null` | 打开栈发生变化时触发的简化回调，传入最新面板 `Id` 列表。 |
| `Pushing` | `Action<SheetStackPushingEventArgs>?` | `null` | 压入新面板前触发的可取消事件；设置 `Cancel = true` 可阻止打开。 |
| `StackChanged` | `Action<SheetStackChangedEventArgs>?` | `null` | 打开栈变化时触发的完整事件，包含 `OldStack`、`NewStack` 与 `SheetStackChangeReason`。 |
| `Children` | `NodeList?` | `null` | `Content` 为空时展示在弹层下方的底层子节点集合。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配特性字典。 |
| `ActualMode` | `SheetStackMode` | `Sheet` | 只读属性，当前实际生效的呈现模式（`Sheet` 或 `Dialog`）。 |
| `CurrentStack` | `IReadOnlyList<string>` | `[]` | 只读属性，当前已打开的面板 `Id` 列表（最底层在前）。 |
| `IsDragging` | `bool` | `false` | 只读属性，指示当前顶层面板是否正在被指针拖拽。 |
| `IsOpen` | `bool` | `false` | 只读属性，指示弹层栈中是否至少存在一个已打开层级。 |

公开方法：`Push(string id)`、`Pop()`、`PopTo(string id)`、`Close()`、`Clear()`、`SetStack(IReadOnlyList<string> ids)`。

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用升降弹簧、景深缩放、逐层变暗与速度保留的打断过渡。 |
| `Reduced` | `1` | 减弱动效：原地交叉淡入淡出（进约 `210ms`、出 `140ms`），禁用缩放与滑动。 |
| `Off` | `2` | 关闭全部动效，层级打开与关闭立即切换到位。 |

### `SheetStackMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | 低于 `Breakpoint` 时显示为底部弹层，达到或高于断点时显示为 `440px` 居中对话框。 |
| `Dialog` | `1` | 始终呈现为 `440px` 宽的居中层叠对话框。 |
| `Sheet` | `2` | 始终呈现为贴底停靠、带顶部把手的底部弹层（最宽 `560px`）。 |

### `SheetStackChangeReason`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Push` | `0` | 通过触发器或 `Push(id)` 压入了一个新层级。 |
| `Back` | `1` | 点击最顶层面板的返回胶囊按钮返回上一层。 |
| `Close` | `2` | 仅有一层打开时点击关闭按钮关闭。 |
| `CloseAll` | `3` | 打开两层及以上时点击关闭按钮一次性关闭全部层级。 |
| `Escape` | `4` | 按下 `Escape` 键关闭最顶层面板。 |
| `ScrimPress` | `5` | 点击背景遮罩或下方暴露出的边缘关闭最顶层面板。 |
| `Drag` | `6` | 向下拖拽或甩动最顶层面板超过关闭阈值。 |
| `Programmatic` | `7` | 通过 `Pop()`、`PopTo()`、`Close()`、`Clear()`、`SetStack()` 或 `Stack` 属性变更。 |

### `SheetStackChangedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldStack` | `IReadOnlyList<string>` | `—` | 变更前已打开的面板 `Id` 列表（最底层在前）。 |
| `NewStack` | `IReadOnlyList<string>` | `—` | 变更后已打开的面板 `Id` 列表（最底层在前）。 |
| `Reason` | `SheetStackChangeReason` | `—` | 引发本次栈变更的交互或代码原因。 |

### `SheetStackContext`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SheetId` | `string` | `—` | 当前正在构建的面板 `Id`。 |
| `Depth` | `int` | `—` | 距离最顶层面板的层级深度（最顶层为 `0`）。 |
| `IsTop` | `bool` | `—` | 当前面板是否处于可交互的最顶层位置。 |
| `ActualMode` | `SheetStackMode` | `—` | 当前实际生效的呈现模式（`Sheet` 或 `Dialog`）。 |

### `SheetStackLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Close` | `string` | `"Close"` | 仅打开单层时关闭按钮的无障碍名称。 |
| `CloseAll` | `string` | `"Close all"` | 打开多层时关闭按钮的无障碍名称。 |
| `BackName` | `Func<string, string>` | `label => label` | 根据目标层级的 `BackLabel` 或 `Title` 生成返回按钮无障碍名称的委托。 |

### `SheetStackPushingEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 即将打开的面板 `Id`（继承自 `CancelEventArgs` 以支持取消）。 |
| `Trigger` | `object?` | `null` | 触发本次压栈的元素对象，编程调用时为 `null`。 |

### `SheetStackSheet`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供 `Stack`、`Push(id)` 与 `data-open-sheet` 引用的唯一标识符。 |
| `Title` | `string` | `—` | 显示在页眉中央的面板标题。 |
| `Subtitle` | `string` | `""` | 默认页眉布局中标题下方显示的辅助副标题。 |
| `NextSheetId` | `string?` | `null` | 默认示例卡片中快捷跳转按钮指向的下一层 `Id`。 |
| `NextActionLabel` | `string?` | `null` | 与 `NextSheetId` 配对使用的跳转按钮文案。 |
| `Description` | `string?` | `null` | 页眉下方居中展示的可选描述行（同步作为无障碍帮助文本）。 |
| `BackLabel` | `string?` | `null` | 从本层打开的子面板返回按钮上显示的短标签（为 `null` 时使用 `Title`）。 |
| `IsDismissible` | `bool` | `true` | 是否允许向下拖拽或甩动关闭（设为 `false` 时拖拽会回弹，但按钮、`Escape` 与遮罩仍可关闭）。 |
| `Content` | `Node?` | `null` | 渲染在可滚动正文区域内的静态内容节点。 |
| `ContentBuilder` | `Func<SheetStackContext, Node>?` | `null` | 接收 `SheetStackContext` 动态构建正文的回调。 |
| `Footer` | `Node?` | `null` | 固定在正文下方且右对齐的静态底栏内容节点。 |
| `FooterBuilder` | `Func<SheetStackContext, Node>?` | `null` | 接收 `SheetStackContext` 动态构建底栏的回调。 |

## 相关组件

- [Bottom sheet](/arc/bottom-sheet)：支持多档高度停靠点的独立底部抽屉。
- [Dialog](/arc/dialog)：用于单层确认与表单录入的模态对话框。
- [Drawer](/arc/drawer)：适用于多级导航或详情检查器的侧滑面板。
- [Control center](/arc/control-center)：带单层内嵌详情的紧凑快捷设置面板。
- [Wallet stack](/arc/wallet-stack)：多张真实材质支付卡的垂直叠放卡包。

## 源码

- `src/AwA.Arc.Special.Surfaces/Surfaces/SheetStack.cs`
- NuGet 包：`AwAUI.Arc.Special`
