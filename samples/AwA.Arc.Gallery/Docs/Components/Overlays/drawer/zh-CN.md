---
title: "抽屉"
summary: "从视口边缘滑入的模态面板，支持 Left、Right、Top 与 Bottom 四个停靠方向。"
---

<Demo name="Preview" />

## 何时使用

`Drawer` 从视口的任意一条边缘滑入，并在轻度遮罩后方保留部分页面上下文可见。它非常适用于与当前视图紧密相关的次要工作流——例如筛选列表、查看单条记录详情或编辑选中项属性——让用户在操作后无缝回到原页面位置。

- **管理后台列表筛选**：在右侧（`DrawerSide.Right`）展开状态、日期范围与负责人筛选面板，同时保留左侧表格数据可见。
- **订单或发票详情检视**：点击表格行后在侧边抽屉中查看明细条目、付款记录与备注，关闭即可继续浏览下一行。
- **上下文编辑面板**：在画布或目录页面一侧展开配置编辑器，无需跳转路由。
- **对话框容纳不下的长表单**：承载多区块输入或需要纵向滚动的较长配置流。

## 何时不用

- **居中阻断式的简短确认**（如删除工作区）：请使用 [Dialog](/arc/dialog)，把后果说明与按钮集中在视野中心。
- **需要多档高度停靠与拖动把手的移动端面板**：请使用 [Bottom sheet](/arc/bottom-sheet)。
- **锚定在触发按钮旁的小型非模态浮层**：请使用 [Popover](/arc/popover)。
- **常驻页面内的视图切换或分栏布局**：请使用 [Tabs](/arc/tabs) 或 [Resizable panels](/arc/resizable-panels)。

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

<Drawer>
    <DrawerTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Secondary">打开筛选</Button>
    </DrawerTrigger>
    <DrawerContent Side="@DrawerSide.Right">
        <DrawerHeader>
            <DrawerTitle>筛选</DrawerTitle>
            <DrawerDescription>无需离开当前列表即可缩小范围。</DrawerDescription>
        </DrawerHeader>
        <Switch Label="仅显示未结发票" DefaultChecked="true" />
        <DrawerFooter>
            <DrawerClose AsChild="true">
                <Button>应用</Button>
            </DrawerClose>
        </DrawerFooter>
    </DrawerContent>
</Drawer>
```

### C# 代码用法

```csharp
using AwA.Arc;

