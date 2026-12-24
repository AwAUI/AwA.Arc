---
title: "语气调节器"
summary: "品牌语气改写卡片：配备 Friendly、Confident、Empathetic 预设标签与正式程度/详略双滑块，支持按句交叉淡化、词级高亮对比与一键复制。"
---

<Demo name="Interactive brand-voice & tone tuner" />

## 何时使用

`ToneTuner` 为 AI 文案改写提供直观可控的旋钮。客户回复或邮件草稿置于内嵌卡片中，上方排列语气预设标签（`Friendly`、`Confident`、`Empathetic`）与两组三段式滑块（`Formality` 正式程度与 `Detail` 详略程度）。每次调整经过 `220 ms` 防抖后触发 `Rewrite`：未改动的句子完全保持静止，仅变化句子原地交叉淡化；相对原稿新增的词可高亮显示，点击 **Copy** 即可取用当前版本。

- **客服回复与邮件撰写器**：在发送前快速微调语气、礼貌度与篇幅长短。
- **品牌语气调优工具**：让文案或运营团队直观对比同一封消息在不同语气下的表达效果。
- **无提示词快速改写**：当用户更倾向于通过几个清晰滑块而非编写复杂 Prompt 调整文本时使用。

## 何时不用

- **自由输入的开放式 AI 编辑**：需要完整提示词输入框时，请使用 [Ai composer](/arc/ai-composer) 或 [Chat thread](/arc/chat-thread)。
- **超长多页文档**：卡片专为几段以内的消息或回复场景设计。
- **逐行精确的代码或合同文本差异**：请使用 [Diff editor](/arc/diff-editor)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与写作类控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

在 `.awaui` 中传入 `Text`、`RecipientName`、`RecipientSubject` 与 `Model`（若未传 `Text` 但配置了 `Simulation`，则会播放离线模拟会话）：

```xml
@using AwA.Arc.Special.Ai

<ToneTuner
    RecipientName="Sofia Ramirez"
    RecipientSubject="Re: Duplicate charge on INV-20481"
    Model="Claude Sonnet 5.5"
    ShowChanges="true"
    Text="We noticed the duplicate charge on INV-20481 and have already initiated a full refund back to your card." />
```

### C# 代码配置与模型接入

将 `Rewrite` 委托接入你的模型服务。`ToneRewriteRequest` 会传入原稿 `Text`、目标 `Formality`（`0..2`）、`Detail`（`0..2`）、`Voice` 以及一份可直接作为系统/用户指令使用的 `Instructions`（已要求模型保留事实、数字与分段结构，便于按句对齐与淡入淡出）：

```csharp
using AwA.Arc.Special.Ai;

var tuner = new ToneTuner
{
    Text = draft,
    RecipientName = "Sofia Ramirez",
    RecipientSubject = "Re: Duplicate charge on INV-20481",
    Model = "Claude Sonnet 5.5",
    Rewrite = async (request, ct) =>
    {
        var response = await modelClient.CompleteAsync(request.Instructions, request.Text, ct);
        return response.Text;
    },
    OnValueChanged = (oldTone, newTone) => telemetry.Track("tone_dial_moved", newTone.ToString()),
    OnRewritten = (rewrittenText, settings, isSimulated) => SaveDraft(rewrittenText, settings),
    OnCopied = copied => Toast.Show("Copied reply to clipboard"),
};
```

## 示例

### 客户致歉信（多段落按句交叉淡化）

展示精心编写的多段落改写版本：未受旋钮影响的句子完全静止，仅发生变化的句子在原地执行 `100 ms` 淡出 → 原子替换 → `160 ms` 淡入，并配合圆角 `WordDiff` 差异词高亮。

<Demo name="Customer support apology (multi-paragraph crossfade)" />

### 窄屏堆叠与紧凑卡片

宽度低于 `520 px`（`IsStacked`）时，Formality 与 Detail 滑块自动转为上下堆叠，语气标签等宽铺满一行；低于 `400 px`（`IsCompact`）时，标签图标、头部改写词数徽章以及 Copy 按钮文字会自动隐藏，确保在窄列中无裁切。

<Demo name="Compact & stacked narrow card" />

