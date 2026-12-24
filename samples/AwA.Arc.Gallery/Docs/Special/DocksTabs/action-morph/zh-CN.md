---
title: "动作变形按钮"
summary: "固定在角落的 56 × 56 快速录入按钮：点击后同一表面先弹簧展开为 256 px 动作菜单，选中一项后顺势变形为 320 px 内嵌输入表单，提交成功后缩回按钮并描出成功对勾。"
---

<Demo name="ActionMorph" />

## 何时使用

`ActionMorph` 将两到四种高频新建操作（例如待办、随手记或日程）收进页面角落的一枚 56 × 56 圆形按钮之后。按下它不会弹出遮挡全屏的独立对话框，而是由按钮自身弹簧展开成 `256 px` 宽的快捷菜单；选定任意操作后，同一块表面进一步变形为 `320 px` 宽的内嵌表单，包含标题、单行或多行输入框、可选的滑动单选组与提交按钮。在“返回”、收起或点击外部时，每个操作已填写的草稿都会各自保留；`SubmitHandler` 保存成功后，表单收拢回按钮，填充成功色并一笔描出对勾，随后在 `ResetAfter`（默认 `1600 ms`）后恢复为 `+`。

- **列表旁的随手新建**：在保持当前待办或日程列表可见的同时快速追加新条目。
- **两到四种常用新建类型**：用户每天高频录入、需要始终保持一步可达的角落入口。
- **空间紧凑或移动端视口**：从角落直接长出的内嵌表单比传统模态弹窗更节省视口空间。

## 何时不用

- **包含多个字段的复杂表单**：需要多项输入或分步校验时，请使用 [Dialog](/arc/dialog) 或 [Drawer](/arc/drawer)。
- **无需输入文本的即时命令**：直接执行、不需要输入框的动作请使用 [Dropdown menu](/arc/dropdown-menu) 或 [Orbit menu](/arc/orbit-menu)。
- **单按钮保存现有页面内容**：如果页面中已有表单，只需按钮表达忙碌与完成状态，请使用 [Action button](/arc/action-button)。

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

