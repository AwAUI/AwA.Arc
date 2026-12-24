---
title: "图像生成工作室"
summary: "四宫格文生图扩散生成卡片：四张候选图按 5 级像素马赛克从粗色块逐步解析至高清细节，支持选中放大扫晰、生成变体与下载。"
---

<Demo name="Interactive 4-tile diffusion studio" />

## 何时使用

`ImageGeneration` 是一张完整的文生图创作卡片。用户输入提示词并选择模型与画幅后，四张候选图在 2 × 2 网格中并行生成：每张图在倾斜微光下经历 5 级像素马赛克（`4 → 8 → 16 → 32 → 64` 列）逐步清晰并淡入完整位图，角落配有磨砂进度环胶囊。选中任意成品后可点击 **Upscale**（平滑放大至满格并自左向右扫过 `2×` 清晰化像素带）、**Vary**（基于选中图片生成四张新变体）或 **Download**（向宿主输出图像与建议 PNG 文件名）。

- **产品内文生图功能**：用于营销配图、电商素材、演示文稿插图或概念草图生成。
- **多候选对比筛选流程**：同时比较四张扩散结果，挑出最佳构图后放大或继续衍生变体。
- **无后端离线原型**：配合 `ImageGenerationSimulation` 与 `ImageGenerationPainter`，无需真实推理服务即可确定性地演示完整去噪曲线与马赛克演进。

## 何时不用

- **仅在消息或卡片中渐进展示单张生成图**：不需要提示词栏、模型切换与四宫格挑选时，请使用 [Image reveal](/arc/image-reveal)。
- **支持图层、蒙版与局部重绘的完整画布编辑器**：请基于 `DrawingSurface` 构建独立编辑器。
- **历史作品图库管理**：本卡片仅持有当前四张批次结果，请另行搭配素材列表保存历史产出。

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

<ImageGeneration Prompt="A quiet mountain lake at golden hour"
                 SelectedAspectId="1:1"
                 Generator="@GenerateTileAsync"
                 Upscaler="@UpscaleTileAsync"
                 OnSelection="@HandleSelection"
                 OnDownload="@HandleDownload" />
```

### C# 编程式用法

```csharp
@using AwA.Arc.Special.Ai

