---
title: "立方体吉祥物"
summary: "基于真实 3D 投影与 OKLab 着色的等轴测立方体助手角色：通过明暗各异的三个面与正面表情展示 Idle、Thinking、Writing、Done 与 Error 状态。"
---

<Demo name="Interactive states & 420ms pose blending" />

## 何时使用

`CubeMascot` 是一个由真实三维数学驱动的助手角色：八个立方体顶点依次经过偏航、横滚、俯仰与固定 32 度正交相机投影，裁剪为圆角凸包轮廓；顶面、正面与背光侧面在 OKLab 色彩空间按左上光源法线着色，眼睛、眉毛与嘴巴则通过当前正面所在平面的仿射变换绘制，从而随立方体转动自然透视缩放。

- **回复标题栏与内联输入区**：在助手名称旁放置 24–40 px 的紧凑立方体，清晰表达思考、流式书写、完成或出错状态，同时不挤动周围排版。
- **几何感与工程感强的品牌界面**：当柔和团状或幽灵造型与产品视觉调性不搭时，提供利落的立体几何角色。
- **专用空状态或初始化画布**：使用 88–144 px 尺寸并开启 `ShowsGround="true"`，借助接触阴影和地面打印线条承载等待或生成过程。

## 何时不用

- **需要更柔和造型或专属“聆听”状态**：请使用 [Ghost mascot](/arc/ghost-mascot)（包含 `Listening` 姿态），或使用 [Pixel mascot](/arc/pixel-mascot) 表达像素风格。
- **需要展示步骤、工具调用与精确耗时**：请使用 [Agent status](/arc/agent-status) 或 [Tool call](/arc/tool-call)。
- **已知确定百分比的进度**：请使用 [Progress](/arc/progress)；立方体表达的是运行活跃状态，而非完成百分比。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMascotsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Special.Ai

<CubeMascot Size="32"
            Status="@_phase"
            AssistantName="Atlas"
            Announce="true" />
```

### C# 编程式用法

```csharp
@using AwA.Arc.Special.Ai

var mascot = new CubeMascot
{
    Size = 96f,
    AssistantName = "Atlas",
    Status = CubeMascotStatus.Thinking,
    Announce = true,
    OnStatusChanged = next => Log($"Mascot entered {next}"),
};

// 收到流式 token 时切换状态：
mascot.Status = CubeMascotStatus.Writing;
mascot.Status = CubeMascotStatus.Done;
```

将助手的真实生命周期映射到 `Status`：等待首个 token 时设为 `Thinking`，流式输出时设为 `Writing`，完成为 `Done`，失败为 `Error`，待命为 `Idle`。仅在展示场景中将 `Status` 留空为 `null`——此时立方体会自动循环播放五种状态，并通过 `EffectiveStatus` 与 `OnStatusChanged` 报告当前步骤。

### 结构组成

1. **圆角轮廓**：八个 3D 投影顶点构成圆角凸包轮廓，并附带顶棱高光倒角。
2. **OKLab 三面着色**：顶面、正面与侧面根据与左上光源的夹角计算明暗，转动时在感知均匀的 OKLab 空间平滑过渡。
3. **仿射投影表情**：眼睛、担忧眉形与嘴巴随当前正面的投影平面一同变形。
4. **地面图层**（`56 px` 及以上且 `ShowsGround` 为 `true`）：包含接触阴影以及 `Writing` 期间沿地面滑出的打印线条。
5. **完成闪光**：进入 `Done` 时，一颗四角星放大、旋转到位并轻柔闪烁。

## 示例

### 五种助手状态

| 状态 | 动效 | 表情 |
| --- | --- | --- |
| `Idle` | 以互不相称的正弦周期缓慢倾斜、摇摆、浮动与张望；每 2.6–4.9 秒眨眼 | 睁眼配温和微笑 |
| `Thinking` | 停顿 0.5 s 后在 0.8 s 内转动 90°，同时微微抬升并向转向倾斜 | 眼睛向上；转离面淡出，转入面淡入 |
| `Writing` | 正面向下俯倾；每 360 ms 印出一行线条并每四行点一次头 | 眼睛向下缓慢扫视 |
| `Done` | 无过冲轻沉一下后落定；四角星长大、转正并闪烁 | 开心的弯月眯眼 |
| `Error` | 在 560 ms 内衰减摇晃 3.5 次并完全静止 | 担忧眉毛与撇嘴 |

<Demo name="All five assistant states" />

### 尺寸比例与紧凑绘制（< 56px）

`Size` 设置正方形的逻辑像素宽高（默认 `96`），且所有状态之间尺寸恒定不变。低于 `56 px` 时自动切换为紧凑绘制：放大立方体在画框中的占比并加粗双眼，同时省略嘴巴、地面阴影与打印线条，保证 24–32 px 内联尺寸下依然清晰。

<Demo name="Size scale & compact drawing (< 56px)" />

### OKLab 自定义配色与减弱动效

默认情况下，`BodyColor` 跟随主题 `Accent`，`FaceColor` 跟随 `AccentForeground`。仅设置 `BodyColor` 即可在 OKLab 空间自动推导出 `TopColor` 与 `SideColor` 明暗锚点；也可分别覆盖 `TopColor`、`FrontColor`、`SideColor`、`LineColor`、`ShadowColor` 与 `SparkleColor`。在 `Reduced` 或 `Off` 动效下，所有状态以静止姿态即时切换且不运行帧循环。

<Demo name="OKLab custom palettes & reduced motion" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnReady`、`OnStatusChanged`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`CubeMascot` 通过单一保留的 `DrawingSurface` 渲染，由 `UIClock` 与 `InvalidatePaint` 驱动，每帧零 DOM 重建。当控件被隐藏或移出视口时帧循环自动暂停，恢复时从同一帧无缝接续；`Error` 姿态晃动落定后自动停止循环。开启 `EnablePointerInteraction` 时，悬停可引导轻微视线与倾角跟随，点击触发轻点下沉冲量（`TriggerTap()`）。