<ActionMorph Label="新建"
             Corner="ActionMorphCorner.End"
             Actions="@(new ActionMorphAction[]
             {
                 new()
                 {
                     Id = "todo",
                     Label = "待办",
                     Description = "记录一项待办事项",
                     Glyph = ArcIcons.ListTodo,
                     Shortcut = "d",
                     Title = "新建待办",
                     Placeholder = "需要完成什么？",
                     ChoicesLabel = "时间",
                     Choices = ["今天", "本周", "以后"],
                     DefaultChoice = "今天",
                     SubmitLabel = "添加待办",
                     SuccessLabel = "已添加待办"
                 },
                 new()
                 {
                     Id = "note",
                     Label = "笔记",
                     Glyph = ArcIcons.FileText,
                     Shortcut = "n",
                     Title = "新建笔记",
                     IsMultiline = true,
                     SubmitLabel = "保存笔记",
                     SuccessLabel = "已保存笔记"
                 }
             })" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var morph = new ActionMorph
{
    Label = "新建",
    Corner = ActionMorphCorner.End,
    ResetAfter = TimeSpan.FromMilliseconds(1800),
    SubmitHandler = async (submission, ct) =>
    {
        await SaveEntryAsync(submission.Action.Id, submission.Text, submission.Choice, ct);
    },
    OnSubmit = submission => Console.WriteLine($"已保存 {submission.Action.Id}: {submission.Text}"),
};
```

### 异步提交、校验与命令式控制

- **`SubmitHandler`**：接收 `Func<ActionMorphSubmission, CancellationToken, Task>`。异步执行期间提交按钮切换为旋转加载圈与 `BusyLabel`，输入框变为只读，点返回或收起会自动取消 `CancellationToken`；若任务抛出异常，表单保持打开并保留草稿，展示 `ErrorMessage` 且输入框横向轻晃提示。
- **空内容校验**：提交空白文本时，输入框标记 `aria-invalid="true"`、执行刚性弹簧横向震动，并显示当前动作的 `EmptyHint`（未设置时回退到组件自身的 `EmptyHint`）；继续输入会自动清除错误提示。
- **角落与锚点定位**：`Corner` 默认为 `ActionMorphCorner.End`（右下角，向上向左展开）；设为 `ActionMorphCorner.Start` 则位于左下角并向上向右展开，也可通过 `Anchor` 显式指定任意四角或居中对齐方式。
- **命令式方法**：除受控双向 `IsExpanded` / `OnExpandedChange` 外，还可通过 `Expand()`、`Collapse()`、`OpenComposer(actionOrIndex)` 与 `Back()` 控制视图流转。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 三个视图面（`Button`、`Menu`、`Composer`）常驻在同一表面容器内，宽高、圆角、背景填充、细描边与阴影高度通过 `DrawingSurface` 与 `SetStyleOverride` 平滑变形，每帧零 DOM 重建（展开使用 `0.46 s` `GrowSpring`，收起使用 `0.38 s` `FoldSpring`）。
- 切换视图时新面从 `4 px` 模糊中淡入：按钮与面板之间从角落 90% 缩放展开，菜单与表单之间按前进/返回方向水平推拉；菜单项按 35 ms 错峰上浮并配有滑动高亮底板，单选组配有滑动胶囊滑块。
- 提交成功后表单收缩回成功色圆形按钮并一笔描出对勾，等待 `ResetAfter` 后淡出并旋回 `+`。
- 遵循 `ArcThemeManager.MotionLevel`（或单实例 `MotionLevel`）：**Full** 播放全套变形弹簧、模糊切换、报错震动与描边对勾；**Reduced** 以 `100–160 ms` 淡入淡出代替位移、缩放、模糊与震动；**Off** 立即切换。

| 变化 | Full | Reduced | Off |
| --- | --- | --- | --- |
| 表面尺寸与圆角 | 变形弹簧（`0.46 s` / `0.38 s`） | 直接跳至目标尺寸 | 立即到位 |
| 视图面切换 | 淡入、模糊与角落缩放或横向滑入 | `100–160 ms` 透明度交叉淡化 | 立即切换 |
| 菜单行进场 | `35 ms` 错峰上浮 | 同时出现 | 同时出现 |
| 空提交 / 报错震动 | 刚性横向轻晃 | 无 | 无 |
| 成功对勾 | 渐进式矢量描边 | 淡入显示 | 立即显示 |

## 无障碍与键盘

- 触发按钮以 `Label` 作为 `aria-label`（提交成功后附加 `SuccessLabel`），声明 `aria-haspopup="menu"` 与 `aria-expanded`，并配套隐藏礼貌型实时区域（`aria-live="polite"`）播报成功与失败状态。
- 菜单容器使用 `role="menu"` 与 `role="menuitem"`；表单容器使用 `role="group"`，输入框带有 `aria-label` 并在校验失败时设置 `aria-invalid="true"`，单选组暴露 `role="radiogroup"` 与 `role="radio"` / `aria-checked`。
- 切换到新视图面时焦点会自动进入首个交互项（菜单首行或表单输入框），收起回到按钮时焦点自动归还触发按钮。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| 触发按钮上的 `Enter` / `Space` | 展开菜单并将焦点移至第一个动作行。 |
| 菜单中的 `ArrowUp` / `ArrowDown` | 在各动作行间上下移动，到达首尾时循环。 |
| 菜单中的 `Home` / `End` | 跳到第一行或最后一行动作。 |
| 菜单中按下动作的 `Shortcut` 字母 | 直接进入该动作对应的输入表单。 |
| 单行输入框中的 `Enter` | 提交表单。 |
| 多行输入框中的 `Ctrl+Enter` / `Cmd+Enter` | 提交表单（单按 `Enter` 换行）。 |
| 单选组中的 `ArrowLeft` / `ArrowRight` | 切换到上一个或下一个单选项。 |
| `Escape` | 返回上一层级（`Composer` → `Menu` → `Button`）。 |

## 响应式表现

- 折叠状态下组件在文档流中仅占用 `56 × 56 px`；展开后的菜单（`256 px`）与表单（`320 px`）均自动限制不超过 `视口宽度 - 32 px`，确保 `320 px` 窄屏手机也能完整显示。
- 悬停高亮仅响应鼠标和手写笔指针，触摸点击不会残留悬停态。

## API 参考

`ActionMorph` 的公开属性、回调与状态属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Actions` | `IReadOnlyList<ActionMorphAction>?` | `null` | 渲染为菜单行的快捷动作集合；为 null 或空时使用内置 3 项规划动作。 |
| `Label` | `string` | `"Create"` | 触发按钮的无障碍名称及菜单标题。 |
| `Corner` | `ActionMorphCorner` | `ActionMorphCorner.End` | 按钮所在的底部角落（`End` 为右下角，`Start` 为左下角）。 |
| `Anchor` | `ActionMorphAnchor` | `ActionMorphAnchor.Auto` | 可选的显式展开锚点，优先级高于 `Corner`。 |
| `ResetAfterMs` | `int` | `1600` | 提交成功后对勾停留在按钮上的毫秒数，超时后恢复为 `+`。 |
| `ResetAfter` | `TimeSpan?` | `null` | `ResetAfterMs` 的 `TimeSpan` 类型覆盖项。 |
| `SubmitHandler` | `Func<ActionMorphSubmission, CancellationToken, Task>?` | `null` | 可选的异步保存处理委托；抛出异常时保留草稿并震动展示 `ErrorMessage`。 |
| `IsExpanded` | `bool?` | `null` | 可选的受控展开状态（为 true 时处于 `Menu` 或 `Composer`，false 时折叠为 `Button`）。 |
| `CloseLabel` | `string` | `"Close"` | 菜单与表单右上角关闭按钮的无障碍名称。 |
| `BackLabel` | `string` | `"Back"` | 表单左上角返回按钮的无障碍名称。 |
| `BusyLabel` | `string` | `"Saving"` | `SubmitHandler` 运行期间显示在加载圈旁的文案。 |
| `ErrorMessage` | `string` | `"Not saved. Try again."` | `SubmitHandler` 抛出异常时在输入框下方显示的错误提示。 |
| `EmptyHint` | `string` | `"Write something first"` | 空输入提交且对应动作未设置 `EmptyHint` 时的兜底校验提示。 |
| `CloseOnOutsideClick` | `bool` | `true` | 点击展开表面以外区域时是否自动折叠回按钮。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选单实例动效等级覆盖。 |
| `OnSubmit` | `Action<ActionMorphSubmission>?` | `null` | 提交被接受后调用的回调。 |
| `OnExpandedChange` | `Action<bool>?` | `null` | 展开或折叠状态改变时调用（展开传 `true`，折叠传 `false`）。 |
| `OnExpanded` | `Action?` | `null` | 表面从按钮展开时调用。 |
| `OnCollapsed` | `Action?` | `null` | 表面折叠回按钮时调用。 |
| `OnReady` | `Action<ActionMorph>?` | `null` | 组件挂载完成时传入实例的可选回调。 |
| `View` | `ActionMorphView` | `—` | 当前展示的视图面（`Button`、`Menu` 或 `Composer`，只读）。 |
| `CurrentAction` | `ActionMorphAction?` | `—` | 当前打开的表单所属动作，未处于表单面时为 `null`（只读）。 |
| `IsSubmitting` | `bool` | `—` | 异步 `SubmitHandler` 是否正在执行（只读）。 |
| `IsSuccess` | `bool` | `—` | 当前按钮是否正处于提交成功后的对勾状态（只读）。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性集合。 |

