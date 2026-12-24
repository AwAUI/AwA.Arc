---
title: "AI translate"
summary: "内联 AI 实时翻译卡片：滑动语言胶囊切换、源语言自动检测、变暗原文上的逐句流式译文替换、已缓存原文/译文一键切换与复制确认。"
---

<Demo name="Inline AI translator with gliding language pills" />

## 何时使用

`AiTranslate` 在产品上下文中就地翻译一条消息、评论或更新公告，无需跳转页面。段落上方显示作者署名与检测到的/指定的源语言标签；下方提供滑动语言胶囊、`Original` ↔ `Translated` 切换开关、`Copy` → `Check` 复制按钮以及注明模型名称的状态行。选择目标语言后，屏幕上原有文本先变暗，译文按句子节奏就地流式替换（每开始一句新译文便退去一句旧文，同时段落高度以弹簧平滑伸缩）；已完成的译文自动缓存，来回切换时立即交叉淡化呈现。

- **多语言评论、工单与团队消息**：让读者直接在原文卡片内切换母语译文，并随时一键还原原文。
- **跨地区发布说明与产品公告**：只需维护一种主要语言文本，即可为不同地区用户提供内联语言胶囊（`English`、`Deutsch`、`Français`、`Español`、`日本語`、`Português`）。
- **可撤销的流式翻译体验**：流式写入期间保留变暗原文对照，快速切换语言时自动取消旧请求。

## 何时不用

- **整站界面与菜单多语言本地化**：应用自身的导航栏、对话框与按钮请使用本地化资源框架。
- **带标题与列表的长篇富文本文档**：`AiTranslate` 面向单段消息或公告；多章节协作改写请使用 [Agent cursor](/arc/agent-cursor)。
- **实时语音字幕或持续追加信息流**：语音转写或持续刷新的实时流请使用专门的实时流视图。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

在 `.awaui` 标记中配置 `<AiTranslate>` 的文本、作者信息与模型名称：

```xml
@using AwA.Arc.Special.Ai

<AiTranslate
    Text="Version 4.2 ships today with faster cold starts and offline drafts."
    AuthorName="Kenji Sato"
    AuthorRole="Release Lead"
    Timestamp="14:22"
    ModelName="Arc Translate · Sonnet"
    SourceLanguage="AiTranslateLanguage.English" />
```

在 C# 中提供 `Text` 并将 `Translator` 接入异步流式翻译接口（务必向底层请求传递 `request.CancellationToken`，以便用户切换语言或查看原文时及时中止旧请求）：

```csharp
var card = new AiTranslate
{
    Text = message.Body,
    Author = new AiTranslateAuthor { Name = message.Author, Role = message.Role },
    Timestamp = "14:22",
    ModelName = "Gemini 3.8 Flash",
    OnLanguageChanged = (lang, isOriginal) => SavePreference(lang, isOriginal),
    OnTranslated = (lang, text) => CacheTranslation(message.Id, lang, text),
    Translator = TranslateAsync,
};

async IAsyncEnumerable<string> TranslateAsync(AiTranslateRequest request)
{
    await foreach (var delta in model.StreamAsync(request.Text, request.From, request.To, request.CancellationToken))
    {
        yield return delta;
    }
}
```

未接入 `Translator` 时，组件会流式回放预设的 `Translations` 或执行 `Simulation`（`AiTranslateSimulation`）；若 `Text` 与 `Simulation` 均未提供，卡片渲染为空状态并禁用语言选择直至传入文本。

### 结构

1. **作者署名与语言标签**：首字母/图片头像、作者名、角色、`Timestamp`，以及右侧源语言标签（未设 `SourceLanguage` 时显示 `"Detected · French"`，显式设置时显示 `"Written in French"`；`HideAuthor="true"` 可隐藏署名行）。
2. **流式段落区（`AiTranslateParagraphEngine`）**：基于保留式绘图表面渲染文本——翻译启动时旧文本在 200 ms 内变暗至 45%，新译文随分块到达逐句退去旧句子。
3. **滑动语言胶囊与操作区**：带 0.24 秒滑动高亮药丸的语言切换器、`Original` ↔ `Translated` 切换按钮、`Copy` → `Check` 复制按钮（保持 1.8 秒确认态）以及失败后的 `Retry` 按钮。
4. **状态行**：模型图标配交叉淡化状态文本（`ModelName`、`"Translating to German"`、`"Translated from French"`、`"Showing original"` 或警示图标 + `"Couldn't translate"`）。

### 多句法语自动检测与高度弹簧

<Demo name="Multi-sentence French auto-detection & height spring" />

