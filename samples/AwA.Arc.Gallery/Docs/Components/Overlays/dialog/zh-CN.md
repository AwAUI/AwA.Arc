---
title: "对话框"
summary: "居中模态对话层，自带遮罩背板、焦点锁定、Escape 关闭与弹簧入场动效。"
---

<Demo name="Short Form" />

## 何时使用

`Dialog` 提供居中的模态交互表面，用于需要中断当前流程、让用户在返回原页面之前明确完成决策、确认后果或填写简短表单的场景。在模态模式下打开时，它会以遮罩压暗背景、把键盘焦点锁定在对话框内部，并在关闭后把焦点归还给触发元素。

- **破坏性操作确认**：在删除项目、吊销 API 密钥或取消订阅前明确告知后果，并将 `ButtonVariant.Danger` 确认按钮与 `ButtonVariant.Secondary` 取消按钮配对排列。
- **紧凑型短表单**：重命名工作区、邀请成员或输入收款备注等少量字段场景，无需离开当前工作页面。
- **计费或政策变更确认**：在用户进入下一步操作前，确保其阅读并确认套餐变更或条款说明。
- **单面板多步引导**：在同一模态表面内更新标题、说明与表单内容，避免叠加多个对话框。

## 何时不用

- **较长的表单或需要对照列表查看的记录详情**：请使用 [Drawer](/arc/drawer)，它停靠在视口边缘，适合纵向滚动并保留底层上下文。
- **以移动端预览高度和拖动关闭为主的面板**：请使用 [Bottom sheet](/arc/bottom-sheet)。
- **不需要阻塞背景页面的轻量锚定面板**：请使用 [Popover](/arc/popover)。
- **页面内常驻提示或短暂操作反馈**：常驻提醒请使用 [Alert](/arc/alert)，自动消失的状态反馈请使用 [Toast](/arc/toast)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<Dialog>
    <DialogTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Secondary">重命名项目</Button>
    </DialogTrigger>
    <DialogContent>
        <DialogHeader>
            <DialogTitle>重命名项目</DialogTitle>
            <DialogDescription>选择一个团队成员易于识别的简短名称。</DialogDescription>
        </DialogHeader>
        <Input @bind-Value="_name" Placeholder="Atlas redesign" />
        <DialogFooter>
            <DialogClose AsChild="true">
                <Button Variant="@ButtonVariant.Secondary">取消</Button>
            </DialogClose>
            <Button @onclick="Save">保存</Button>
        </DialogFooter>
    </DialogContent>
</Dialog>
```

### C# 代码用法

```csharp
using AwA.Arc;