## 配套类型

### `ActionMorphAction`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 用于业务侧区分提交来源的动作标识符。 |
| `Label` | `string` | `""` | 菜单行显示的主标题。 |
| `Description` | `string?` | `null` | 可选的菜单行副标题说明。 |
| `Glyph` | `SvgDocument?` | `null` | 可选的 24 × 24 描边矢量图标。 |
| `Shortcut` | `string?` | `null` | 可选的单字母快捷键提示徽章及菜单键盘加速键。 |
| `Title` | `string?` | `null` | 表单标题及输入框 `aria-label`；未设置时取 `Label`。 |
| `Placeholder` | `string?` | `null` | 表单输入框的占位提示文本。 |
| `IsMultiline` | `bool` | `false` | 为 true 时渲染多行 `TextArea`，否则为单行 `Input`。 |
| `ChoicesLabel` | `string?` | `null` | 可选单选组上方标题及 `aria-label`。 |
| `Choices` | `IReadOnlyList<string>` | `[]` | 可选单选项列表，渲染为滑动胶囊单选条。 |
| `DefaultChoice` | `string?` | `null` | 默认选中的选项；未匹配时回退至 `Choices` 第一项。 |
| `SubmitLabel` | `string` | `"Save"` | 表单主提交按钮上的文案。 |
| `SuccessLabel` | `string` | `"Saved"` | 提交成功后的实时无障碍播报与按钮标签后缀。 |
| `EmptyHint` | `string?` | `null` | 该动作提交空内容时的专属校验提示。 |
| `Tag` | `object?` | `null` | 挂载在动作上的任意自定义业务载荷。 |

