---
title: "Confirm popover"
summary: "锚定在触发按钮旁的紧凑确认浮层：默认聚焦取消、支持 Escape 退出、异步加载旋转器与失败抖动重试。"
---

<Demo name="ConfirmPopover" />

## 何时使用

`ConfirmPopover` 直接在用户点击操作按钮的位置弹出一条简短的确认询问——例如点击表格行的删除按钮后在旁弹出“删除这些笔记？”与**取消 / 删除**按钮。它让页面上下文保持可见，需要用户有意识地再按一次，并默认把焦点放在**取消**上（`ConfirmPopoverFocus.Cancel`），防止误按 `Enter` 造成损失。按 `Escape` 或点击外部即可安全退出并将焦点归还触发按钮；若确认需要异步请求，`ConfirmHandler` 会将确认按钮交叉淡化为 60 fps 加载旋转器并禁用取消按钮，失败时水平抖动提示用户重试。

- **删除列表或表格中的单条记录**：评论、保存的视图、文件或 API 密钥。
- **放弃未保存草稿**：在草稿自身的“放弃”按钮旁进行就地确认。
- **重要或单向的状态切换**：撤销权限、结束会话或向读者发布（可配合 `IsDestructive="false"` 或 `Tone="ConfirmPopoverTone.Accent"`）。

## 何时不用

- **操作本身可以安全撤回**：直接执行并提供[撤销提示 (Undo toast)](/arc/undo-toast)，不要用弹窗打断每位用户。
- **需要详细说明或多项选择**：请使用[对话框 (Dialog)](/arc/dialog)。
- **批量删除多条数据**：请使用[对话框 (Dialog)](/arc/dialog)明确列出影响数量。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Surfaces 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Special

<ConfirmPopover Title="确定删除这些笔记？"
                Message="所有批注与历史记录将被永久移除。"
                ConfirmText="删除"
                CancelText="取消"
                Placement="ConfirmPopoverPlacement.Bottom"
                Alignment="ConfirmPopoverAlignment.Center"
                OnConfirm="@HandleDelete">
    <Trigger>
        <Button Variant="ButtonVariant.Ghost">删除</Button>
    </Trigger>
</ConfirmPopover>
```

### C# 代码用法与异步处理

```csharp
using AwA.Arc.Special;

var confirm = new ConfirmPopover
{
    TriggerText = "吊销密钥",
    Title = "吊销此 API 密钥？",
    Message = "使用该密钥的请求将立即失效。",
    ConfirmText = "吊销",
    Tone = ConfirmPopoverTone.Destructive,
    InitialFocus = ConfirmPopoverFocus.Cancel,
    ConfirmHandler = async () =>
    {
        var ok = await apiClient.RevokeKeyAsync(keyId);
        return ok;
    },
    OnCancelled = e => logger.Info($"Dismissed via {e.Reason}"),
};
```

### 语义色调、口令确认与异步调用 `ConfirmAsync()`

- **语义色调**：`IsDestructive="true"`（默认）为图标徽章和确认按钮应用危险色；设为 `false` 或显式设置 `Tone`（`Destructive`、`Accent`、`Warning`、`Neutral`）即可用于发布、警告或中性确认。将 `Icon` 设为 `null` 可隐藏 32 px 圆形徽章。
- **输入确认短语**：配置 `RequireConfirmationText`（及可选 `ConfirmationPlaceholder`），要求用户输入匹配短语后才允许确认；未匹配时点击确认会触发水平抖动并聚焦输入框。
- **可等待调用**：通过 `OnReady` 获取组件实例并调用 `await confirm.ConfirmAsync()`，在确认后返回 `true`，取消或关闭时返回 `false`。

## 结构与状态

1. **触发按钮**（`Trigger` 或内置 `TriggerText` 按钮）：留在原位并维护 `aria-expanded` 与 `aria-haspopup`。
2. **浮层表面与指向箭头**：统一的 `DrawingSurface` 浮动表面（`SurfaceRaised`、1 px `Border`、`ShadowFloating`），自带朝向触发器的指向箭头（`ShowArrow="true"`）。
3. **语义徽章**（`Icon`）：32 px 淡底色圆形内嵌 16 px 图标（默认 `ArcIcons.TriangleAlert`），确认完成时过渡为对勾。
4. **问题与后果说明**（`Title` 与 `Message`）：中等字重标题配次要文字说明，在 272 px 宽度内自动换行。
5. **操作按钮行**：**取消**（`CancelText`）与**确认**（`ConfirmText`，`IsBusy` 期间交叉淡化为 60 fps 旋转器）。

### 位置摆放与视口翻转

`Placement`（`Bottom`、`Top`、`Left`、`Right`）与 `Alignment`（`Start`、`Center`、`End`）决定浮层距离触发边缘 `Offset` px（默认 6 px）的位置；靠近视口边缘空间不足时会自动翻转到对侧并限制箭头位置（可通过 `ActualPlacement` 读取）。

### 内容准则

针对具体对象提问，并在确认按钮上明确写出动作名称（如 `Title="确定删除这些笔记？"`、`ConfirmText="删除"`、`Message="所有人均将无法访问。"`），避免模糊的“确定吗？”与“确定”。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-btn-px-sm`, `--arc-control-sm`, `--arc-danger-disabled`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **弹出与收起**：从朝向触发器偏移 5 px、97% 缩放处沿 580 ms 弹簧展开并伴随 160 ms 淡入（`transform-origin` 对齐箭头尖端），退出时以半程位移和 98% 缩放在 160 ms 内收起，中途打断时保留速度。
- **异步加载与失败抖动**：`ConfirmHandler` 执行期间，确认文本交叉淡化为 `DrawingSurface` 绘制的 60 fps 旋转器；返回 `false` 或抛出异常时触发水平重试抖动（`ShakeX`）并保持打开。
- 遵循 `ArcThemeManager.MotionLevel`（及 `MotionLevelOverride`）：**Full** 播放弹簧位移、缩放、旋转器与抖动；**Reduced** 退化为 120 ms 纯淡入淡出；**Off** 立即显示与关闭。全程零 DOM 重建。