## 结构与状态

1. **收件人头部**：首字母头像徽章、`RecipientName`、`RecipientSubject`（或旧版 `Subject`）以及保留式改写词数徽章（如 `"12 words changed"`）。
2. **语气预设标签**：位于 `role="group"` 容器内的切换按钮（默认提供 `Friendly`、`Confident`、`Empathetic`，可通过 `Presets` 替换）。点击会激活对应语气及预设滑块档位，再次点击则恢复 `ToneVoice.Neutral`。
3. **正式程度与详略滑块**：两个三档交互式 `role="slider"` 表面（`Casual / Balanced / Formal` 与 `Brief / Standard / Detailed`），配备 `0.18 s` 弹簧滑块、指针拖拽与键盘步进。
4. **内嵌消息正文区**：由 `ToneTunerMessageEngine` 绘制的保留式表面，针对当前正式程度与详略预留最高语气所需高度，变化时以 `0.26 s` 无回弹弹簧过渡，并在开启 `ShowChanges` 时高亮新增词。
5. **页脚操作栏**：礼貌实时状态区（`Original draft`、微光闪烁的 `Rewriting with …`、`Rewritten` 或带 **Retry** 的 `Couldn't rewrite`）、**Changes** 差异开关、**Reset** 重置按钮与 **Copy → Check** 变形按钮（保持 `1.6 s`）。

### 防抖、取消与模拟模式

每次调整后等待 `Debounce`（默认 `220 ms`）才会触发 `Rewrite`，旧请求在新的调整发生时会自动通过 `CancellationToken` 取消。当未设置 `Text` 且传入 `Simulation` 时，组件按预设 `ToneTunerVersion` 响应（未覆盖档位使用确定性规则生成），并可在 `Full` 动效下自动轮播展示不同语气直到首次用户交互（`AutoPlay`）。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。回调均采用标准 C# 委托（`Action<T>`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

所有动画由单个共享 `UIClock` 循环驱动，零逐帧 DOM 重建，并遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：

| 变化 | 完整 (`Full`) | 减弱 (`Reduced`) | 关闭 (`Off`) |
| --- | --- | --- | --- |
| 改写落定时的句子替换 | 变化句 `100 ms` 淡出后同帧原子替换并 `160 ms` 淡入；未改句静止 | 立即替换 | 立即替换 |
| 消息区域高度变化 | 切换正式程度或详略时以 `0.26 s` 无回弹弹簧过渡（同档各语气高度已预留） | 立即调整 | 立即调整 |
| 滑块游标移动 | 档位间 `0.18 s` 弹簧平滑滑动 | 直接跳至目标档 | 立即定位 |
| 状态与差异高亮 | `Rewriting` 微光扫过；`WordDiff` 高亮 `160 ms` 淡入淡出 | 短促淡化，无微光 | 立即切换 |
| 自动轮播导览 | 模拟模式下每 `3.2 s` 切换一种语气，直至首次指针或键盘交互 | 关闭 | 关闭 |

## 无障碍与键盘

- 语气标签位于名为 `"Voice"` 的 `role="group"` 中并报告 `aria-pressed`；差异开关使用 `role="switch"` 与 `aria-checked`。
- 两个滑块均使用 `role="slider"`，通过 `aria-valuemin="0"`、`aria-valuemax="2"`、`aria-valuenow` 与自然语言 `aria-valuetext`（如 `"Formal"`、`"Detailed"`）播报档位名称而非纯数字。
- 头部改写词计数徽章与图标配文字的状态标签确保改写结果和错误从不单靠颜色传递。
- 礼貌实时区域会播报改写完成（含当前参数及模拟提示）、恢复原稿与失败提示。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在语气预设标签、Formality 滑块、Detail 滑块、失败重试按钮、Changes 开关、Reset 与 Copy 之间移动焦点。 |
| `Enter` / `Space` | 切换聚焦的语气标签或 Changes 开关、重试失败请求、重置参数或复制当前文本。 |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | 让获得焦点的 Formality 或 Detail 滑块在三个档位（`0..2`）之间步进。 |
| `Home` / `End` | 将获得焦点的滑块直接跳至首档（`0`）或末档（`2`）。 |

