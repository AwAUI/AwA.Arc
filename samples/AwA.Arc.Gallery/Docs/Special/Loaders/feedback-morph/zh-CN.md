---
title: "反馈变形"
summary: "由触发胶囊弹性展开为包含心情表情与留言输入框的小型表单，提交后收拢为自动绘制对勾的致谢胶囊，全程保持同一连续形状。"
---

<Demo name="FeedbackMorph" />

## 何时使用

`FeedbackMorph` 让用户在当前上下文中就地提交反馈，无需跳转页面或打断任务。页面角落放置一枚带对话气泡的小胶囊，点击后弹簧展开为 352 px 面板：顶部提问、居中向两侧扇形展开的五个心情表情及滑动圆形高亮、随表情切换占位提示与滚动剩余字数的留言框，以及发送按钮。异步提交期间按钮旋转等待，完成后收缩为自绘圆环与对勾的致谢胶囊，停留片刻后再折回触发按钮。

- **页面或功能更新的上下文反馈**：如更新日志条目、新上线界面或文档文章底部。
- **表情打分加可选留言**：五级表情已能传达情绪，文字说明可写可不写。
- **任务完成后的轻量满意度收集**：比弹出整页问卷更自然、侵入性更低。

## 何时不用

- **需要联系方式、附件或必填校验的结构化表单**：请使用 [对话框](/arc/dialog)。
- **仅需单独的星级或数值评分**：请使用 [评分](/arc/rating)。
- **通用锚定浮层或快捷操作菜单**：请使用 [气泡卡片](/arc/popover) 或 [操作变形](/arc/action-morph)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与特殊动效控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

设置 `Title` 并提供 `SubmitHandler`（`Func<FeedbackMorphSubmission, CancellationToken, Task>?`）。任务运行期间发送按钮显示转圈与 `SendingLabel`，留言框变为只读；完成后进入致谢胶囊（`Sent`）；若抛出异常则保持面板打开并显示 `ErrorMessage` 同时保留草稿。请求途中关闭面板会自动取消 `CancellationToken`。

### 声明式 `.awaui`

```xml
@using AwA.Arc.Special

<FeedbackMorph Label="Rate this page"
               Title="How do release notes read?"
               Side="FeedbackMorphSide.Bottom"
               Align="FeedbackMorphAlign.Center"
               SubmitHandler="@SendFeedbackAsync" />
```

### 编程式 C#

```csharp
using AwA.Arc.Special;

var feedback = new FeedbackMorph
{
    Label = "Rate this page",
    Title = "Did this article help?",
    Side = FeedbackMorphSide.Bottom,
    Align = FeedbackMorphAlign.Start,
    Moods =
    [
        new("no", "Not really", 1, "What were you looking for?", FeedbackFace.Sad),
        new("some", "Somewhat", 2, "What was missing?", FeedbackFace.Neutral),
        new("yes", "Yes", 3, "Anything we should add?", FeedbackFace.Happy),
    ],
    SubmitHandler = async (submission, ct) =>
    {
        var body = JsonContent.Create(new { mood = submission.Mood, message = submission.Message });
        var response = await http.PostAsync("/api/feedback", body, ct);
        response.EnsureSuccessStatusCode();
    },
};
```

### 展开方向、自定义心情与状态

通过 `Side` 控制纵向生长方向（`Bottom` 锚定触发器顶部向下展开；`Top` 锚定底部向上展开，适合页脚按钮），通过 `Align` 控制水平对齐锚点（`Start`、`Center` 或 `End`）。组件在文档流中仅占触发胶囊本身大小，展开面板向外部溢出。

未传 `Moods` 时默认展示 5 个内置表情（`Upset` 到 `Delighted`）。传入自定义 `IReadOnlyList<FeedbackMood>` 可定制各档位标识、标签、选中后替换留言提示的 `Prompt` 或自定义 24 × 24 `GlyphPath` 描边路径。