| 变化 | `Full`（完整） | `Reduced` / `Off`（减弱 / 关闭） |
| --- | --- | --- |
| 状态切换融合 | 从屏幕当前帧以 420 ms ease-in-out 过渡全部姿态值（进入 `Error` 为 240 ms）；转动途中切换会顺势转完 | 原地切换静止姿态 |
| `Thinking` 旋转 | 停顿 0.5 s，以三次缓入缓出在 0.8 s 内旋转 90° | 静止姿态，眼睛向上 |
| `Writing` 书写 | 每 360 ms 沿地面印出一行（持续 1.44 s），每 4 行点头一次 | 静止姿态，显示三条打印线 |
| `Done` 闪光 | 闪光 550 ms 长大并旋入后缓慢闪烁 | 静止眯眼与闪光 |
| `Error` 摇晃 | 560 ms 内摇晃 3.5 次至速度归零并停稳 | 静止担忧眉与撇嘴 |

## 无障碍与键盘

- 作为图像呈现，其无障碍名称（`SpokenName`）由 `AssistantName`、`EffectiveStatus` 与 `CubeMascotLabels` 组合而成（如 `"Atlas, thinking"`），或通过 `AccessibleName` 直接覆盖。
- 同一视图中最多为承载主状态的那个吉祥物开启 `Announce="true"`（`aria-live="polite"`），避免多个装饰副本重复播报。
- 每种状态同时改变几何姿态、面部表情与无障碍标签，从不单纯依靠动效或颜色区分状态。
- 吉祥物本身不接收键盘焦点或输入；需要用户操作（如“停止生成”）时，请在其旁搭配真实按钮控件。

## API 参考