## 响应式与性能说明

- **响应式断点**：卡片在 `640 px` 内自适应宽度。宽度低于 `520 px`（`IsStacked`）时，双滑块转为垂直堆叠，预设标签均分一行，状态条隐藏参数后缀；宽度低于 `400 px`（`IsCompact`）时，自动隐藏标签图标、头部改写词数和 Copy 文字，在 `360 px` 窄列中依旧不溢出。
- **零逐帧 DOM 重建**：滑块轨道、按句交叉淡化、词级高亮、微光状态与 Copy → Check 变形均绘制在保留式 `DrawingSurface` 上，`BuildCount` 保持恒定。

## API 参考

`ToneTuner` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | `Full` 动效下播放 `Simulation` 时是否自动轮播预设语气，直到首次用户交互。 |
| `ContainerWidthOverride` | `double?` | `null` | 用于测试 `< 520 px` 堆叠与 `< 400 px` 紧凑断点的显式宽度覆盖（px）。 |
| `Debounce` | `TimeSpan` | `220 ms` | 最后一次调整旋钮后等待触发 `Rewrite` 的防抖静默时长。 |
| `Labels` | `ToneTunerLabels` | `Default` | 旋钮名称、档位名称、状态文案与语音播报的完整本地化表。 |
| `Model` | `string?` | `null` | 改写进行时状态栏中显示的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例动效覆盖（`Full` / `Reduced` / `Off`）；为 `null` 时跟随 `ArcThemeManager`。 |
| `OriginalText` | `string` | `"We are moving the v2.4 launch..."` | 未设置 `Text` 与 `Simulation` 时的旧版原始草稿回退属性。 |
| `RecipientName` | `string` | `"Alex Rivera"` | 显示在头部（配首字母头像）的收件人姓名。 |
| `RecipientSubject` | `string?` | `null` | 显示在收件人下方的主题行（优先级高于 `Subject`）。 |
| `ShowChanges` | `bool` | `true` | 是否通过 `WordDiff` 高亮相对原稿新增的词汇。 |
| `SimulatedLatency` | `TimeSpan` | `650 ms` | 未传入 `Rewrite` 或 `Simulation.Latency` 时的模拟延迟。 |
| `Simulation` | `ToneTunerSimulation?` | `null` | 离线演示会话数据，包含收件人、模型、预设版本与延迟。 |
| `Subject` | `string` | `"Release timeline update"` | `RecipientSubject` 的旧版兼容别名。 |
| `Text` | `string?` | `null` | 要调节语气的原始草稿；优先于 `Simulation` 与 `OriginalText`。 |
| `Value` | `ToneSettings` | `ToneSettings.Default` | 当前 `Formality`（`0..2`）、`Detail`（`0..2`）与 `Voice` 设定。 |
| `Presets` | `IReadOnlyList<TonePreset>?` | `TonePreset.Defaults` | 语气预设按钮列表（默认 `Friendly`、`Confident`、`Empathetic`）。 |
| `OnCopied` | `Action<string>?` | `null` | 用户复制当前展示文本时触发。 |
| `OnCopy` | `Action<string>?` | `null` | `OnCopied` 的旧版兼容别名。 |
| `OnReady` | `Action<ToneTuner>?` | `null` | 挂载完成后触发一次，传出当前 `ToneTuner` 实例。 |
| `OnRewritten` | `Action<string, ToneSettings, bool>?` | `null` | 改写结果落定时触发，参数为 `(text, settings, isSimulated)`。 |
| `OnToneChanged` | `Action<ToneSettings, string>?` | `null` | 旧版兼容回调：语气改变或改写完成时触发。 |
| `OnValueChanged` | `Action<ToneSettings, ToneSettings>?` | `null` | 防抖前每次旋钮调整立即触发，参数为 `(oldSettings, newSettings)`。 |
| `Rewrite` | `Func<ToneRewriteRequest, CancellationToken, Task<string>>?` | `null` | 异步模型改写回调；被新调整取代时自动取消令牌。 |
| `Rewriter` | `Func<string, ToneSettings, string>?` | `null` | 旧版同步改写回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根节点的未匹配属性集合。 |
| `Announcement` | `string` | `—` | 只读属性，返回最新一条实时区域播报文本。 |
| `ChangedWords` | `int` | `0` | 只读属性，返回相对原稿发生变化或新增的词数。 |
| `DisplayedText` | `string` | `—` | 只读属性，返回当前展示在消息区域中的文本。 |
| `IsCompact` | `bool` | `false` | 只读属性，表示是否处于 `< 400 px` 紧凑布局。 |
| `IsStacked` | `bool` | `false` | 只读属性，表示是否处于 `< 520 px` 堆叠布局。 |
| `IsTouring` | `bool` | `false` | 只读属性，表示 `AutoPlay` 导览轮播是否正在运行。 |
| `IsWaitingForDebounce` | `bool` | `false` | 只读属性，表示是否正等待防抖计时结束。 |
| `Status` | `ToneTunerStatus` | `Original` | 只读属性，返回当前改写状态（`Original`、`Rewriting`、`Rewritten`、`Failed`）。 |
| `TourStopped` | `bool` | `false` | 只读属性，表示自动导览是否已被用户交互停止。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整按句交叉淡化、`0.26 s` 高度弹簧、`0.18 s` 滑块弹簧与自动轮播。 |
| `Reduced` | `1` | 减弱动效：保留短促透明度淡化，无位移动画且停用自动轮播。 |
| `Off` | `2` | 关闭动效：正文替换、滑块游标与差异高亮立即完成。 |