| 状态 | 显示内容 |
| --- | --- |
| `Closed` | 触发胶囊：对话气泡图标与 `Label` |
| `Open` | 展开面板：`Title`、心情单选行、说明文字、留言框、剩余字数滚动计数器与发送按钮 |
| `Sending` | 发送按钮旋转并显示 `SendingLabel`；留言框只读，表情变淡 |
| `Sent` | 自绘对勾的致谢胶囊，显示 `SuccessLabel` 持续 `ResetAfter`（`3200 ms`）后折回 `Closed` |

未选表情且未输入有效文字时点击发送，表情行会横向轻踢并播报 `EmptyHint`。手动关闭面板会保留草稿（`CurrentMood` 与 `CurrentMessage`），发送成功后清空。通过 `OnReady` 可在代码中调用 `Open()`、`Close()`、`Submit()` 与 `ClearDraft()`。

### 内容准则

- **Label**：两三个词的轻邀请——`"Give feedback"`、`"Rate this page"`。
- **Title**：贴近当前内容的简短提问——`"How do release notes read?"`。
- **Mood prompts**：随情绪递进的追问文案（`"What went wrong?"` → `"What should we keep doing?"`）。
- **SuccessLabel**：简短真诚、单行可容纳的致谢语（`"Got it, thank you for writing"`）。

## 动效

- 单一连续表面通过 0.36 s 临界阻尼弹簧在触发胶囊、352 px 面板与致谢胶囊尺寸间变形，全程保持 20 px 圆角。
- 打开时触发文字在 100 ms 内淡出，面板自 4 px 模糊与 `0.92` 缩放变清晰，各行间隔 50 ms 依次进入，表情以 35 ms 间隔自中心向外扇形展开并滑过 48 px 圆形高亮底。
- 选中或悬停表情时激活项放大至 `1.14`（其余缩至 `0.92`），底部说明与输入框提示带轻移交叉淡变，输入文字时剩余字符数字滚轮逐位滚动。
- 提交成功时先在 280 ms 内绘出圆环，再绘出对勾，同时 `SuccessLabel` 单词以 40 ms 间隔依次升起。
- 遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：**Full** 播放完整弹簧、模糊切换、错开入场与自绘对勾；**Reduced** 以 150 ms 交叉淡变替代，无回弹、模糊、错开与轻踢；**Off** 立即切换。

## 无障碍与键盘

- 触发器为以 `Label` 命名的按钮；面板打开后触发器移出 Tab 序，面板暴露 `role="dialog"` 并以 `Title` 命名。
- 心情表情构成 `role="radiogroup"`（`aria-label` 取 `MoodsLabel`），内部每个表情为 `role="radio"` 且同步 `aria-checked`。
- 留言框使用 `Placeholder` 或所选 `FeedbackMood.Prompt`，支持 `Ctrl+Enter`（`⌘+Enter`）快捷发送。
- 内置 `aria-live="polite"` 区域实时播报 `SendingLabel`、`EmptyHint`、`ErrorMessage` 与 `SuccessLabel`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| 触发器上的 `Enter` / `Space` | 打开反馈面板并将焦点移至已选或第一个心情表情。 |
| `ArrowRight` / `ArrowDown` / `ArrowLeft` / `ArrowUp` | 在心情表情之间循环切换选择。 |
| `Home` / `End` | 选中第一个或最后一个心情表情。 |
| `Tab` / `Shift+Tab` | 在心情组、留言框、关闭按钮与发送按钮之间移动焦点。 |
| 留言框中的 `Ctrl+Enter` / `⌘+Enter` | 提交反馈。 |
| `Escape` | 将面板折回触发按钮并保留草稿。 |

## 响应式与性能说明

- 面板默认宽 352 px（窄视口下自动保留两侧 16 px 边距），所有心情表情均提供 44 px 命中热区。
- 尺寸形变、阴影插值、高亮滑动、等待转圈与对勾笔画绘制均通过 `DrawingSurface` 与 `SetStyleOverride` 直接驱动，全程零每帧 DOM 重建。

## API 参考

