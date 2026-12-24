---
title: "图像渐进揭幕"
summary: "渐进式由模糊到清晰的图像生成画布：从图像自身色彩采样的多级模糊链伴随胶片颗粒在柔和光带后逐行清晰，并配备半透明进度胶囊。"
---

<Demo name="Progressive latent-to-sharp reveal" />

## 何时使用

`ImageReveal` 以现代图像生成工具的视觉方式呈现单张图像的扩散去噪过程。一旦预览图或成图进入 `Source`，由图像自身颜色预烘焙的多级模糊链（`6 → 12 → 24 → 48 px`）便会伴随细腻的 `24 fps` 单色胶片颗粒淡入；随后一条边缘羽化的横向清晰化光带自上而下扫过：光带上方清晰锐利，光带内部柔和过渡，下方预览则逐步对焦。左上角半透明悬浮胶囊以等宽数字跟踪步数（`"18 / 30"`），并在排队、完成或出错时呈现对应状态。

- **聊天回复内联图或单图生成画布**：在消息流或详情面板中直观展示单张图像的实时渲染过程。
- **错峰变体网格**：搭配多个 `ControlSize.Small` 实例以及不同的 `Seed` 与 `StartDelay`，打造富有层次感的多图并行生成网格。
- **排队或预估时长任务**：`Queued` 阶段展示柔和宽幅微光，后端不推送细粒度步数时自动按 `Duration` 平滑推进至 94% 处等候成图。

## 何时不用

- **带提示词输入框、画幅切换、超分与变体的四宫格工作室**：请使用 [Image generation](/arc/image-generation)。
- **从本地磁盘或 CDN 普通加载图片**：无需表达去噪渐进过程时，请使用 [Skeleton](/arc/skeleton) 或简单淡入占位图。
- **文本生成或确定进度的文件上传**：请使用 [Text shimmer](/arc/text-shimmer)、[Agent status](/arc/agent-status) 或 [Progress](/arc/progress)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Special.Ai

<ImageReveal Source="@_previewBitmap"
             AltText="A calm alpine lake at golden hour"
             Status="@_status"
             Progress="@_progress"
             Steps="30"
             AspectRatio="0.8f"
             Size="ControlSize.Medium"
             OnCompleted="@HandleCompleted" />
```

### C# 编程式用法

```csharp
@using AwA.Arc.Special.Ai

var reveal = new ImageReveal
{
    AltText = "A calm alpine lake at golden hour",
    Steps = 30,
    AspectRatio = 0.8f,
    Generator = async (progress, cancellationToken) =>
    {
        var job = await imageApi.StartAsync(prompt, cancellationToken);
        await foreach (var update in job.UpdatesAsync(cancellationToken))
        {
            progress.Report(new ImageRevealProgress(update.Step / 30.0, update.Preview));
        }
        return job.FinalBitmap;
    },
    OnStatusChanged = status => Log($"Reveal entered {status}"),
    OnCompleted = () => Log("Image fully resolved"),
};
```

只要有任何预览位图就尽早赋给 `Source`（或由 `Generator` 通过 `ImageRevealProgress.Image` 上报），`6 → 48 px` 模糊链即可采样真实色调；在此之前画布保持平静的排队微光。粗粒度的离散步数更新会经过 `200 ms` 指数跟随平滑为连贯的渐进揭幕。不设 `Status`、`Generator` 和 `Simulation` 时，仅传入 `Source` 会直接静态展示完成成图；什么都不传则呈现素色 `"No image"` 画布。

### 结构组成

1. **画布**：填满所在容器至最大宽度 `MaxWidth`（默认 `560 px`），严格保持 `AspectRatio`（宽/高）并将 `Source` 覆盖裁剪，圆角随 `ControlSize` 变化（`12`、`18` 或 `24 px`）。
2. **多级模糊链与胶片颗粒**：`6`、`12`、`24` 与 `48 px` 预烘焙层随进度交叉淡化，叠加 `24 fps` 单色颗粒与极其缓慢的潜空间漂移。
3. **羽化清晰化光带**：约占画布高度四分之一的柔和边缘水平光带，在 `Generating` 期间自上而下推进。
4. **悬浮进度胶囊**：位于左上角的半透明胶囊，显示加载圈、进度环或完成对勾、交叉淡化的状态词以及预留宽度的等宽步数（`"18 / 30"`）。
5. **错误遮罩**：清晰图层重新模糊退回并压暗预览，居中显示警示图标、`ErrorMessage` 与可键盘聚焦的 **Retry** 按钮（`AllowsRetry`）。

## 示例

### 错峰生成网格

在多图网格中使用 `Size="ControlSize.Small"`（`12 px` 圆角，胶囊仅保留进度环与步数）。为每个格子分配不同的 `Seed` 与 `StartDelay`，即可让胶片颗粒、潜空间漂移与出队时机自然错开；修改 `RunKey` 时，当前清晰画面会先平滑模糊退回（`500 ms`）再重新开始。

<Demo name="Staggered generation grid" />

### 生命周期状态：Queued、Generating、Done 与 Error

| `ActualStatus` | 画布表现 | 悬浮胶囊 |
| --- | --- | --- |
| `Idle` | 纯净表面底色，无微光 | 隐藏 |
| `Queued` | 平静表面配合 `2.6 s` 宽幅斜向微光 | 加载圈与 `QueueLabel`（或 `"Queued"`） |
| `Generating` | 模糊预览在羽化光带后自上而下变清晰 | 进度环、`"Generating"` 与 `"18 / 30"` |
| `Complete` / `Done` | 清晰成图配合一次 `1.1 s` 柔和光泽扫过 | 对勾与 `"Done"`，随后淡出（`240 ms`） |
| `Error` | 清晰图层在暗化预览上重新模糊退出 | 隐藏；居中显示警示、`ErrorMessage` 与 Retry |

<Demo name="Lifecycle states: Queued, Generating, Done & Error" />

### 动效等级（Full、Reduced、Off）

在 `ArcMotionLevel.Full` 下，羽化光带、`24 fps` 颗粒、排队微光与完成光泽完整呈现；在 `ArcMotionLevel.Reduced` 下，移动光带替换为随进度推进的平静清晰度交叉淡化，并去掉微光、漂移与完成光泽；在 `ArcMotionLevel.Off` 下所有状态立即切换，静止后零活跃计时器。

<Demo name="Motion levels (Full, Reduced, Off)" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnCompleted`、`OnReady`、`OnRetry`、`OnStatusChanged`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