## 无障碍与键盘

- 展开后焦点锁定在浮层内并依据 `InitialFocus` 落到 `Cancel`（默认）或 `Confirm`；浮层面板通过 `aria-labelledby` 关联 `Title`、通过 `aria-describedby` 关联 `Message`，执行异步确认时按钮声明 `aria-busy`。
- 通过 `Escape` 或按钮关闭时将焦点归还触发元素，键盘触发时会保留清晰的焦点环；点击外部关闭则归还而不显示焦点环。

| 按键 | 操作 |
| --- | --- |
| `Enter` / `Space`（在触发器上） | 打开确认浮层 |
| `Tab` / `Shift+Tab` | 在浮层内循环移动焦点（确认输入框、取消、确认） |
| `ArrowLeft` / `ArrowRight` | 在取消与确认按钮之间快速切换焦点 |
| `Enter` / `Space` | 激活当前聚焦的按钮 |
| `Escape` | 取消确认（`ConfirmPopoverDismissReason.Escape`）并将焦点归还触发器 |

## API 参考

`ConfirmPopover` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Alignment` | `ConfirmPopoverAlignment` | `ConfirmPopoverAlignment.Center` | 沿触发边缘的对齐方式（`Start`、`Center`、`End`）。 |
| `CancelText` | `string` | `"Cancel"` | 取消按钮文本。 |
| `Command` | `ICommand?` | `null` | 确认成功后执行的可选 `ICommand`。 |
| `CommandParameter` | `object?` | `null` | 传递给 `Command` 的参数。 |
| `ConfirmText` | `string` | `"Delete"` | 确认按钮动词文本（如 `"Delete"`、`"Publish"`、`"Revoke"`）。 |
| `ConfirmationPlaceholder` | `string?` | `null` | 需要输入确认短语时输入框的占位提示文本。 |
| `Icon` | `SvgDocument?` | `ArcIcons.TriangleAlert` | 问题旁的语义图标；设为 `null` 可隐藏图标徽章。 |
| `InitialFocus` | `ConfirmPopoverFocus` | `ConfirmPopoverFocus.Cancel` | 打开浮层时初始获得焦点的按钮。 |
| `IsDestructive` | `bool` | `true` | 为 `true` 时使用危险色令牌，为 `false` 时使用强调色（未显式设置 `Tone` 时生效）。 |
| `IsOpen` | `bool?` | `null` | 受控展开状态；为 `null` 时由组件自行管理。 |
| `Message` | `string?` | `"All environments, deployments, and logs will be permanently removed."` | 可选后果说明文案；为 `null` 或空字符串时隐藏。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选实例级动效等级覆盖。 |
| `Offset` | `double` | `6` | 触发边缘与浮层/箭头尖端之间的逻辑像素间距。 |
| `Placement` | `ConfirmPopoverPlacement` | `ConfirmPopoverPlacement.Bottom` | 首选弹出方向（靠近视口边缘时自动翻转）。 |
| `RequireConfirmationText` | `string?` | `null` | 可选需要用户准确输入才能允许确认的短语。 |
| `ShowArrow` | `bool` | `true` | 是否绘制朝向触发按钮的一体式指向箭头。 |
| `Title` | `string` | `"Delete this project?"` | 简短具体的确认问题文本。 |
| `Tone` | `ConfirmPopoverTone?` | `null` | 显式语义色调，优先级高于 `IsDestructive`。 |
| `TriggerText` | `string` | `"Delete project"` | 未提供自定义 `Trigger` 时内置触发按钮的标签文本。 |
| `ZOrder` | `int` | `60` | 浮层 Portal 的层级覆盖值。 |
| `Trigger` | `Node?` | `null` | 锚定浮层的自定义触发元素。 |
| `ConfirmHandler` | `Func<Task<bool>>?` | `null` | 确认时执行的异步任务；返回 `true` 关闭并确认，返回 `false` 或抛异常则抖动并保持打开。 |
| `OnCancel` | `Action?` | `null` | 取消或关闭时触发。 |
| `OnCancelled` | `Action<ConfirmPopoverCancelledEventArgs>?` | `null` | 携带 `ConfirmPopoverDismissReason` 的详细取消回调。 |
| `OnConfirm` | `Action?` | `null` | 确认成功时触发。 |
| `OnOpenChanged` | `Action<bool>?` | `null` | 展开状态变更时触发。 |
| `OnReady` | `Action<ConfirmPopover>?` | `null` | 挂载后触发，可用于调用 `Open()`、`Close()`、`Cancel()`、`Confirm()` 或 `ConfirmAsync()`。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 CSS 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `ActualPlacement` | `ConfirmPopoverPlacement` | `只读` | 经过视口边界翻转后的实际放置方向。 |
| `IsBusy` | `bool` | `只读` | `ConfirmHandler` 执行期间为 `true`。 |
| `IsOpenState` | `bool` | `只读` | 当前逻辑打开状态。 |
| `LastResult` | `string?` | `只读` | 最近一次结果（`"Confirmed"`、`"Cancelled"` 或 `null`）。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 580 ms 弹出弹簧位移缩放、旋转器淡化与错误抖动。 |
| `Reduced` | `1` | 无位移缩放的短时淡入淡出。 |
| `Off` | `2` | 关闭动效：立即打开与关闭。 |

### `ConfirmPopoverAlignment` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Start` | `0` | 与触发器边缘起始端（左侧或顶部）对齐。 |
| `Center` | `1` | 沿触发器边缘居中对齐。 |
| `End` | `2` | 与触发器边缘末端（右侧或底部）对齐。 |