var studio = new ImageGeneration
{
    Models =
    [
        new ImageGenerationModel("flux-pro", "Flux 1.1 Pro", "Fast") { Mark = ArcIcons.Sparkles },
        new ImageGenerationModel("gpt-image", "GPT Image 1", "Photoreal") { Mark = ArcIcons.Palette },
    ],
    AspectRatios =
    [
        ImageGenerationAspect.FromSize("1:1", "1:1", 1024, 1024),
        ImageGenerationAspect.FromSize("4:5", "4:5", 896, 1120),
        ImageGenerationAspect.FromSize("16:9", "16:9", 1344, 756),
    ],
    Generator = async (request, context) =>
    {
        var job = await imageService.CreateAsync(
            request.Prompt,
            request.Model.Id,
            request.Aspect.EffectiveWidth,
            request.Aspect.EffectiveHeight,
            seedFrom: request.VariationOf?.Id,
            context.CancellationToken);

        await foreach (var step in job.ProgressAsync(context.CancellationToken))
        {
            context.ReportProgress(step.Fraction, step.Preview);
        }

        return new ImageGenerationImage(
            Id: job.Id,
            Prompt: request.Prompt,
            ModelName: request.Model.Name,
            AspectLabel: request.Aspect.Label,
            Seed: job.Seed,
            IsUpscaled: false)
        {
            Source = await job.DownloadBitmapAsync(context.CancellationToken),
            Description = request.Prompt,
            Width = request.Aspect.EffectiveWidth,
            Height = request.Aspect.EffectiveHeight,
        };
    },
    OnDownload = e => SavePngFile(e.FileName, e.Image.Source),
};
```

当 `Generator` 为 `null` 且保持默认 `Simulation`（`ImageGenerationSimulation.CreateDefault()`）时，卡片会离线运行内置 OKLCH 绘制器与扩散进度模拟；若将 `Simulation` 设为 `null` 且未提供 `Generator`，**Generate** 按钮将保持禁用。在 `Generator` 中调用 `context.ReportProgress(fraction, previewBitmap)` 可让 5 级像素马赛克从真实预览色块逐层细化；抛出异常可将单个图块标为失败并允许单独点击重试。

### 结构组成

1. **提示词编辑区**：多行文本输入框（`min-height: 85 px`），支持 `Cmd/Ctrl + Enter` 快捷键触发 **Generate**。
2. **控制栏**：可折叠模型标签（选中项展开全名，未选中项收起为 `16 px` 图标或首字母徽标并带提示）、画幅比例标签（含 `12 px` 比例框）以及锁定宽度的 **Generate** / **Stop** 主按钮。
3. **2 × 2 马赛克网格**：最大高度封顶 `420 px` 并水平居中。生成中显示带进度环与百分比的玻璃胶囊；选中项带强调色边框与对勾徽章；失败或中止的图块显示警告或方块徽章并支持点击 **Retry**。
4. **底栏**：交叉淡化的状态文本栏与 **Upscale**、**Vary**、**Download** 按钮（下载后短暂变形为 **Saved**，持续 `1.6 s`）。

## 示例

### 空状态与推荐起始提示词

首次生成前，静谧的 `2 × 2` 粗网格占位区中央展示可点击的预设提示词胶囊（`Suggestions`）。切换任意画幅比例标签时，空网格会以弹簧动画平滑调整构图框线。

<Demo name="Empty state & starter suggestions" />

### 宽屏 16:9 画幅构图

每个 `ImageGenerationAspect` 显示一个成比例的 `12 px` 轮廓小图标，并携带目标输出像素尺寸（如 `16:9` 对应 `1344 × 756`，`4:5` 对应 `896 × 1120`）。竖向画幅批次自动将网格高度限制在 `420 px` 以内并水平居中，保持整卡紧凑。

<Demo name="Widescreen 16:9 aspect framing" />

### 动效等级合规（Reduced 与 Off）

卡片宽度低于 `420 px` 时画幅标签自动折至第二行；低于 `520 px` 时底栏转为状态在上、三个等宽按钮在下的堆叠布局。在 `ArcMotionLevel.Reduced` 下，分步像素马赛克与进度环依然随进度推进，但省略斜向微光、悬停放大与展开位移；在 `ArcMotionLevel.Off` 下所有状态立即切换且不保留任何空闲计时器。

<Demo name="Motion compliance (Reduced & Off)" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnAspectChanged`、`OnDownload`、`OnDownloadRequested`、`OnGenerated`、`OnModelChanged`、`OnPromptChanged`、`OnReady`、`OnSelection`、`OnSelectionChanged`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

所有保留的 `DrawingSurface` 图层由单一 `UIClock` 帧循环驱动，每帧零 DOM 重建，并在离屏或设置 `IsPaused` 时暂停：

| 变化 | `Full`（完整） | `Reduced`（减弱） | `Off`（关闭） |
| --- | --- | --- | --- |
| 马赛克渐进成形 | 自中心向外 `4 → 8 → 16 → 32 → 64` 级真实均值像素块随进度细化并淡入位图 | 保留同款随进度细化阶梯 | 保留同款阶梯 |
| 对角斜向微光 | 解析期间柔和光带沿对角线扫过（`1.6 s` 周期） | 无微光 | 无微光 |
| 悬停与按压反馈 | 成品图块悬停放大 `1.02×`，按压缩放 `0.985×` | 无缩放 | 无缩放 |
| 放大高清扫描 | 选中图块以无回弹 `240 ms` 弹簧撑满网格，并从左向右扫过 `2×` 清晰带 | 立即铺满，无扫描带 | 立即铺满 |
| 画幅变化与模型标签 | 网格与当前模型标签平滑弹性过渡至实测尺寸 | 立即切换 | 立即切换 |
| 按钮与状态栏交叉淡化 | 旧内容 `100 ms` 淡出，新内容 `160 ms` 淡入（状态行带 `2 px` 上浮） | 短交叉淡化 | 立即切换 |

## 无障碍与键盘

