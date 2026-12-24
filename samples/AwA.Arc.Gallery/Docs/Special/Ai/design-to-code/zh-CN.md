---
title: "设计转代码"
summary: "分栏式截图转代码卡片：扫描线识别设计图或设计画框中的布局区域，随后代码按区域关联逐段流式生成并附带实时交互预览。"
---

<Demo name="Interactive Design-to-Code pipeline" />

## 何时使用

`DesignToCode` 在一张分栏卡片中完整呈现“截图 / 设计画框转代码”流水线。用户将界面截图拖入左侧设计面板或从设计文件导入画框后，一条 1 px 扫描线扫过画面并标出识别到的布局区域方框与标签；随后右侧输出面板按区域逐段流式写出带 OKLCH 语法高亮的代码。悬停或聚焦任意区域标签会同步点亮对应代码行，悬停代码行也会反向高亮设计图上的区域方框，切换分段开关即可查看实时交互 **Preview**。

- **设计稿转组件工具**：支持上传截图或导入设计文件画框，并生成多框架目标代码（可选 React / Tailwind、AwAUI C#、HTML / CSS）。
- **可解释的 AI 视觉流程**：向用户展示视觉模型在生成前识别出了哪些布局区域，以及每段代码与视觉区块的对应关系。
- **产品演示与新手引导**：搭配内置 `DesignToCodeSimulation` 与主题感知 `Sketch` 草图，无需后端即可循环演示扫描、区域联动流式输出与预览交互。

## 何时不用

- **无代码生成步骤的纯文件上传**：请使用 [File upload](/arc/file-upload) 或拖放上传控件。
- **仅展示成品代码而无源设计稿**：请直接使用 [Code block](/arc/code-block)。
- **包含文件树、多标签页与终端的完整工作区**：请构建独立的多面板 IDE 布局，而非拉伸单张卡片。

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

<DesignToCode ShowTargetTabs="true"
              SelectedTargetId="tsx"
              AcceptedFileTypes="image/png,image/jpeg,image/webp"
              OnCompletedArgs="@HandleCompleted" />
```

### C# 编程式用法

```csharp
@using AwA.Arc.Special.Ai