`CubeMascot` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccessibleName` | `string?` | `null` | 完全覆盖无障碍标签；为 `null` 时由 `AssistantName` 与 `EffectiveStatus` 拼接。 |
| `Announce` | `bool` | `false` | 设为 `true` 时启用 `aria-live="polite"` 播报状态切换。 |
| `AssistantName` | `string` | `"Assistant"` | 助手名称，用于生成无障碍标签（如 `"Assistant, thinking"`）。 |
| `BodyColor` | `Color?` | `Theme Accent` | 立方体主体颜色；顶面与侧面锚点在 OKLab 中自动混合。 |
| `EnablePointerInteraction` | `bool` | `true` | 是否启用指针悬停视线/倾角追踪与点击下沉反馈。 |
| `FaceColor` | `Color?` | `Theme AccentForeground` | 眼睛、眉毛与嘴巴的颜色。 |
| `FrontColor` | `Color?` | `null` | 覆盖正面着色锚点；为 `null` 时取 `BodyColor`（暗色模式下略微压暗）。 |
| `IsPaused` | `bool` | `false` | 冻结在当前帧并停止 `UIClock` 循环，取消暂停后从原帧继续。 |
| `Labels` | `CubeMascotLabels` | `English defaults` | 可本地化的状态词与 `LabelFormat`（`"{0}, {1}"`）。 |
| `LineColor` | `Color?` | `null` | 覆盖书写打印线条颜色；为 `null` 时取主题弱化前景色。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | 单实例动效等级覆盖（`Full`、`Reduced`、`Off`）。 |
| `ShadowColor` | `Color?` | `null` | 覆盖地面接触阴影颜色；为 `null` 时使用主题校准阴影色。 |
| `ShowsGround` | `bool` | `true` | 是否显示地面接触阴影与书写线条（`56 px` 及以上生效）。 |
| `SideColor` | `Color?` | `null` | 覆盖背光侧面锚点；为 `null` 时将 `BodyColor` 向黑色混合。 |
| `Size` | `float` | `96` | 正方形宽高逻辑像素（`24–160+`）；低于 `56 px` 自动切换紧凑画法。 |
| `SparkleColor` | `Color?` | `null` | 覆盖完成态四角星颜色；为 `null` 时取主题 `Accent`。 |
| `Status` | `CubeMascotStatus?` | `null (self-play)` | 显式助手状态（`Idle`、`Thinking`、`Writing`、`Done`、`Error`）；`null` 时自动循环演示。 |
| `TopColor` | `Color?` | `null` | 覆盖顶面着色锚点；为 `null` 时将 `BodyColor` 向白色混合。 |
| `OnReady` | `Action<CubeMascot>?` | `null` | 挂载完成时回调，传入组件实例以便命令式控制。 |
| `OnStatusChanged` | `Action<CubeMascotStatus>?` | `null` | 自播放循环（`Status` 为 `null`）切换到下一状态时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |
| `Style` | `string?` | `null` | 合并到根容器的附加内联样式。 |
| `EffectiveStatus` | `CubeMascotStatus` | `只读` | 当前实际展示的助手状态。 |
| `SpokenName` | `string` | `只读` | 当前解析生成的完整无障碍标签文本。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 3D 旋转、姿态融合、眨眼与书写动画。 |
| `Reduced` | `1` | 减弱动效：各状态以静止姿态原地切换。 |
| `Off` | `2` | 关闭动效：以静止姿态呈现并停止帧循环。 |

### `CubeMascotLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | `Idle` 状态播报词。 |
| `Thinking` | `string` | `—` | `Thinking` 状态播报词。 |
| `Writing` | `string` | `—` | `Writing` 状态播报词。 |
| `Done` | `string` | `—` | `Done` 状态播报词。 |
| `Error` | `string` | `—` | `Error` 状态播报词。 |
| `LabelFormat` | `string` | `—` | 无障碍标签格式模板：`{0}` 为 `AssistantName`，`{1}` 为状态词。 |

### `CubeMascotStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 就绪：轻柔倾斜、摇摆、浮动、张望并间歇眨眼。 |
| `Thinking` | `1` | 思考（等待首字）：视线向上，立方体分步缓动旋转 90°。 |
| `Writing` | `2` | 书写（流式输出）：正面下倾并在前方地面印出线条。 |
| `Done` | `3` | 完成：轻沉落定，露出开心眯眼与闪烁四角星。 |
| `Error` | `4` | 失败：摇晃一次并定格为担忧眉与撇嘴。 |

## 相关组件

- [Ghost mascot](/arc/ghost-mascot)：带柔和下摆与 `Listening` 姿态的幽灵助手角色。
- [Pixel mascot](/arc/pixel-mascot)：复古像素风助手角色。
- [Agent status](/arc/agent-status)：展示运行步骤、工具与耗时的智能体状态胶囊。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Context window](/arc/context-window)：展示系统提示、历史对话与预留空间的 token 预算网格。

## 源码

- `src/AwA.Arc.Special.Ai.Mascots/Ai/CubeMascot.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