`FeedbackMorph` 的公开属性、回调、方法与只读状态：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `"Give feedback"` | 触发按钮文本及无障碍名称。 |
| `Title` | `string` | `"How are we doing?"` | 面板顶部标题及对话框 `aria-label`。 |
| `Moods` | `IReadOnlyList<FeedbackMood>?` | `null` | 自定义心情列表；为 `null` 时使用 5 个内置表情（`Upset`..`Delighted`）。 |
| `SelectedMood` | `FeedbackMood?` | `null` | 可选受控或初始选中的心情。 |
| `Message` | `string?` | `null` | 可选受控或初始草稿留言文本。 |
| `Placeholder` | `string` | `"Share what's on your mind"` | 未选中特定表情 `Prompt` 时留言框的占位提示。 |
| `MaxLength` | `int` | `500` | 留言最大字符数，驱动滚轮倒计时计数器。 |
| `SuccessLabel` | `string` | `"Got it, thank you for writing"` | 致谢胶囊文案及发送成功后的礼貌播报内容。 |
| `ResetAfter` | `TimeSpan?` | `null` | 致谢胶囊停留后折回的时长（为 `null` 时使用 `ResetAfterMs`）。 |
| `ResetAfterMs` | `int` | `3200` | 当 `ResetAfter` 为 `null` 时致谢胶囊显示的毫秒数。 |
| `Side` | `FeedbackMorphSide` | `FeedbackMorphSide.Bottom` | 展开方向（`Bottom` 向下或 `Top` 向上）。 |
| `Align` | `FeedbackMorphAlign` | `FeedbackMorphAlign.Center` | 相对触发器的水平锚点（`Start`、`Center`、`End`）。 |
| `IsOpen` | `bool?` | `null` | 可选受控或初始展开状态。 |
| `CloseLabel` | `string` | `"Close feedback form"` | 关闭按钮的无障碍名称。 |
| `SendLabel` | `string` | `"Send"` | 发送按钮文案。 |
| `SendingLabel` | `string` | `"Sending"` | `SubmitHandler` 运行期间发送按钮的文案并同步播报。 |
| `CaptionHint` | `string` | `"Tap the face closest to how you feel"` | 悬停或选中表情前显示在表情行下方的提示语。 |
| `EmptyHint` | `string` | `"Tap a face or add a few words"` | 空内容提交时显示并播报的提示文案。 |
| `ErrorMessage` | `string` | `"Not sent. Please try once more."` | `SubmitHandler` 失败时显示并播报的错误提示。 |
| `RemainingLabel` | `string` | `"left"` | 剩余字符数后的单位文案（如 `"480 left"`）。 |
| `MoodsLabel` | `string` | `"Mood"` | 心情单选组的无障碍名称。 |
| `CloseOnOutsideClick` | `bool` | `true` | 点击面板外部时是否自动折叠收起。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖。 |
| `SubmitHandler` | `Func<FeedbackMorphSubmission, CancellationToken, Task>?` | `null` | 异步提交处理函数；为 `null` 时直接提交成功。 |
| `OnSubmitted` | `Action<FeedbackMorphSubmission>?` | `null` | 提交成功时触发，传入心情与去首尾空白的留言。 |
| `OnSubmit` | `Action<FeedbackMood, string>?` | `null` | 兼容回调，传入 `(mood, note)`。 |
| `OnStateChanged` | `Action<FeedbackMorphState>?` | `null` | `State` 每次变化时触发。 |
| `OnStateTransition` | `Action<FeedbackMorphState, FeedbackMorphState, Exception?>?` | `null` | 状态迁移时触发，传入旧状态、新状态及异常信息。 |
| `OnSelectionChanged` | `Action<FeedbackMood?, FeedbackMood?>?` | `null` | 选中表情变更时触发，传入 `(oldMood, newMood)`。 |
| `OnMessageChanged` | `Action<string>?` | `null` | 留言草稿变更时触发。 |
| `OnOpenChanged` | `Action<bool>?` | `null` | 展开/收起状态切换时触发。 |
| `OnReady` | `Action<FeedbackMorph>?` | `null` | 组件挂载时触发，便于调用 `Open()`、`Close()`、`Submit()` 或 `ClearDraft()`。 |
| `Class` | `string?` | `null` | 合并到根节点上的 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `State` | `FeedbackMorphState` | `Closed` | 只读当前生命周期状态。 |
| `CurrentMood` | `FeedbackMood?` | `null` | 只读当前选中的心情对象。 |
| `CurrentMessage` | `string` | `""` | 只读当前草稿留言文本。 |
| `HasContent` | `bool` | `false` | 只读标记：是否已选表情或输入了非空白留言。 |
| `LastError` | `Exception?` | `null` | 只读最近一次失败的 `SubmitHandler` 异常。 |