当 `SourceLanguage` 为 `null` 时，`AiTranslate` 会执行轻量级语种识别并在尾部标签展示 `"Detected · French"`。在法语、英语、日语之间切换多句段落时，可观察到旧句子逐句退隐、段落高度沿 0.24 秒无回弹弹簧平滑适配，以及切回已缓存语种时的瞬间交叉淡化。代码中可随时调用 `SelectLanguage(lang)`、`Pick(lang)`、`ToggleOriginal()`、`Retry()` 与 `CopyText()`。

### 紧凑宽度与减弱动效

<Demo name="Compact width & Reduced motion" />

`AiTranslate` 按自身宽度自适应（最大 620 px，可通过 `ContainerWidthOverride` 固定测试宽度）。宽度低于 `NarrowWidth`（默认 `470 px`）时内边距收紧且状态行折至操作控件下方；低于 `CompactWidth`（默认 `380 px`）时源语言标签自动精简为纯语言名称（如 `"French"`）。在 `ArcMotionLevel.Reduced` 或 `Off` 下，高度弹簧与交叉淡化直接落位，且自动导览仅播放一轮。

### 组合与外壳属性

`AiTranslate` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **按句推进的流式替换**：开始翻译时原文在 200 ms 内暗淡至 45%，随后每 34 ms 写入一块并伴随 140 ms 逐块淡入，每开启一句新译文即撤去一句变暗旧句。
- **胶囊与高度弹簧**：语言选中胶囊与段落高度均由 0.24 秒无过冲临界阻尼弹簧驱动。
- **交叉淡化与复制变形**：缓存译文、原文切换与状态文字均以交叉淡化过渡（100 ms 淡出 / 160 ms 淡入并上移 2 px）；点击 `Copy` 后按钮变形为对勾并保持 1.8 秒。
- **主题与时钟规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）及 `MotionLevelOverride`，由 AwAUI `UIClock` 驱动。

## 无障碍与键盘

- **区域语义与忙碌状态**：外层卡片以作者署名命名为 `role="region"`，段落表面在流式翻译期间更新 `aria-busy`。
- **礼貌型实时播报**：开始翻译、完成翻译、显示原文、翻译失败以及模拟运行提示（`"Simulated, nothing was sent"`）通过 `aria-live="polite"` 播报。
- **按压状态与非纯色反馈**：语言胶囊与 `Original` 开关维护 `aria-pressed`，出错时以警示图标搭配明确错误文案和 `Retry` 按钮。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在各语言胶囊按钮、`Original` 切换按钮、`Copy` 按钮及出错后的 `Retry` 按钮间移动焦点。 |
| `Enter` / `Space` | 选中当前聚焦语言、切换原文与译文、复制当前可见文本或重试失败的翻译。 |

## API 参考