### `TonePreset`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Voice` | `ToneVoice` | `—` | 激活该预设标签时应用的目标品牌语气。 |
| `Label` | `string` | `—` | 标签按钮显示的文本；为空时使用 `Labels.VoiceName(Voice)`。 |
| `Formality` | `int` | `—` | 选中该预设时同步设定的正式程度档位（`0..2`）。 |
| `Detail` | `int` | `—` | 选中该预设时同步设定的详略档位（`0..2`）。 |
| `Icon` | `SvgDocument?` | `null` | 可选 `24 × 24` 描边图标；为 `null` 时使用语气默认图标。 |

### `ToneRewriteRequest`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | 作为每次改写输入源的规范化原始草稿。 |
| `Settings` | `ToneSettings` | `—` | 本次请求的目标 `ToneSettings` 组合。 |
| `Formality` | `int` | `—` | 目标正式程度档位（`0 = Casual`、`1 = Balanced`、`2 = Formal`）。 |
| `Detail` | `int` | `—` | 目标详略档位（`0 = Brief`、`1 = Standard`、`2 = Detailed`）。 |
| `Voice` | `ToneVoice` | `—` | 目标品牌语气（`Neutral`、`Friendly`、`Confident`、`Empathetic`）。 |
| `Instructions` | `string` | `—` | 现成的系统/用户提示指令，明确目标语气并要求保留事实、数字与分段格式。 |

### `ToneSettings`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Formality` | `int` | `1` | 正式程度档位（`0..2`）。 |
| `Detail` | `int` | `1` | 详略程度档位（`0..2`）。 |
| `Voice` | `ToneVoice` | `Neutral` | 选中的品牌语气预设。 |