## 配套类型

### `FeedbackMorphState`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Closed` | `0` | 收起状态：展示带气泡图标与 `Label` 的触发胶囊。 |
| `Open` | `1` | 展开状态：显示表单面板等待选择心情、填写留言或重试失败提交。 |
| `Sending` | `2` | 异步 `SubmitHandler` 执行中：发送按钮旋转且留言只读。 |
| `Submitting` | `2` | `Sending` 的别名。 |
| `Sent` | `3` | 致谢状态：显示自绘对勾与 `SuccessLabel`，随后自动折回。 |
| `Submitted` | `3` | `Sent` 的别名。 |

### `FeedbackFace`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Upset` | `0` | 皱眉与深撇嘴表情。 |
| `Sad` | `1` | 轻度不悦撇嘴表情。 |
| `Neutral` | `2` | 平嘴中性表情。 |
| `Happy` | `3` | 柔和微笑表情。 |
| `Delighted` | `4` | 弯眼大笑惊喜表情。 |

### `FeedbackMorphSide`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Bottom` | `0` | 锚定触发器上边缘，面板向下生长展开。 |
| `Top` | `1` | 锚定触发器下边缘，面板向上生长展开（适合靠近页面底部）。 |

### `FeedbackMorphAlign`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Start` | `0` | 锚定触发器左边缘，面板向右展开。 |
| `Center` | `1` | 锚定触发器中心，面板向两侧对称展开。 |
| `End` | `2` | 锚定触发器右边缘，面板向左展开。 |

### `FeedbackMood`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 提交至 `FeedbackMorphSubmission.Mood` 的标识（如 `"happy"`）。 |
| `Label` | `string` | `—` | 表情下方说明文本及单选按钮 `aria-label`。 |
| `Value` | `int` | `—` | 数值索引（`0..4` 对应 `FeedbackFace`）。 |
| `Face` | `FeedbackFace` | `—` | 当 `GlyphPath` 为 `null` 时绘制的内置表情图形。 |
| `Prompt` | `string?` | `null` | 选中该表情时替换留言框占位符的引导问题。 |
| `GlyphPath` | `string?` | `null` | 可选自定义 24 × 24 SVG 描边路径数据，替代内置表情。 |
| `Tag` | `object?` | `null` | 可选附加业务元数据。 |

### `FeedbackMorphSubmission`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Mood` | `string?` | `—` | 所选 `FeedbackMood.Id`，仅写留言未选表情时为 `null`。 |
| `MoodItem` | `FeedbackMood?` | `—` | 所选 `FeedbackMood` 记录，未选时为 `null`。 |
| `Message` | `string` | `—` | 去除首尾空白后的留言内容（选中表情时可为空字符串）。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧变形、模糊切换、错开入场与自绘对勾动画。 |
| `Reduced` | `1` | 减弱动效：150 ms 交叉淡变，无弹跳、模糊、错开与轻踢。 |
| `Off` | `2` | 关闭动效，触发器、面板与致谢胶囊立即切换。 |

## 相关组件

- [操作变形](/arc/action-morph)：由浮动按钮展开为快捷操作菜单与内联表单的控件。
- [评分](/arc/rating)：无需展开留言面板的独立星级评分控件。
- [气泡卡片](/arc/popover)：适用于承载任意锚定内容的通用浮层。
- [庆祝按钮](/arc/celebrate-button)：里程碑完成时喷射彩纸的确认按钮。

## 源码

- `src/AwA.Arc.Special.Motion/Loaders/FeedbackMorph.cs`
- NuGet 包：`AwAUI.Arc.Special`