`AiTranslate` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Author` | `AiTranslateAuthor?` | `null` | 显示在署名行中的作者信息（`Name`、`Role` 与可选 `AvatarUrl`）。 |
| `AuthorName` | `string` | `"Kenji Sato"` | 未设置 `Author` 与 `Simulation` 时的默认作者名称简写。 |
| `AuthorRole` | `string` | `"Release Lead"` | 未设置 `Author` 与 `Simulation` 时的默认作者角色简写。 |
| `AutoPlay` | `bool?` | `null` | 是否自动轮播各目标语言，直至首次鼠标或键盘交互。 |
| `CompactWidth` | `double` | `380` | 源语言标签精简为纯语言名的宽度阈值（默认 380 px）。 |
| `ContainerWidthOverride` | `double?` | `null` | 可选容器逻辑像素宽度覆盖值，用于确定性响应式测试。 |
| `HideAuthor` | `bool` | `false` | 设为 `true` 时即使存在默认 `AuthorName` 也隐藏作者署名行。 |
| `IsSimulated` | `bool?` | `null` | 是否在播报末尾附加 `"Simulated, nothing was sent"`；未接入 `Translator` 时默认 `true`。 |
| `Labels` | `AiTranslateLabels` | `Default` | 全部界面文案、语言名称与无障碍播报的本地化配置表。 |
| `ModelName` | `string?` | `"Arc Translate · Sonnet"` | 空闲状态行中署名的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选单实例动效级别覆盖（`Full`、`Reduced` 或 `Off`）。 |
| `NarrowWidth` | `double` | `470` | 收紧内边距并将状态行换行至操作栏下方的宽度阈值（默认 470 px）。 |
| `Simulation` | `AiTranslateSimulation?` | `null` | 内置或自定义模拟会话，包含原文、署名、译文与自动导览队列。 |
| `SourceLanguage` | `AiTranslateLanguage?` | `null` | 显式源语言（`"Written in …"`）；为 `null` 时自动检测（`"Detected · …"`）。 |
| `Text` | `string?` | `null` | 原始消息文本；赋入新文本会自动清空已缓存译文。 |
| `Timestamp` | `string?` | `"14:22"` | 显示在署名角色后的时间戳文本。 |
| `Value` | `AiTranslateLanguage?` | `null` | 受控目标语言；为 `null` 或等于源语言时显示原文。 |
| `Languages` | `IReadOnlyList<AiTranslateLanguage>?` | `null` | 按顺序提供的目标语言胶囊列表；默认包含全部 6 种语言。 |
| `Translations` | `IReadOnlyDictionary<AiTranslateLanguage, string>?` | `null` | 未提供异步 `Translator` 时用于流式回放的预置译文字典。 |
| `OnCopy` | `Action<string>?` | `null` | 点击 `Copy` 时触发，传入当前可见文本。 |
| `OnLanguageChanged` | `Action<AiTranslateLanguage, bool>?` | `null` | 用户选择语言或切换原文时触发：`(language, isOriginal)`。 |
| `OnReady` | `Action<AiTranslate>?` | `null` | 组件挂载完成后触发一次，传入当前实例引用。 |
| `OnTranslated` | `Action<AiTranslateLanguage, string>?` | `null` | 某语种流式翻译完成并写入缓存时触发。 |
| `OnTranslationFailed` | `Action<AiTranslateFailedEvent>?` | `null` | 翻译抛出异常时触发（取消请求不触发）。 |
| `Translator` | `Func<AiTranslateRequest, IAsyncEnumerable<string>>?` | `null` | 异步流式翻译委托，接收 `Text`、`From`、`To` 与 `CancellationToken`。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `BuildCount` | `int` | `0` | 用于诊断的只读结构构建计数。 |
| `DisplayedText` | `string` | `""` | 段落表面当前实际显示的只读文本。 |
| `EffectiveSourceLanguage` | `AiTranslateLanguage` | `English` | 当前生效的源语言（显式指定或自动检测结果）。 |
| `FailureMessage` | `string?` | `null` | 最近一次失败翻译捕获的只读错误消息。 |
| `HasActiveTimer` | `bool` | `false` | `UIClock` 动画计时器是否正在运行的只读标志。 |
| `IsCompact` | `bool` | `false` | 宽度低于 `CompactWidth` 时的只读紧凑标志。 |
| `IsCopied` | `bool` | `false` | 复制确认对勾是否处于显示期间的只读标志。 |
| `IsNarrow` | `bool` | `false` | 宽度低于 `NarrowWidth` 时的只读窄屏标志。 |
| `LastTranslated` | `AiTranslateLanguage?` | `null` | 最近一次翻译或缓存的非原文语种。 |
| `ShownLanguage` | `AiTranslateLanguage` | `English` | 当前屏幕上所展示文本的语言。 |
| `ShownText` | `string` | `""` | 当前所展示语种的完整目标文本。 |
| `State` | `AiTranslateState` | `Original` | 当前生命周期状态（`Original`、`Translating`、`Translated`、`Failed`）。 |
| `StreamedText` | `string` | `""` | 当前已接收到的流式累计文本。 |
| `TranslatingTo` | `AiTranslateLanguage?` | `null` | 在 `State == Translating` 时正在翻译的目标语种。 |

## 配套类型

### `AiTranslateAuthor` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在署名行与首字母头像中的作者姓名。 |
| `Role` | `string?` | `null` | 可选显示在姓名后的角色或头衔。 |
| `AvatarUrl` | `string?` | `null` | 可选头像图片 URI；省略时渲染首字母头像。 |

### `AiTranslateFailedEvent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `From` | `AiTranslateLanguage` | `—` | 失败请求的源语言。 |
| `To` | `AiTranslateLanguage` | `—` | 失败请求的目标语言。 |
| `Message` | `string` | `—` | 用作状态提示的可读错误描述。 |
| `Exception` | `Exception?` | `null` | `Translator` 抛出的底层异常（如有）。 |