var card = new DesignToCode
{
    Source = null, // 直接以拖放区打开
    Model = new DesignToCodeModel("Claude Sonnet · Vision"),
    FileName = "PricingCard.tsx",
    Language = "tsx",
    Generator = async (source, context) =>
    {
        await foreach (var evt in visionBackend.StreamAsync(source, context.CancellationToken))
        {
            if (evt.Region is { } r)
            {
                context.AddRegion(new DesignToCodeRegion(r.Id, r.Label, r.X, r.Y, r.Width, r.Height));
            }
            else
            {
                context.Write(evt.Text, evt.RegionId);
            }
        }
    },
    OnCompletedArgs = e => SaveDraft(e.Code, e.LineCount, e.Elapsed),
};
```

当未设置 `Generator` 且将 `Simulation` 设为 `null` 时，卡片默认以拖放区打开；保持默认 `Simulation` 时，会在可见期间循环演示内置的 Pricing Card 流程（含跟随主题的 `DesignToCodeSketch`、5 个区域标注、React / AwAUI C# / HTML 目标切换与交互式 `DesignToCodePricingPreview`），并在用户首次交互时停止自动循环。若希望打开时显示拖放区同时保留 **Use sample** 入口，显式设置 `Source = null` 即可。

### 结构组成

1. **设计面板**：顶部栏显示 `Source.Name`、`"Sample"` 或 `"Design file"` 来源徽标与 **Remove** 按钮（`RemoveDesign()`）；下方为等比缩放的设计画布（含 1 px 强调色区域框与标签）或虚线拖放区。
2. **区域框与标签**：每个 `DesignToCodeRegion` 绘制 1 px 强调色边框，并在其顶边左侧留白处放置可聚焦的按钮标签（空间不足时内嵌于方框内部）。
3. **输出面板**：顶部栏包含文件名、`Model` 徽标与名称、**Code** / **Preview** 分段切换器、可选框架目标标签（`ShowTargetTabs`）以及带 1.9 s 停留的 Copy → Check 变形按钮；下方为保留渲染的语法高亮代码视图（含行号、悬挂缩进与区域行底色）或交叉淡化的预览宿主。
4. **底栏**：交叉淡化的状态图标与文案（完成后显示行数与耗时）、**Import design file**（`DesignFileImporter` / `ImportDesignFileAsync()`）以及主操作按钮（**Generate code** / **Stop** / **Regenerate** / **Try again**）。

### 流水线阶段

| `Phase` | 状态栏 | 主操作按钮 |
| --- | --- | --- |
| `Empty` | `Add a design to start` | `Generate code`（禁用） |
| `Ready` | `Ready pricing-card.png` | `Generate code` |
| `Analyzing` | `Analyzing layout pricing-card.png · 3 regions` | `Stop` |
| `Writing` | `Writing PricingCard.tsx · 5 regions` | `Stop` |
| `Done` | `Done PricingCard.tsx · 52 lines in 3.4s` | `Regenerate` |
| `Stopped` | `Stopped PricingCard.tsx · Partial code kept` | `Regenerate` |
| `Error` | 说明具体原因与修复方式的错误文案 | `Try again` |

## 示例

### 空拖放区与文件导入流程

将 `Source` 设为 `null` 后，设计侧打开为虚线拖放区，展示接受的图片格式（`AcceptedFileTypes`）与大小上限（`MaxFileSize`，默认 `10 MB`），并提供 **Choose file**（`OnChooseFileRequested` + `LoadFile`）、**Use sample**（`UseSample()`）及底栏 **Import design file**（`DesignFileImporter`）。遇到不支持的文件类型或超出体积限制时，会内联提示原因并保留当前设计不被覆盖。

<Demo name="Empty drop zone & file import workflow" />

### 响应式堆叠与紧凑布局

`DesignToCode` 根据卡片自身宽度自适应切换：`>= 640 px` 时左右分栏（设计侧 `344 px`，代码侧自适应剩余空间）；低于 `640 px` 时上下堆叠（各高 `352 px`），避免代码流式输出时高度抖动；低于 `520 px` 时状态栏省略文件名，**Import design file** 折叠为纯图标按钮并保留无障碍名称；低于 `440 px` 时隐藏模型名称与统计附加信息，仅保留模型徽标。超长代码行使用悬挂缩进自动换行，不会出现横向滚动条。

<Demo name="Responsive stacked & compact layouts" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnChooseFileRequested`、`OnCompleted`、`OnCompletedArgs`、`OnCopied`、`OnPhaseChanged`、`OnReady`、`OnTargetChanged`、`OnViewChanged`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

所有保留的 `DrawingSurface` 图层均由单一 `UIClock` 帧循环驱动，每帧零 DOM 重建：

| 变化 | `Full`（完整） | `Reduced`（减弱） | `Off`（关闭） |
| --- | --- | --- | --- |
| 扫描线（`Analyzing`） | 1 px 强调色扫描线与 28 px 尾迹在 1 s 内扫过设计图 | 无扫描线 | 无扫描线 |
| 布局区域 | 扫描线经过区域顶边时，方框与标签在 `160 ms` 内淡入 | 立即出现 | 立即出现 |
| 流式代码（`Writing`） | 按词分批（约 34 ms，3–8 词）在 `140 ms` 内淡入；当前编写区域同步高亮底色 | 按区域整段出现 | 按区域整段出现 |
| `Code` / `Preview` 与状态栏 | 交叉淡化（旧内容 `100 ms` 淡出，新内容 `160 ms` 淡入） | 短交叉淡化 | 立即切换 |
| 内置 `AutoPlay` 循环 | 可见期间循环播放“生成 → 代码 → 预览”，首次交互后停止 | 仅播放一次 | 仅播放一次 |

## 无障碍与键盘

- 外层卡片作为具名区域（`"Design to code"`），内部包含 `Design` 与 `Output` 两个具名分组，并由礼貌型实时区域（`aria-live="polite"`）播报分析、区域数量、完成行数与耗时、停止与错误状态。
- 每个区域标签都是可聚焦的按钮（如 `"Price: show its code"`），聚焦时即联动高亮设计框与对应代码行，无需依赖鼠标悬停。
- 代码区在流式写入期间设置 `aria-busy`，但不作为逐词播报的实时区域，防止屏幕阅读器被大量 token 刷屏。
- `Code` 与 `Preview` 切换时自动同步可见性与焦点顺序，隐藏层不会进入 `Tab` 序列。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次经过 Remove、区域标签按钮、框架目标标签、Code/Preview 切换、Copy、Import design file 与主操作按钮。 |
| `ArrowLeft` / `ArrowRight` | 在 Code/Preview 分段切换器或框架目标标签页之间切换。 |
| `Enter` / `Space` | 激活当前聚焦的区域标签、视图切换、复制、文件选择或主操作按钮。 |
| `Escape` | 停止正在进行的 `Analyzing` 或 `Writing` 运行，并保留已生成的部分代码。 |