所有视觉层均渲染在单一保留的 `DrawingSurface` 上，由 `UIClock` 驱动且每帧零 DOM 重建；离屏或设置 `IsPaused` 时暂停，进入 `Complete` 或 `Idle` 后彻底停止计时器：

| 变化 | `Full`（完整） | `Reduced`（减弱） | `Off`（关闭） |
| --- | --- | --- | --- |
| `Queued` 微光 | 每 `2.6 s` 掠过一道柔和宽微光 | 仅平静表面底色 | 仅平静表面底色 |
| 预览淡入 | 从 `6 px` 层起在 `420 ms` 内沿模糊链淡入 | 同等淡入，无漂移 | 立即显示 |
| `Generating` 扫描 | 羽化清晰化光带 + `24 fps` 颗粒 + 缓慢漂移 | 按进度平滑交叉淡化，颗粒静止 | 按进度立即交叉淡化 |
| 进度平滑跟随 | `200 ms` 指数跟随平滑离散步数上报 | 同左 | 立即到位 |
| 完成光泽与胶囊退场 | `1.1 s` 光泽横扫，随后胶囊 `240 ms` 淡出 | 无光泽 | 立即完成 |
| 重启 / 失败模糊退出 | 重置前先 `500 ms` 模糊退回；换图从快照 `450 ms` 交叉淡化 | 同左 | 立即切换 |

## 无障碍与键盘

- 画布以具名图像呈现：生成中读作 `"Generating image"`，完成后更新为 `AltText`，空白时读作 `"No image"`。
- 礼貌型实时区域（`aria-live="polite"`）播报 `Queued`、`Generating image`、`Image ready` 与错误信息（播放模拟时附带 `Simulated`），避免逐帧步数播报刷屏。
- 生成期间悬浮胶囊暴露 `aria-valuenow`、`aria-valuemin`、`aria-valuemax` 及口语化进度（`"Step 18 of 30"`），且每种状态都将图标与文字配对，不依赖颜色区分。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `Error` 状态下聚焦到 **Retry** 按钮（开启 `ShowsControls="true"` 时也可达暂停/重播按钮）。 |
| `Enter` / `Space` | 激活 **Retry**（触发 `OnRetry` 或重启 `Generator` / `Simulation`）或播控按钮。 |

## API 参考