### `AiTranslateLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Translate` | `string` | `"Translate"` | 原文状态下语言选择器的引导标签。 |
| `TranslateTo` | `string` | `"Translate to"` | 语言胶囊选择器分组的无障碍名称。 |
| `Original` | `string` | `"Original"` | 标示源语言胶囊的文案。 |
| `ShowOriginal` | `string` | `"Show original"` | 查看译文时显示原文按钮文本。 |
| `ShowTranslation` | `string` | `"Show translation"` | 查看原文且已有缓存译文时切换按钮文本。 |
| `Retry` | `string` | `"Retry"` | 翻译失败后重试按钮文本。 |
| `Failed` | `string` | `"Couldn't translate"` | 翻译出错时的状态文案。 |
| `ShowingOriginal` | `string` | `"Showing original"` | 切回原文时状态行显示文案。 |
| `Copy` | `string` | `"Copy"` | 复制按钮无障碍名称。 |
| `Copied` | `string` | `"Copied"` | 复制成功确认期间按钮无障碍名称。 |
| `TranslatingTo` | `Func<string, string>` | `—` | 翻译进行中状态格式化函数（如 `"Translating to German"`）。 |
| `TranslatedFrom` | `Func<string, string>` | `—` | 翻译完成状态格式化函数（如 `"Translated from French"`）。 |
| `Simulated` | `string` | `"Simulated, nothing was sent"` | 模拟模式下附加到实时播报中的提示后缀。 |
| `Detected` | `Func<string, string>` | `—` | 自动检测语种标签格式化函数（`"Detected · French"`）。 |
| `WrittenIn` | `Func<string, string>` | `—` | 显式源语言标签格式化函数（`"Written in French"`）。 |
| `Missing` | `Func<string, string>` | `—` | 缺少 `Translator` 且未提供该语种译文时的错误格式化函数。 |
| `Region` | `Func<string, string>` | `—` | 根据作者名生成卡片无障碍区域名称的函数。 |
| `LanguageName` | `Func<AiTranslateLanguage, string>` | `—` | 用于状态行与源语言标签的英文语种名称格式化函数。 |
| `NativeName` | `Func<AiTranslateLanguage, string>` | `—` | 用于语言胶囊的本地语种自称格式化函数（如 `"Deutsch"`、`"日本語"`）。 |

### `AiTranslateLanguage` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `English` | `0` | 英语（`en`）。 |
| `German` | `1` | 德语 / Deutsch（`de`）。 |
| `French` | `2` | 法语 / Français（`fr`）。 |
| `Spanish` | `3` | 西班牙语 / Español（`es`）。 |
| `Japanese` | `4` | 日语 / 日本語（`ja`）。 |
| `Portuguese` | `5` | 葡萄牙语 / Português（`pt`）。 |

### `AiTranslateRequest` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | 待翻译的源语言原文文本。 |
| `From` | `AiTranslateLanguage` | `—` | 解析得到的源语言。 |
| `To` | `AiTranslateLanguage` | `—` | 请求翻译的目标语言。 |
| `CancellationToken` | `CancellationToken` | `—` | 切换语言、切回原文或组件卸载时触发取消的令牌。 |

### `AiTranslateSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Text` | `string?` | `null` | 模拟原始消息文本。 |
| `SourceLanguage` | `AiTranslateLanguage?` | `null` | 模拟源语言；为 `null` 时自动检测。 |
| `Translations` | `IReadOnlyDictionary<AiTranslateLanguage, string>?` | `null` | 选择语言时流式回放的预置译文字典。 |
| `Author` | `AiTranslateAuthor?` | `null` | 署名行中展示的模拟作者；为 `null` 时隐藏署名。 |
| `Timestamp` | `string?` | `null` | 作者角色后显示的模拟时间戳。 |
| `ModelName` | `string?` | `null` | 组件未设置 `ModelName` 时展示的模型名称。 |
| `Tour` | `IReadOnlyList<AiTranslateLanguage>?` | `null` | `AutoPlay` 依次轮播的语言序列；为 `null` 时遍历所有已有译文的语种。 |

### `AiTranslateState` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Original` | `0` | 当前展示源语言原文。 |
| `Translating` | `1` | 正在变暗的原文上方流式写入新译文。 |
| `Translated` | `2` | 展示已完成或已缓存的译文。 |
| `Failed` | `3` | 翻译失败，恢复上一版文本并显示 `Couldn't translate` 与 `Retry`。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整滑动胶囊弹簧、0.24 秒高度弹簧、原文变暗与分段淡入。 |
| `Reduced` | `1` | 减弱动效：高度与胶囊直接落位，配合短交叉淡化且自动导览只播放一轮。 |
| `Off` | `2` | 立即切换状态，无动画也无活动计时器。 |

## 相关组件

- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Dropdown menu](/arc/dropdown-menu)：用于次级选项列表的紧凑下拉菜单浮层。
- [Badge](/arc/badge)：类似语言标签的小型内联状态徽章。
- [Agent cursor](/arc/agent-cursor)：带协作光标覆盖层的 AI 文档改写卡片。

## 源码

- `src/AwA.Arc.Special.Ai.Writing/Ai/AiTranslate.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