## API 参考

`DesignToCode` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AcceptedFileTypes` | `string` | `"image/png,image/jpeg,image/webp"` | 允许的图片类型（MIME 类型、`image/*` 或文件扩展名）。 |
| `AutoPlay` | `bool` | `true` | 在 `Full` 动效下是否循环播放内置演示（`Reduced`/`Off` 仅播一次），首次交互后停止。 |
| `FileName` | `string` | `"PricingCard.tsx"` | 显示在代码头部、状态栏和复制按钮标签中的生成文件名。 |
| `Labels` | `DesignToCodeLabels` | `Default` | 所有界面文案、状态格式化回调与读屏播报文本。 |
| `Language` | `string` | `"tsx"` | 语法高亮语言标识（如 `tsx`、`cs`、`html`、`vue`）。 |
| `MaxFileSize` | `long` | `10485760` | 允许导入的最大文件字节数（默认 10 MB）。 |
| `Model` | `DesignToCodeModel?` | `null` | 输出面板头部署名的模型信息（名称、SVG 徽标及可选着色）。 |
| `ModelName` | `string` | `"Claude Sonnet · Vision"` | 未设置 `Model` 时使用的便捷模型名称字符串。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | 单实例覆盖 `Full` / `Reduced` / `Off` 动效等级。 |
| `SelectedTargetId` | `string?` | `"tsx"` | 当前选中的输出框架目标 id。 |
| `ShowTargetTabs` | `bool` | `false` | 是否在输出面板显示框架目标标签页（React / Tailwind、AwAUI C#、HTML / CSS）。 |
| `Simulation` | `DesignToCodeSimulation?` | `Default Pricing Card` | 未接入 `Generator` 时播放的内置演示配置。 |
| `Source` | `DesignToCodeSource?` | `Sample pricing card` | 设计图片位图或主题感知草图；显式设为 `null` 时以拖放区打开。 |
| `SourceName` | `string` | `"pricing-card.png"` | 便捷设计名称，显式设置时覆盖示例来源名称。 |
| `View` | `DesignToCodeView` | `Code` | 当前输出视图（`Code` 或 `Preview`），支持 `100 ms` / `160 ms` 交叉淡化。 |
| `CodeLines` | `IReadOnlyList<string>?` | `null` | 内置演示模式下使用的自定义代码行列表。 |
| `Regions` | `IReadOnlyList<DesignToCodeRegion>?` | `null` | 内置演示模式下使用的自定义区域标注列表。 |
| `Targets` | `IReadOnlyList<DesignToCodeTarget>?` | `null` | 可选输出框架目标列表（开启 `ShowTargetTabs` 且为 `null` 时使用模拟内置目标）。 |
| `DesignFileImporter` | `Func<CancellationToken, Task<DesignToCodeSource?>>?` | `null` | 底栏 Import 按钮触发的异步设计文件导入委托。 |
| `Generator` | `Func<DesignToCodeSource, DesignToCodeContext, Task>?` | `null` | 自定义异步代码生成器，通过 `AddRegion` 与 `Write` 流式输出并支持取消令牌。 |
| `OnChooseFileRequested` | `Func<bool>?` | `null` | 点击 Choose file 时触发；宿主自行打开文件选择器并调用 `LoadFile` 时返回 `true`。 |
| `OnCompleted` | `Action<string>?` | `null` | 生成完成时触发，传入完整生成代码。 |
| `OnCompletedArgs` | `Action<DesignToCodeCompletedEventArgs>?` | `null` | 生成完成时触发，传入代码、源设计、行数与耗时详情。 |
| `OnCopied` | `Action<string>?` | `null` | 用户点击复制生成代码时触发。 |
| `OnPhaseChanged` | `Action<DesignToCodePhase>?` | `null` | `Phase` 阶段切换时触发。 |
| `OnReady` | `Action<DesignToCode>?` | `null` | 组件完成初始化挂载后触发。 |
| `OnTargetChanged` | `Action<DesignToCodeTarget>?` | `null` | 切换输出框架目标标签时触发。 |
| `OnViewChanged` | `Action<DesignToCodeView>?` | `null` | 在 `Code` 与 `Preview` 视图之间切换时触发。 |
| `PreviewFactory` | `Func<string, DesignToCodeSource, Node?>?` | `null` | 生成完成后打开 `Preview` 标签时调用的自定义实时预览工厂。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |
| `Code` | `string` | `只读` | 输出面板当前展示的只读代码字符串。 |
| `DetectedRegions` | `IReadOnlyList<DesignToCodeRegion>` | `只读` | 当前运行中已识别出的布局区域列表。 |
| `ErrorMessage` | `string?` | `只读` | 处于 `Error` 阶段或文件校验失败时的错误说明。 |
| `Phase` | `DesignToCodePhase` | `只读` | 当前流水线阶段（`Empty`、`Ready`、`Analyzing`、`Writing`、`Done`、`Stopped`、`Error`）。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整扫描线、区域淡入、逐词流式动画与交叉淡化。 |
| `Reduced` | `1` | 减弱动效：无扫描线，区域立即显示，代码按分段呈现。 |
| `Off` | `2` | 关闭动效：所有阶段、代码与预览切换立即完成。 |

### `DesignToCodeCompletedEventArgs` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Code` | `string` | `—` | 完成时输出面板中的完整代码。 |
| `Design` | `DesignToCodeSource` | `—` | 本次运行所使用的源设计对象。 |
| `LineCount` | `int` | `—` | 生成代码的总行数。 |
| `Elapsed` | `TimeSpan` | `—` | 本次生成流程的耗时。 |

### `DesignToCodeContext` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CancellationToken` | `CancellationToken` | `—` | 当用户停止、移除设计或启动新运行时触发取消。 |

### `DesignToCodeLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 卡片外层区域的无障碍名称。 |
| `Design` | `string` | `—` | 设计面板标题与分组名称。 |
| `Output` | `string` | `—` | 输出面板无障碍分组名称。 |
| `Sample` | `string` | `—` | 示例设计名称旁的徽标文字。 |
| `DesignFile` | `string` | `—` | 导入设计画框名称旁的徽标文字。 |
| `DropTitle` | `string` | `—` | 拖放区主提示标题。 |
| `DropHint` | `Func<string, string, string>` | `—` | 根据允许格式与体积上限生成拖放区提示语的回调。 |
| `ChooseFile` | `string` | `—` | 拖放区选择文件按钮文案。 |
| `UseSample` | `string` | `—` | 拖放区恢复内置示例按钮文案。 |
| `DropCover` | `string` | `—` | 文件拖拽悬停在设计侧上方时显示的遮罩提示。 |
| `Remove` | `string` | `—` | 移除当前设计并返回拖放区的按钮名称。 |
| `Import` | `string` | `—` | 底栏导入设计文件按钮文案（紧凑模式下作为 `aria-label`）。 |
| `Generate` | `string` | `—` | `Ready` 阶段的主按钮文案。 |
| `Stop` | `string` | `—` | `Analyzing` 与 `Writing` 阶段的主按钮文案。 |
| `Regenerate` | `string` | `—` | `Done` 与 `Stopped` 阶段的主按钮文案。 |
| `TryAgain` | `string` | `—` | `Error` 阶段的主按钮文案。 |
| `Code` | `string` | `—` | 视图切换器中 Code 分段文案。 |
| `Preview` | `string` | `—` | 视图切换器中 Preview 分段文案。 |
| `ViewToggle` | `string` | `—` | Code / Preview 分段切换器的无障碍名称。 |
| `Copy` | `Func<string, string>` | `—` | 根据文件名生成复制按钮无障碍名称的回调。 |

### `DesignToCodeModel` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 输出面板头部展示的模型或智能体名称。 |
| `Mark` | `SvgDocument?` | `—` | 可选的 24 × 24 描边 SVG 模型徽标。 |
| `MarkColor` | `Color?` | `—` | `Mark` 的可选着色。 |

### `DesignToCodePhase` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Empty` | `0` | 尚未加载设计，左侧显示拖放区。 |
| `Ready` | `1` | 设计已就绪，等待开始生成。 |
| `Analyzing` | `2` | 扫描线扫过设计图，识别出的区域框逐个淡入。 |
| `Writing` | `3` | 带语法高亮的代码按区域关联流式输出。 |
| `Done` | `4` | 代码生成完成，可切换至实时预览。 |
| `Stopped` | `5` | 用户主动停止，保留已输出的部分代码。 |
| `Error` | `6` | 生成或文件校验失败，状态栏说明原因与修复方式。 |

### `DesignToCodePricingPreview` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsYearly` | `bool` | `—` | 内置定价预览中是否选中按年计费（`$19/month`）。 |
| `ShownPrice` | `int` | `—` | 内置预览当前展示的月度价格数字。 |
| `OnReady` | `Action<DesignToCodePricingPreview>?` | `—` | 预览挂载完成时触发的可选回调。 |

### `DesignToCodeRegion` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于关联视觉方框与代码片段的区域唯一标识。 |
| `Label` | `string` | `—` | 显示在区域方框旁的简短标签（如 `"Price"`）。 |
| `X` | `float` | `—` | 左边界坐标（`0..100` 百分比或 `0..1` 归一化比例）。 |
| `Y` | `float` | `—` | 顶边界坐标（`0..100` 百分比或 `0..1` 归一化比例）。 |
| `W` | `float` | `—` | 区域宽度（百分比或归一化比例）。 |
| `H` | `float` | `—` | 区域高度（百分比或归一化比例）。 |
| `IsPercent` | `bool?` | `—` | 显式坐标模式；为 `null` 时自动识别（`<= 1` 视作归一化比例，否则视作百分比）。 |
| `Width` | `float` | `—` | `W` 的兼容别名。 |
| `Height` | `float` | `—` | `H` 的兼容别名。 |

### `DesignToCodeSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Source` | `DesignToCodeSource?` | `—` | 模拟使用的设计来源（位图或主题 `Sketch`）。 |
| `Regions` | `IList<DesignToCodeRegion>?` | `—` | 模拟分析阶段依次显示的区域列表。 |
| `Parts` | `IList<DesignToCodeSimulationPart>?` | `—` | 带可选 `RegionId` 关联的分段代码列表。 |
| `Model` | `DesignToCodeModel?` | `—` | 模拟期间在输出头部署名的模型。 |
| `FileName` | `string?` | `—` | 模拟输出的文件名。 |
| `Language` | `string?` | `—` | 模拟代码的高亮语言标识。 |
| `FrameName` | `string?` | `—` | 模拟执行 **Import design file** 时使用的画框名称。 |
| `Targets` | `IReadOnlyList<DesignToCodeTarget>?` | `—` | 开启 `ShowTargetTabs` 时展示的可选框架目标列表。 |
| `PreviewFactory` | `Func<string, DesignToCodeSource, Node>?` | `—` | 模拟模式下 **Preview** 标签页使用的预览构造工厂。 |
| `PreviewAction` | `Action<DesignToCodePricingPreview>?` | `—` | 自动播放预览停留阶段触发的可选演示动作。 |

### `DesignToCodeSimulationPart` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | 模拟流式输出的文本片段。 |
| `RegionId` | `string?` | `—` | 关联的设计区域 id（`DesignToCodeRegion.Id`）。 |

### `DesignToCodeSource` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在设计侧头部的文件或画框名称（如 `"pricing-card.png"`）。 |
| `Kind` | `DesignToCodeSourceKind` | `—` | 设计来源类型（`Sample`、`File` 或 `DesignFile`）。 |
| `Image` | `Bitmap?` | `—` | 已解码的设计位图；为 `null` 时回退绘制 `Sketch`。 |
| `Sketch` | `DesignToCodeSketch?` | `—` | 无位图时按当前主题色绘制的程序化草图委托。 |
| `SketchSize` | `Size` | `—` | 草图的原始比例尺寸（默认 `240 × 300`）。 |
| `FilePath` | `string?` | `—` | 可选的源文件路径，供宿主生成器读取。 |
| `Size` | `long?` | `—` | 已知文件字节数，用于校验 `MaxFileSize`。 |

### `DesignToCodeSourceKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Sample` | `0` | 内置或模拟示例设计。 |
| `File` | `1` | 拖入卡片或通过文件选择器选取的图片文件。 |
| `DesignFile` | `2` | 从外部设计工具导入的画框。 |

## 相关组件

- [Code block](/arc/code-block)：带语法高亮与复制功能的纯代码展示块。
- [File upload](/arc/file-upload)：不带代码生成流水线的通用拖放上传控件。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent status](/arc/agent-status)：紧凑的实时智能体活动状态胶囊。

## 源码

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/DesignToCode.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