var drawer = new Drawer
{
    Children =
    [
        new DrawerTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["打开筛选"] }],
        },
        new DrawerContent
        {
            Side = DrawerSide.Right,
            Children =
            [
                new DrawerHeader
                {
                    Children =
                    [
                        new DrawerTitle { Children = ["筛选"] },
                        new DrawerDescription { Children = ["无需离开当前列表即可缩小范围。"] },
                    ],
                },
                new Switch { Label = "仅显示未结发票", DefaultChecked = true },
                new DrawerFooter
                {
                    Children =
                    [
                        new DrawerClose
                        {
                            AsChild = true,
                            Children = [new Button { Children = ["应用"] }],
                        },
                    ],
                },
            ],
        },
    ],
};
```

## 示例

### 停靠方向

通过 `DrawerContent.Side` 将抽屉停靠在视口四条边缘中的任意一侧：`Right`、`Left`、`Top` 或 `Bottom`。

<Demo name="Sides" />

## 结构与状态

1. **`Drawer`**：根状态容器，管理 `Open` / `DefaultOpen`、`OpenChanged` / `OnOpenChange` 与 `Modal` 焦点捕获。
2. **`DrawerTrigger` / `DrawerClose`**：打开或关闭所属抽屉（设置 `AsChild="true"` 可直接将交互属性合并到子 `Button`）。
3. **`DrawerContent`**：通过 Portal 渲染背景遮罩（`bg-scrim`）与边缘面板（`bg-surface-raised`、`p-6`、`shadow-floating`、内侧 `22 px` 圆角），并通过 `data-side`（`right`、`left`、`top`、`bottom`）控制布局边线与滑入方向。内置右上角 `32 px` 圆形关闭按钮（`ShowCloseButton`、`CloseLabel`）。
4. **`DrawerHeader` / `DrawerTitle` / `DrawerDescription`**：页头容器（右侧保留 `pr-8` 避让关闭按钮）及无障碍标题与说明。
5. **`DrawerFooter`**：固定贴底的操作行（`mt-auto`），用于放置重置与确认按钮。

### 方向几何尺寸

- **`DrawerSide.Left` / `DrawerSide.Right`**：占满全高（`h-full`），宽度为 `w-3/4` 且最大 `min(480px, calc(100vw - 1rem))`，内侧圆角为 `22 px`（`rounded-r-[22px]` 或 `rounded-l-[22px]`）。
- **`DrawerSide.Top` / `DrawerSide.Bottom`**：占满全宽（`w-full`），高度上限 `min(512px, 85vh)`，内侧圆角为 `22 px`（`rounded-b-[22px]` 或 `rounded-t-[22px]`）。

### 最佳实践

- **保持边缘语义一致**：常规的筛选与记录详情使用 `Right`，目录或前置条件面板使用 `Left`，顶部通知或底部日志流分别使用 `Top` / `Bottom`。
- **保持标题与说明简练**：例如“筛选”或“INV-2041”，帮助屏幕阅读器迅速传达抽屉上下文。
- **保护未保存的修改**：存在未提交变更时，通过 `DrawerContent` 的 `OnEscapeKeyDown` 或 `OnPointerDownOutside` 拦截误关闭。

### 设计令牌

组件及样式表引用的主题令牌包括：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 遵循 `ArcThemeManager.MotionLevel`：**Full** 根据 `data-side` 方向播放边缘滑入/滑出动画（`animate-arc-drawer-in` / `animate-arc-drawer-out`）与遮罩淡入淡出（`animate-arc-backdrop-in` / `animate-arc-backdrop-out`）；**Reduced** 退化为无平移动作的短时淡入淡出；**Off** 立即完成切换。

## 无障碍与键盘

- 当 `Modal` 为 `true`（默认）时，屏蔽抽屉外部指针交互并将键盘焦点锁定在 `DrawerContent` 内。
- 打开时自动聚焦抽屉内部元素（可通过 `OnOpenAutoFocus` 自定义），关闭时把焦点归还给 `DrawerTrigger`（可通过 `OnCloseAutoFocus` 自定义）。
- **ARIA 属性**：底层由 `AwAUI.Controls.Primitives.Dialog` 提供模态语义并关联标题与说明；内置关闭按钮带有 `aria-label`（默认为 `CloseLabel = "Close"`）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在抽屉内部可交互控件之间循环切换焦点。 |
| `Enter` / `Space` | 激活当前聚焦的按钮、`DrawerTrigger` 或 `DrawerClose`。 |
| `Escape` | 关闭抽屉（除非被 `OnEscapeKeyDown` 拦截取消）。 |

## API 参考

### `Drawer`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | 非受控模式下的初始打开状态。 |
| `Modal` | `bool` | `true` | 为 `true` 时锁定背景指针事件并捕获键盘焦点。 |
| `Open` | `bool?` | `null` | 受控打开状态；搭配 `OpenChanged` 保持状态同步。 |
| `OnOpenChange` | `Action<bool>?` | `null` | 打开状态变化时触发的回调。 |
| `OpenChanged` | `Action<bool>?` | `null` | 打开状态变化时触发的回调。 |
| `Children` | `NodeList?` | `null` | 子组件（`DrawerTrigger`、`DrawerContent`）。 |

### `DrawerContent`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Side` | `DrawerSide` | `DrawerSide.Right` | 面板滑入的视口边缘（`Right`、`Left`、`Top`、`Bottom`）。 |
| `ShowCloseButton` | `bool` | `true` | 是否在右上角渲染内置 32 px 关闭按钮。 |
| `CloseLabel` | `string` | `"Close"` | 内置关闭按钮的 `aria-label` 文本。 |
| `ZOrder` | `int` | `0` | Portal 层级顺序覆盖值。 |
| `OnOpenAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | 打开时拦截或自定义自动聚焦目标。 |
| `OnCloseAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | 关闭时拦截或自定义焦点归还目标。 |
| `OnEscapeKeyDown` | `Action<DismissableLayerEvent<Element>>?` | `null` | 按下 `Escape` 时触发；调用 `PreventDefault()` 可取消关闭。 |
| `OnPointerDownOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | 在抽屉表面外按下指针时触发。 |
| `OnFocusOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | 焦点移出抽屉表面时触发。 |
| `OnInteractOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | 在抽屉外部发生指针或焦点交互时触发。 |
| `Class` | `string?` | `null` | 合并到抽屉表面的额外 Tailwind/Arc 工具类。 |
| `Children` | `NodeList?` | `null` | 抽屉页头、正文与页脚内容。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至内容元素的其余未匹配属性。 |

### `DrawerTrigger`、`DrawerClose`、`DrawerHeader`、`DrawerTitle`、`DrawerDescription`、`DrawerFooter`

| 组件 | 核心属性 | 说明 |
| --- | --- | --- |
| `DrawerTrigger` / `DrawerClose` | `AsChild` (`bool`)、`Class`、`Children`、`Rest` | 打开或关闭所属 `Drawer`；包装 Arc `Button` 时建议设置 `AsChild="true"`。 |
| `DrawerHeader` / `DrawerFooter` | `Class`、`Children`、`Rest` | 页头排版栈（预留关闭按钮右侧空间）与贴底操作行（`mt-auto`）。 |
| `DrawerTitle` / `DrawerDescription` | `Class`、`Children`、`Rest` | 与抽屉表面自动关联的无障碍标题与次级说明文本。 |

## 配套类型

### `DrawerSide`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Right` | `0` | 从视口右侧边缘滑入（默认）。 |
| `Left` | `1` | 从视口左侧边缘滑入。 |
| `Top` | `2` | 从视口顶部边缘向下滑入。 |
| `Bottom` | `3` | 从视口底部边缘向上滑入。 |

## 相关组件

- [Dialog](/arc/dialog)：居中模态对话框，带遮罩背板、Arc 表面圆角与弹簧入场。
- [Bottom sheet](/arc/bottom-sheet)：底部停靠模态面板，支持拖动手柄与遮罩关闭。
- [Popover](/arc/popover)：锚定在触发元素旁的轻量浮层，支持碰撞翻转与方向性弹出动画。
- [Resizable panels](/arc/resizable-panels)：直接在页面布局中常驻并支持拖拽调整尺寸的分栏面板。
- [Tabs](/arc/tabs)：用于无需弹出层即可原地切换的页面分区。

## 源码

- `src/AwA.Arc.Primitives/Overlays/Drawer.cs`
- NuGet 包：`AwAUI.Arc`