### `ToneTunerLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Voice` | `string` | `"Voice"` | 语气标签分组的无障碍 `aria-label`。 |
| `Formality` | `string` | `"Formality"` | 正式程度滑块的可见与无障碍标签。 |
| `Detail` | `string` | `"Detail"` | 详略滑块的可见与无障碍标签。 |
| `FormalityLevels` | `IReadOnlyList<string>` | `["Casual", "Balanced", "Formal"]` | 正式程度 `0..2` 档位对应的显示与朗读文本。 |
| `DetailLevels` | `IReadOnlyList<string>` | `["Brief", "Standard", "Detailed"]` | 详略程度 `0..2` 档位对应的显示与朗读文本。 |
| `VoiceName` | `Func<ToneVoice, string>` | `—` | 格式化各个 `ToneVoice` 枚举成员显示名称的函数。 |
| `Changes` | `string` | `"Changes"` | 页脚差异高亮开关的标签文本。 |
| `Reset` | `string` | `"Reset"` | 恢复 `ToneSettings.Default` 的重置按钮文本。 |
| `Copy` | `string` | `"Copy"` | 复制按钮常态文本。 |
| `Copied` | `string` | `"Copied"` | 复制完成后的确认文本。 |
| `OriginalDraft` | `string` | `"Original draft"` | 旋钮处于起始默认值时的页脚状态文本。 |
| `Rewriting` | `Func<string, string>` | `—` | 改写进行中结合 `Model` 格式化微光状态文本的函数。 |
| `Rewritten` | `string` | `"Rewritten"` | 改写结果落定后的页脚状态文本。 |
| `Failed` | `string` | `"Couldn't rewrite"` | `Rewrite` 抛出异常时的页脚状态文本。 |
| `Retry` | `string` | `"Retry"` | 显示在 `Failed` 旁的内联重试按钮文本。 |
| `ChangedWords` | `Func<int, string>` | `—` | 格式化头部变化词数徽章文本（如 `"12 words changed"`）。 |
| `Settings` | `Func<ToneSettings, ToneTunerLabels, string>` | `—` | 格式化状态栏后的参数后缀（处于 `Neutral` 时省略语气名称）。 |
| `Landed` | `Func<string, bool, string>` | `—` | 改写落定后播报的实时区域文本（包含参数与模拟标识）。 |
| `BackToOriginal` | `string` | `"Back to original draft"` | 回到 `ToneSettings.Default` 时的实时区域播报。 |
| `FailedAnnouncement` | `Func<string, string>` | `—` | 改写失败时播报错误消息的实时区域格式化函数。 |

### `ToneTunerSimulation`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string?` | `null` | 在 `ToneSettings.Default` 下显示的原始草稿（空行分段）。 |
| `Versions` | `IReadOnlyList<ToneTunerVersion>?` | `null` | 按 `ToneSettings` 匹配的预设改写版本；缺失档位使用内置规则生成。 |
| `RecipientName` | `string?` | `null` | 未显式设置 `ToneTuner.RecipientName` 时显示的收件人姓名。 |
| `RecipientSubject` | `string?` | `null` | 未显式设置 `ToneTuner.RecipientSubject` 时显示的主题。 |
| `Model` | `string?` | `null` | 模拟改写运行时在状态栏中展示的模型名称。 |
| `Latency` | `TimeSpan` | `650 ms` | 模拟模型改写的响应延迟；设为 `TimeSpan.Zero` 可立即返回。 |

### `ToneTunerStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Original` | `0` | 展示未修改的原始草稿（处于 `ToneSettings.Default`）。 |
| `Rewriting` | `1` | 正处于防抖等待或异步 `Rewrite` 执行中。 |
| `Rewritten` | `2` | 最新一次改写结果已落定显示。 |
| `Failed` | `3` | 最近一次改写抛出错误，点击重试可重新执行当前设定。 |

### `ToneTunerVersion`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Settings` | `ToneSettings` | `—` | 该预设改写版本对应的语气配置。 |
| `Text` | `string` | `—` | 与原稿保持相同段落结构的改写正文，确保仅变化句平滑淡入淡出。 |

### `ToneVoice`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Neutral` | `0` | 无特定品牌语气，保持原稿基线表达。 |
| `Friendly` | `1` | 温暖、亲切且易于沟通的表达风格。 |
| `Confident` | `2` | 直接、笃定且不拖泥带水的表达风格。 |
| `Empathetic` | `3` | 先同理回应读者感受，再陈述事实的表达风格。 |

## 相关组件

- [Ai composer](/arc/ai-composer)：面向开放式自然语言指令的 AI 写作输入框。
- [Diff editor](/arc/diff-editor)：适合代码与合同精确逐行比对的差异编辑器。
- [Slider](/arc/slider)：独立的三段或连续数值滑块控件。
- [Switch](/arc/switch)：语义清晰的无障碍二元开关。
- [Copy button](/arc/copy-button)：带即时对勾反馈的复制按钮。

## 源码

- `src/AwA.Arc.Special.Ai.Writing/Ai/ToneTuner.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