- 模型标签与画幅标签分别构成具备游走方向键导航的单选组；收起态模型标签保留完整名称与工具提示。
- 每个图块都是带 `aria-checked` 的切换按钮，朗读其序号与 `EffectiveDescription`（或 `Generating` / `Failed` / `Stopped` 状态）；展开高清视图时其余图块自动移出指针与 Tab 焦点序列。
- 礼貌型实时区域（`aria-live="polite"`）播报开始生成、批次完成、失败、放大、下载及模拟运行提示，状态从不只靠颜色表达。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Cmd+Enter` / `Ctrl+Enter` | 在提示词输入框中直接触发生成。 |
| 方向键 | 在模型标签组、画幅标签组或 `2 × 2` 网格图块之间移动并选择。 |
| `Enter` / `Space` | 选中或取消选中当前聚焦的成品图块，或重试失败/中止的图块。 |
| `Escape` | 退出当前放大的高清图块视图，返回四宫格。 |
| `Tab` / `Shift+Tab` | 依次在提示词、模型组、画幅组、Generate/Stop、当前网格图块与 Upscale/Vary/Download 间移动。 |

## API 参考

`ImageGeneration` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoGenerate` | `bool` | `false` | 挂载后若未操作是否自动运行首轮生成并在完成后选中图 1。 |
| `IsPaused` | `bool` | `false` | 冻结全部动画与模拟计时，不保留活跃计时器。 |
| `Labels` | `ImageGenerationLabels` | `Default` | 按钮、图块状态、底栏状态与实时区域播报的完整本地化文案表。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | 单实例覆盖 `Full` / `Reduced` / `Off` 动效等级。 |
| `Placeholder` | `string` | `"Describe the image you want"` | 提示词输入框占位文本。 |
| `Prompt` | `string?` | `null` | 初始或受控提示词文本；为 `null` 时采用 `Simulation.Prompt`（若存在）。 |
| `SelectedAspectId` | `string?` | `null` | 初始或受控选中的画幅比例 id。 |
| `SelectedModelId` | `string?` | `null` | 初始或受控选中的模型 id。 |
| `Simulation` | `ImageGenerationSimulation?` | `CreateDefault()` | 未接入 `Generator` 时使用的内置确定性 OKLCH 绘制与扩散模拟。 |
| `AspectRatios` | `IReadOnlyList<ImageGenerationAspect>?` | `1:1, 4:5, 16:9` | 作为比例标签提供的可选输出画幅列表。 |
| `Models` | `IReadOnlyList<ImageGenerationModel>?` | `Simulation models` | 可选模型芯片列表；为 `null` 时回退到 `Simulation.Models`。 |
| `Suggestions` | `IReadOnlyList<string>?` | `3 built-in prompts` | 空网格中央展示的可点击起始提示词列表。 |
| `Generator` | `Func<ImageGenerationRequest, ImageGenerationContext, Task<ImageGenerationImage>>?` | `null` | 外部单图异步生成器，Generate、Vary 与 Retry 时为四格并行调用。 |
| `OnAspectChanged` | `Action<string>?` | `null` | 用户切换画幅比例标签时触发。 |
| `OnDownload` | `Action<ImageGenerationDownloadEventArgs>?` | `null` | 用户点击 Download 时触发，传入图块索引与生成的 PNG 文件名。 |
| `OnDownloadRequested` | `Action<ImageGenerationImage>?` | `null` | 用户点击 Download 时触发，传入选中的 `ImageGenerationImage`。 |
| `OnGenerated` | `Action<ImageGenerationImage>?` | `null` | 批次完成时触发，传入首个完成的图像。 |
| `OnModelChanged` | `Action<string>?` | `null` | 用户切换模型标签时触发。 |
| `OnPromptChanged` | `Action<string>?` | `null` | 用户编辑或选用预设提示词时触发。 |
| `OnReady` | `Action<ImageGeneration>?` | `null` | 组件挂载完成时触发，传入组件实例。 |
| `OnSelection` | `Action<ImageGenerationSelectionChangedEventArgs>?` | `null` | 每次选中状态变更（含取消选中 `Index == -1`、`Image == null`）时触发。 |
| `OnSelectionChanged` | `Action<ImageGenerationImage>?` | `null` | 用户选中成品图块或放大完成后触发。 |
| `Upscaler` | `Func<ImageGenerationImage, ImageGenerationContext, Task<ImageGenerationImage>>?` | `null` | 用户对选中图像点击 Upscale 时调用的外部异步超分委托。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |
| `BuildCount` | `int` | `只读` | `Build` 调用次数统计（动画期间保持恒定）。 |
| `CanGenerate` | `bool` | `只读` | 是否已具备可用的 `Generator` 或 `Simulation`。 |
| `CurrentPrompt` | `string` | `只读` | 编辑器中当前的提示词文本。 |
| `EffectiveAspect` | `ImageGenerationAspect` | `只读` | 当前实际生效的画幅比例配置。 |
| `EffectiveAspects` | `IReadOnlyList<ImageGenerationAspect>` | `只读` | 当前解析后的画幅比例选项列表。 |
| `EffectiveLabels` | `ImageGenerationLabels` | `只读` | 当前生效的本地化文案表。 |
| `EffectiveModel` | `ImageGenerationModel` | `只读` | 当前实际选中的模型配置。 |
| `EffectiveModels` | `IReadOnlyList<ImageGenerationModel>` | `只读` | 当前解析后的模型选项列表。 |
| `EffectiveSuggestions` | `IReadOnlyList<string>` | `只读` | 当前生效的空网格推荐提示词列表。 |
| `IsExpanded` | `bool` | `只读` | 放大后的单图当前是否铺满网格。 |
| `IsGenerating` | `bool` | `只读` | 批次或单图重试当前是否正在运行。 |
| `IsLoopActive` | `bool` | `只读` | 内部 `UIClock` 帧循环当前是否处于活跃状态。 |
| `IsSaved` | `bool` | `只读` | 点击下载后是否正处于 `1.6 s` 的 `"Saved"` 确认窗口期。 |
| `IsUpscaling` | `bool` | `只读` | 高清放大任务当前是否正在进行。 |
| `LastAnnouncement` | `string` | `只读` | 最近一次实时区域播报的文本。 |
| `SelectedImage` | `ImageGenerationImage?` | `只读` | 当前选中（或已放大）的 `ImageGenerationImage`。 |
| `SelectedIndex` | `int` | `只读` | 当前选中的图块索引（`0..3`），未选中时为 `-1`。 |
| `StatusText` | `string` | `只读` | 当前底栏组合状态文本。 |
| `UsesSimulation` | `bool` | `只读` | 当前是否由内置模拟负责图像生成。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整分步马赛克、斜向微光、悬停缩放与无回弹展开弹簧。 |
| `Reduced` | `1` | 减弱动效：保留分步马赛克与短交叉淡化，关闭微光、缩放与展开位移动画。 |
| `Off` | `2` | 关闭动效：按进度阶梯更新并立即完成布局与状态切换。 |