`ImageReveal` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `true` | 错误状态下是否显示可键盘聚焦的 Retry 重试按钮。 |
| `AltText` | `string?` | `null` | 图像解析完成后的无障碍名称（默认为 `"Generated image"`）。 |
| `AspectRatio` | `float` | `1` | 画布宽高比（默认 `1.0`）。 |
| `AutoPlay` | `bool` | `true` | 挂载后是否自动启动 `Generator` 或 `Simulation`。 |
| `Duration` | `TimeSpan` | `5.2 s` | 未传入 `Progress` 时用于估算进度的默认生成耗时（最高估算至 `94%`）。 |
| `ErrorMessage` | `string?` | `null` | `ActualStatus` 为 `Error` 时在遮罩中央显示的错误文案。 |
| `HoldDuration` | `TimeSpan` | `2600 ms` | 仅模拟模式：`IsLooping` 开启时成图停留多久后重新开始下一轮。 |
| `IsLooping` | `bool` | `true` | 仅模拟模式：在 `HoldDuration` 后是否持续循环播放。 |
| `IsPaused` | `bool` | `false` | 原地冻结模拟与画布帧更新，恢复后从原帧无缝继续。 |
| `Labels` | `ImageRevealLabels` | `Default` | 胶囊文案、步数格式化与读屏播报的完整本地化表。 |
| `MaxWidth` | `float` | `560` | 画布最大逻辑像素宽度。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | 单实例覆盖 `Full` / `Reduced` / `Off` 动效等级。 |
| `Progress` | `float?` | `null` | 外部受控的 `0..1` 揭幕进度（经 `200 ms` 指数平滑）；为 `null` 时按 `Duration` 估算。 |
| `QueueDuration` | `TimeSpan` | `900 ms` | 仅模拟模式：每轮模拟在 `Queued` 状态等待的时长。 |
| `QueueLabel` | `string?` | `null` | `Queued` 状态下的自定义胶囊标签（如 `"Queued, 2 ahead"`）；为 `null` 时使用 `Labels.Queued`。 |
| `RingColor` | `Color?` | `null` | 覆盖进度环强调色（默认取主题 `Accent`）。 |
| `RunKey` | `object?` | `null` | 改变该值会将当前画面平滑模糊退回并开启全新一轮生成。 |
| `Seed` | `int` | `1` | 胶片颗粒偏移、潜空间漂移与模拟起始画面的随机种子。 |
| `ShowsControls` | `bool` | `false` | 是否在画布下方显示可选播控条（暂停/继续与重播按钮）。 |
| `ShowsProgress` | `bool` | `true` | 是否显示半透明悬浮进度胶囊（完成后自动淡出）。 |
| `ShowsSheen` | `bool` | `true` | 图像解析完成时是否扫过一道柔和光泽（仅 `Full` 动效）。 |
| `Simulation` | `ImageRevealSimulation?` | `null` | 循环演示的 `ImageRevealSimulationPicture` 场景播放列表。 |
| `Size` | `ControlSize` | `Medium` | 控制圆角与胶囊规格（`Small` `12 px`、`Medium` `18 px`、`Large` `24 px`）。 |
| `Source` | `Bitmap?` | `null` | 待揭幕的已解码位图（按 `AspectRatio` 覆盖裁剪）；单独传入且无状态/生成器时直接呈现成图。 |
| `StartDelay` | `TimeSpan` | `TimeSpan.Zero` | 仅模拟模式：多图错峰网格中每轮启动前的额外排队延迟。 |
| `Status` | `ImageRevealStatus?` | `null` | 显式生命周期状态（`Idle`、`Queued`、`Generating`、`Complete`/`Done`、`Error`）；为 `null` 时自动驱动。 |
| `Steps` | `int` | `30` | 胶囊中显示的总扩散去噪步数。 |
| `Generator` | `ImageRevealGenerator?` | `null` | 异步任务委托，通过 `ImageRevealProgress(progress, preview?)` 报告进度并返回最终 `Bitmap`。 |
| `OnCompleted` | `Action?` | `null` | 每轮图像完全清晰落定时触发一次。 |
| `OnReady` | `Action<ImageReveal>?` | `null` | 组件挂载完成时触发，传入组件实例。 |
| `OnRetry` | `Action?` | `null` | 用户点击 Retry 或 Replay 时触发。 |
| `OnStatusChanged` | `Action<ImageRevealStatus>?` | `null` | `ActualStatus` 发生切换时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |
| `ActualStatus` | `ImageRevealStatus` | `只读` | 画布当前实际呈现的状态。 |
| `BuildCount` | `int` | `只读` | `Build` 调用次数统计（动画期间保持恒定）。 |
| `IsLoopActive` | `bool` | `只读` | `UIClock` 动画计时器当前是否处于运行状态。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整羽化清晰光带、`24 fps` 胶片颗粒、潜空间漂移、排队微光与完成光泽。 |
| `Reduced` | `1` | 减弱动效：按进度从近清晰交叉淡化至成图，关闭光带、微光、漂移与光泽。 |
| `Off` | `2` | 关闭动效：进度交叉淡化与状态切换立即到位。 |

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | `12 px` 画布圆角与 `24 px` 紧凑胶囊（仅显示进度环与步数）。 |
| `Medium` | `1` | `18 px` 画布圆角与 `28 px` 标准胶囊（含图标、状态文案与步数，默认）。 |
| `Large` | `2` | `24 px` 画布圆角与 `32 px` 大号胶囊（含图标、状态文案与步数）。 |