### `ActionMorphSubmission`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Action` | `ActionMorphAction` | `—` | 本次提交对应的 `ActionMorphAction` 实例。 |
| `Text` | `string` | `—` | 用户输入并去除首尾空白后的文本内容。 |
| `Choice` | `string?` | `—` | 所选的单选字符串；若动作未配置 `Choices` 则为 `null`。 |

### `ActionMorphCorner`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `End` | `0` | 右下角（默认）：表面向上且向左展开。 |
| `Start` | `1` | 左下角：表面向上且向右展开。 |

### `ActionMorphAnchor`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | 跟随 `Corner` 设置（`End` = 右下角，`Start` = 左下角）。 |
| `BottomRight` | `1` | 固定右下角，向上向左生长。 |
| `BottomLeft` | `2` | 固定左下角，向上向右生长。 |
| `TopRight` | `3` | 固定右上角，向下向左生长。 |
| `TopLeft` | `4` | 固定左上角，向下向右生长。 |
| `Center` | `5` | 以触发器为中心向四周对称展开。 |

### `ActionMorphView`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Button` | `0` | 折叠态 56 × 56 圆形触发按钮（显示 `+` 或成功对勾）。 |
| `Menu` | `1` | 带滑动高亮底板与快捷键徽章的快捷动作菜单面。 |
| `Composer` | `2` | 单个动作对应的内嵌输入表单面。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整表面变形弹簧、模糊切换、报错震动与描边动画。 |
| `Reduced` | `1` | 减弱动效：快速淡入淡出，禁用模糊、滑动、缩放与震动。 |
| `Off` | `2` | 关闭动效：在各视图面间立即切换。 |

## 相关组件

- [Orbit menu](/arc/orbit-menu)：沿圆弧扇形展开一步式快捷操作，无内嵌输入表单。
- [Gooey menu](/arc/gooey-menu)：以液滴融合颈桥沿直线萌发操作气泡的浮动菜单。
- [Dropdown menu](/arc/dropdown-menu)：标准的带标签下拉命令菜单。
- [Dialog](/arc/dialog)：适合多字段录入或复杂确认流程的模态对话框。

## 源码

- `src/AwA.Arc.Special.Surfaces/DocksTabs/ActionMorph.cs`
- NuGet 包：`AwAUI.Arc.Special`