### `ImageGenerationAspect` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 画幅比例选项的唯一标识（如 `"1:1"`、`"16:9"`）。 |
| `Label` | `string` | `—` | 显示在标签内的比例文本。 |
| `Ratio` | `float` | `—` | 宽高比，用于计算网格长宽构图。 |
| `Width` | `int` | `—` | 生成图像的目标像素宽度；`<= 0` 时由 `Ratio` 推导。 |
| `Height` | `int` | `—` | 生成图像的目标像素高度；`<= 0` 时由 `Ratio` 推导。 |
| `EffectiveWidth` | `int` | `—` | 解析得到的实际输出像素宽度。 |
| `EffectiveHeight` | `int` | `—` | 解析得到的实际输出像素高度。 |
| `HeightOverWidth` | `double` | `—` | 高宽比（`Height / Width`），供网格布局引擎使用。 |

### `ImageGenerationContext` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CancellationToken` | `CancellationToken` | `—` | 用户点击 Stop、关闭放大视图或开启新批次时触发取消。 |

### `ImageGenerationDownloadEventArgs` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Image` | `ImageGenerationImage` | `—` | 正在下载的选中（或已放大）图像数据。 |
| `Index` | `int` | `—` | 该图像所属的图块索引（`0..3`）。 |
| `FileName` | `string` | `—` | 根据提示词、序号与尺寸生成的建议 PNG 文件名。 |

### `ImageGenerationImage` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 生成图像的唯一标识。 |
| `Prompt` | `string` | `—` | 生成该图像时使用的修剪后提示词。 |
| `ModelName` | `string` | `—` | 生成该图像的模型名称。 |
| `AspectLabel` | `string` | `—` | 该图像对应的画幅标签（如 `"1:1"`、`"16:9"`）。 |
| `Seed` | `int` | `—` | 生成该图像使用的随机种子。 |
| `IsUpscaled` | `bool` | `—` | 该图像是否已经过 `Upscaler` 超分放大。 |
| `Source` | `Bitmap?` | `—` | 图块内按覆盖裁剪方式绘制的栅格位图。 |
| `Description` | `string?` | `—` | 图块的无障碍图像描述，默认为 `Prompt`。 |
| `Width` | `int` | `—` | 生成图像的像素宽度。 |
| `Height` | `int` | `—` | 生成图像的像素高度。 |
| `EffectiveDescription` | `string` | `—` | 实际解析使用的无障碍描述（`Description` 或 `Prompt`）。 |