### `ConfirmPopoverCancelledEventArgs` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Reason` | `ConfirmPopoverDismissReason` | `—` | 浮层未确认而关闭的原因（`Programmatic`、`Escape` 或 `PressOutside`）。 |

### `ConfirmPopoverDismissReason` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Programmatic` | `0` | 通过取消按钮、触发器开关或 `Close()` / `Cancel()` 关闭。 |
| `Escape` | `1` | 按下 `Escape` 键关闭。 |
| `PressOutside` | `2` | 在浮层与触发器外部点击或移出焦点后关闭。 |

### `ConfirmPopoverFocus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Cancel` | `0` | 默认聚焦取消按钮，防止误按 `Enter` 直接执行危险操作。 |
| `Confirm` | `1` | 打开时直接聚焦确认按钮，适用于低风险或易恢复的确认。 |

### `ConfirmPopoverPlacement` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Bottom` | `0` | 置于触发器下方（空间不足时自动翻至上方）。 |
| `Top` | `1` | 置于触发器上方（空间不足时自动翻至下方）。 |
| `Left` | `2` | 置于触发器左侧（空间不足时自动翻至右侧）。 |
| `Right` | `3` | 置于触发器右侧（空间不足时自动翻至左侧）。 |

### `ConfirmPopoverTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Destructive` | `0` | 危险破坏性操作，使用 Arc Danger 色板。 |
| `Accent` | `1` | 非破坏性正向确认操作，使用 Arc Accent 色板。 |
| `Warning` | `2` | 警示性操作，使用 Arc Warning 色板。 |
| `Neutral` | `3` | 中性确认，使用柔和表面与前景色令牌。 |

## 相关组件

- [撤销提示 (Undo toast)](/arc/undo-toast)：带倒计时圆环与撤销快捷键的轻量撤回提示条。
- [对话框 (Dialog)](/arc/dialog)：用于多选一、详细信息说明或高影响决策的模态对话框。
- [弹出层 (Popover)](/arc/popover)：通用锚定浮动面板。
- [长按确认 (Hold to confirm)](/arc/hold-to-confirm)：无需弹出浮层的长按确认按钮。

## 源码

- `src/AwA.Arc.Special.Surfaces/Overlays/ConfirmPopover.cs`
- NuGet 包：`AwAUI.Arc.Special`