var dialog = new Dialog
{
    Children =
    [
        new DialogTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["重命名项目"] }],
        },
        new DialogContent
        {
            Children =
            [
                new DialogHeader
                {
                    Children =
                    [
                        new DialogTitle { Children = ["重命名项目"] },
                        new DialogDescription { Children = ["选择一个团队成员易于识别的简短名称。"] },
                    ],
                },
                new Input { Placeholder = "Atlas redesign" },
                new DialogFooter
                {
                    Children =
                    [
                        new DialogClose
                        {
                            AsChild = true,
                            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["取消"] }],
                        },
                        new Button { Children = ["保存"], OnClick = _ => Save() },
                    ],
                },
            ],
        },
    ],
};
```

## 示例

### 确认操作

针对不可逆操作，为破坏性确认按钮搭配 `ButtonVariant.Danger`，并将安全的取消按钮置于左侧。

<Demo name="Confirmation" />

## 结构与状态

`Dialog` 由一组模块化子组件组合而成：

1. **`Dialog`**：根状态容器，支持受控（`Open` + `OpenChanged` / `OnOpenChange`）与非受控（`DefaultOpen` + `DialogTrigger`）显隐，以及 `Modal` 焦点捕获。
2. **`DialogTrigger`**：包装或渲染触发元素（设置 `AsChild="true"` 可将触发属性直接合并到子 `Button`）。
3. **`DialogContent`**：通过 Portal 渲染背景遮罩（`bg-scrim`）与居中表面（默认 `max-w-[min(440px,calc(100%-2rem))]`、`rounded-surface`、`p-6`、`shadow-floating`），并内置右上角 `32 px` 圆形关闭按钮（`ShowCloseButton`、`CloseLabel`）。
4. **`DialogHeader` / `DialogTitle` / `DialogDescription`**：结构化页头栈（右侧预留 `pr-8` 避让关闭按钮），提供无障碍标题与说明语义。
5. **`DialogFooter`**：响应式底部操作行（`flex-col-reverse sm:flex-row sm:justify-end`）。
6. **`DialogClose`**：激活时关闭所属 `Dialog`。

### 受控关闭与外部交互拦截

在包含异步保存请求的表单中，建议将 `Open` 绑定到状态（`Open="@_open"` 与 `OpenChanged`），在请求成功后再关闭对话框。若要在保存期间阻止误触关闭，可在 `DialogContent` 上监听 `OnEscapeKeyDown`、`OnPointerDownOutside` 或 `OnInteractOutside`，并在繁忙状态下调用 `e.PreventDefault()`。

### 最佳实践

- **标题明确指出对象**：使用类似“删除 Atlas redesign？”的具体问句，避免笼统的“确定吗？”。
- **按钮文案使用动词加宾语**：例如“删除项目”“保存名称”，避免单独使用“确定”“是 / 否”。
- **始终提供 `DialogTitle` 与 `DialogDescription`**：确保屏幕阅读器在打开时能够准确播报模态用途。
- **避免对话框叠对话框**：多步流程可在同一个面板内切换内容，或改用 [Drawer](/arc/drawer)。

### 设计令牌

组件及样式表引用的主题令牌包括：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放遮罩淡入淡出（`animate-arc-backdrop-in` / `animate-arc-backdrop-out`）以及面板弹簧进出场动画（`animate-arc-dialog-in` / `animate-arc-dialog-out`）；**Reduced** 退化为无缩放与位移的短时淡入淡出；**Off** 立即完成切换。
- 右上角关闭按钮带有 `arc-press-96` 按压微缩放反馈。

## 无障碍与键盘

- 当 `Modal` 为 `true`（默认）时，背景指针交互会被屏蔽，键盘焦点被限制在 `DialogContent` 内部。
- 打开时自动聚焦首个可聚焦控件（可通过 `OnOpenAutoFocus` 自定义），关闭时把焦点归还给触发器（可通过 `OnCloseAutoFocus` 自定义）。
- **ARIA 属性**：底层由 `AwAUI.Controls.Primitives.Dialog` 提供模态 `dialog` 语义，自动关联 `DialogTitle` 与 `DialogDescription`，内建关闭按钮带有 `aria-label`（默认为 `CloseLabel = "Close"`）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `DialogContent` 内部的可交互控件之间向前或向后循环移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦的按钮、`DialogTrigger` 或 `DialogClose`。 |
| `Escape` | 关闭对话框（除非被 `OnEscapeKeyDown` 拦截取消）。 |

## API 参考

### `Dialog`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | 非受控模式下的初始打开状态。 |
| `Modal` | `bool` | `true` | 为 `true` 时锁定焦点并屏蔽背景元素指针交互。 |
| `Open` | `bool?` | `null` | 受控打开状态；使用 `DialogTrigger` 非受控切换时可省略。 |
| `OnOpenChange` | `Action<bool>?` | `null` | 打开状态变化时触发的回调。 |
| `OpenChanged` | `Action<bool>?` | `null` | 通过遮罩、Escape 或 `DialogClose` 开关时触发的回调。 |
| `Children` | `NodeList?` | `null` | 内部子组件（`DialogTrigger`、`DialogContent`）。 |

### `DialogContent`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ShowCloseButton` | `bool` | `true` | 是否在模态表面右上角渲染 32 px 关闭图标按钮。 |
| `CloseLabel` | `string` | `"Close"` | 内置关闭按钮的 `aria-label` 文案。 |
| `ZOrder` | `int` | `0` | Portal 层级顺序覆盖值。 |
| `OnOpenAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | 打开时拦截或自定义初始自动聚焦行为。 |
| `OnCloseAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | 关闭时拦截或自定义焦点归还行为。 |
| `OnEscapeKeyDown` | `Action<DismissableLayerEvent<Element>>?` | `null` | 按下 `Escape` 时触发；调用 `PreventDefault()` 可阻止关闭。 |
| `OnPointerDownOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | 在对话框表面外部按下指针时触发。 |
| `OnFocusOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | 焦点移出对话框表面时触发。 |
| `OnInteractOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | 在对话框外部发生指针或焦点交互时触发。 |
| `Class` | `string?` | `null` | 合并到模态表面的额外 Tailwind/Arc 工具类（如 `sm:max-w-md`）。 |
| `Children` | `NodeList?` | `null` | 对话框页头、正文与页脚内容。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至内容元素的其余未匹配属性。 |

### `DialogTrigger`、`DialogClose`、`DialogHeader`、`DialogTitle`、`DialogDescription`、`DialogFooter`

| 组件 | 核心属性 | 说明 |
| --- | --- | --- |
| `DialogTrigger` / `DialogClose` | `AsChild` (`bool`)、`Class`、`Children`、`Rest` | 打开或关闭所属 `Dialog`；包装 Arc `Button` 时建议设置 `AsChild="true"`。 |
| `DialogHeader` / `DialogFooter` | `Class`、`Children`、`Rest` | 页头排版栈（自动预留关闭按钮右侧间距）与响应式底部按钮行。 |
| `DialogTitle` / `DialogDescription` | `Class`、`Children`、`Rest` | 与对话框表面自动关联的无障碍标题与次级说明文本。 |

## 相关组件

- [Drawer](/arc/drawer)：边缘停靠滑动抽屉，支持 Left、Right、Top 与 Bottom 四个方向。
- [Bottom sheet](/arc/bottom-sheet)：底部停靠模态面板，支持拖动手柄与遮罩关闭。
- [Popover](/arc/popover)：锚定在触发元素旁的轻量浮层，支持碰撞翻转与方向性弹出动画。
- [Alert](/arc/alert)：用于页面内常驻展示的语义反馈横幅。
- [Toast](/arc/toast)：操作后自动消失的轻量状态提示。

## 源码

- `src/AwA.Arc.Primitives/Overlays/Dialog.cs`
- NuGet 包：`AwAUI.Arc`