### `ImageGenerationLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Placeholder` | `string` | `—` | 提示词输入框默认占位文本。 |
| `Prompt` | `string` | `—` | 提示词输入框的无障碍名称。 |
| `Models` | `string` | `—` | 模型标签单选组的无障碍名称。 |
| `AspectRatios` | `string` | `—` | 画幅比例标签单选组的无障碍名称。 |
| `Generate` | `string` | `—` | 空闲时主生成按钮文案。 |
| `Stop` | `string` | `—` | 批次运行期间主按钮的停止文案。 |
| `Upscale` | `string` | `—` | 底栏 Upscale 按钮文案。 |
| `Upscaling` | `string` | `—` | 正在执行放大时的按钮文案。 |
| `Upscaled` | `string` | `—` | 选中图像完成放大后的按钮文案。 |
| `Vary` | `string` | `—` | 底栏 Vary 变体按钮文案。 |
| `Download` | `string` | `—` | 底栏 Download 下载按钮文案。 |
| `Saved` | `string` | `—` | 点击下载后短暂显示 `1.6 s` 的确认文案。 |
| `Close` | `string` | `—` | 放大图像右上角关闭按钮的无障碍名称。 |
| `Suggestions` | `string` | `—` | 空网格推荐提示词上方的引导标题。 |
| `Failed` | `string` | `—` | 失败图块上显示的状态标签。 |
| `Stopped` | `string` | `—` | 已停止图块上显示的状态标签。 |
| `Retry` | `string` | `—` | 失败或已停止图块下方的重试操作提示。 |
| `Simulated` | `string` | `—` | 播放内置模拟时附加在读屏播报中的后缀说明。 |
| `Image` | `Func<int, string, string>` | `—` | 根据图块序号与描述格式化已完成图块的无障碍名称。 |
| `ImageRunning` | `Func<int, string>` | `—` | 根据图块序号格式化生成中图块的无障碍名称。 |

### `ImageGenerationModel` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 模型选项的稳定唯一标识。 |
| `Name` | `string` | `—` | 选中时显示在芯片上及收起时提示框中的模型名称。 |
| `Detail` | `string?` | `—` | 可选简短特性说明（如速度或风格档位）。 |
| `Mark` | `SvgDocument?` | `—` | 可选 `16 px` SVG 徽标（`24 × 24` 描边）；为 `null` 时绘制首字母徽标。 |

### `ImageGenerationRequest` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Prompt` | `string` | `—` | 用户提交的修剪后提示词文本。 |
| `Model` | `ImageGenerationModel` | `—` | 当前选中的 `ImageGenerationModel`。 |
| `Aspect` | `ImageGenerationAspect` | `—` | 当前选中的 `ImageGenerationAspect`。 |
| `Index` | `int` | `—` | 当前图块在批次中的索引（`0..3`）。 |
| `VariationOf` | `ImageGenerationImage?` | `—` | 点击 **Vary** 时基于的参考图像；**Generate** 时为 `null`。 |

### `ImageGenerationSelectionChangedEventArgs` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Image` | `ImageGenerationImage?` | `—` | 当前选中的（或已放大的）图像；取消选中时为 `null`。 |
| `Index` | `int` | `—` | 当前选中的图块索引（`0..3`）；取消选中时为 `-1`。 |

### `ImageGenerationSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Prompt` | `string?` | `—` | `Prompt` 为 `null` 时卡片默认预填的提示词。 |
| `Models` | `IReadOnlyList<ImageGenerationModel>?` | `—` | `Models` 为 `null` 时提供的默认模型列表。 |
| `Suggestions` | `IReadOnlyList<string>?` | `—` | `Suggestions` 为 `null` 时提供的默认起始提示词。 |
| `Painter` | `ImageGenerationPainter?` | `—` | 程序化 BGRA 位图绘制委托；为 `null` 时生成无位图预览的元数据图像。 |

## 相关组件

- [Image reveal](/arc/image-reveal)：用于单张生成图像的渐进式从模糊到清晰揭幕画布。
- [Context window](/arc/context-window)：以 200 格矩阵展示单次会话上下文窗口预算占用。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent status](/arc/agent-status)：紧凑的实时智能体活动状态胶囊。

## 源码

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/ImageGeneration.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