### `ImageRevealLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Queued` | `string` | `—` | `Queued` 状态下的默认胶囊标签。 |
| `Generating` | `string` | `—` | `Medium` 与 `Large` 尺寸下 `Generating` 阶段的胶囊文案。 |
| `Done` | `string` | `—` | 图像完成后对勾旁显示的胶囊文案。 |
| `Failed` | `string` | `—` | 未设置 `ErrorMessage` 时的默认错误标题。 |
| `Retry` | `string` | `—` | 错误遮罩层中的重试按钮文案。 |
| `Replay` | `string` | `—` | 开启 `ShowsControls` 时的重播按钮文案。 |
| `Pause` | `string` | `—` | 开启 `ShowsControls` 时的暂停按钮文案。 |
| `Resume` | `string` | `—` | 开启 `ShowsControls` 时的恢复按钮文案。 |
| `GeneratedImage` | `string` | `—` | 未设置 `AltText` 时成图的默认无障碍名称。 |
| `GeneratingImage` | `string` | `—` | 生成中的画布无障碍名称与播报文本。 |
| `ImageReady` | `string` | `—` | 图像完全清晰后触发的实时区域播报文本。 |
| `NoImage` | `string` | `—` | 空白状态（无状态、生成器、源图或模拟）下的画布名称。 |
| `Idle` | `string` | `—` | 显式处于 `Idle` 状态时的画布名称。 |
| `Simulated` | `string` | `—` | 播放 `Simulation` 时附加在播报文本后的说明词。 |
| `Count` | `Func<int, int, string>` | `—` | 格式化胶囊中的等宽步数计数（如 `"18 / 30"`）。 |
| `StepOf` | `Func<int, int, string>` | `—` | 格式化进度条读屏值（如 `"Step 18 of 30"`）。 |

### `ImageRevealSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Pictures` | `IReadOnlyList<ImageRevealSimulationPicture>` | `—` | 模拟循环中依次揭幕的场景图片列表。 |
| `Index` | `int` | `—` | 当前轮次在 `Pictures` 中对应的索引。 |
| `Current` | `ImageRevealSimulationPicture?` | `—` | 当前正在揭幕的 `ImageRevealSimulationPicture`。 |

### `ImageRevealSimulationPicture` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Image` | `Bitmap?` | `—` | 待揭幕的位图（覆盖裁剪至画布）；为 `null` 时保持平静排队外观。 |
| `AltText` | `string?` | `—` | 完成后赋予画布的无障碍名称；为 `null` 时默认 `"Generated image"`。 |

### `ImageRevealStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 平静待命状态，无活跃任务或微光。 |
| `Queued` | `1` | 排队等待中：平静表面配合宽幅柔和微光与 Queued 胶囊。 |
| `Generating` | `2` | 模型推理中：模糊预览在羽化光带后方自上而下清晰化。 |
| `Complete` | `3` | 生成完成且清晰锐利；完工光泽后胶囊淡出。 |
| `Done` | `3` | `Complete` 的兼容别名。 |
| `Error` | `4` | 任务失败：清晰图层模糊退出，居中显示警示、`ErrorMessage` 与 Retry。 |

## 相关组件

- [Image generation](/arc/image-generation)：带提示词栏、画幅切换、超分与变体的四宫格图像生成工作室。
- [Skeleton](/arc/skeleton)：普通非 AI 内容加载的骨架屏占位组件。
- [Progress](/arc/progress)：线性确定进度指示条。
- [Agent status](/arc/agent-status)：紧凑的实时智能体活动状态胶囊。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Reasoning block](/arc/reasoning-block)：可折叠的思维链推理展示块。

## 源码

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/ImageReveal.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
