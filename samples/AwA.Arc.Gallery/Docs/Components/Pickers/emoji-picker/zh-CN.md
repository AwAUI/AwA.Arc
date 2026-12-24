---
title: "表情选择器 (EmojiPicker)"
summary: "支持搜索的 9 列虚拟化表情网格，集成 6 种肤色修饰、分类标签栏、最近使用与实时预览底栏。"
---

<Demo name="Chat composer" />

## 何时使用

`EmojiPicker` 是一个 `352px` 宽的浮起面板，内置完整的 Unicode 16.0 + CLDR 英文数据集（`1,905` 个表情，分为 `9` 大类），也支持传入自定义表情集。顶部搜索框基于倒排索引即时过滤，Fitzpatrick 肤色选择器可跨 ZWJ/VS16 序列统一切换人物与手势肤色，分类标签栏带弹簧滑动指示条，高度 `288px` 的虚拟化网格仅渲染可视行外加 `2` 行预加载行，底部独立的 `40px` 预览区实时展示悬停或键盘聚焦的表情详情。

- **聊天输入框与评论回复**：嵌入消息栏旁的[弹出框](/arc/popover)中，让用户在不打断当前对话上下文的情况下快速插入表情回应。
- **频道图标、标签与工作区徽章**：为频道、文档或自定义视图挑选标识表情，并通过 `OnRecentChanged` 持久化用户的最近使用（LRU）列表。
- **受控回应面板或本地化界面**：传入精简的 `Entries` 列表与本地化的 `EmojiPickerLabels`，将选择范围限定为团队认可的回应集并统一界面文案。

## 何时不用

- **仅提供 3–6 个固定快捷回应**：请直接渲染成排的快捷按钮，不必为了一个“点赞”展开完整表情目录。
- **要求跨平台视觉完全一致的界面图标**：Emoji 字形依赖操作系统自带字体，在 macOS、Windows 与 Linux 上外观各异；界面功能图标请使用 Arc 矢量图标。
- **正文内嵌 `@` 提及或结构化令牌**：若需要在文本流中插入可交互芯片，请改用[提及输入](/arc/mention-input)或[令牌文本编辑器](/arc/token-text-editor)。
- **在几个固定模式间切换**：请改用[分段控制器](/arc/segmented-control)。

## 用法

安装 `AwAUI.Arc.Pro`，并在应用启动时注册 Arc 主题令牌与 Pro 控件：

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
AwA.Arc.Pro.ArcProControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Pro

<EmojiPicker InitialRecent="@_recents"
             SkinTone="@_tone.Value"
             OnSkinToneChanged="@(t => _tone.Value = t)"
             OnEmojiSelected="@(info => InsertEmoji(info.Emoji))" />

@code {
    readonly string[] _recents = ["🚀", "✨", "👍", "🔥", "🎉", "✅"];
    readonly State<EmojiSkinTone> _tone = new(EmojiSkinTone.Default);
}
```

### C# 用法

```csharp
using AwA.Arc.Pro;

var picker = new EmojiPicker
{
    InitialRecent = ["🚀", "✨", "👍", "🔥", "🎉", "✅"],
    MaxEmojiVersion = 15.0,
    MaxRecent = 24,
    OnEmojiSelected = info => composerText += info.Emoji,
    OnRecentChanged = recents => SaveRecentEmoji(recents),
};
```

### 结构

1. **搜索栏与肤色触发器**（`IsSearchVisible = true`）：包含支持一键清空的倒排索引搜索框（`data-slot="arc-emoji-search"`）与 `32px` 手势触发按钮（`data-slot="arc-emoji-tone-trigger"`），点击展开 6 种 Fitzpatrick 肤色单选条（`Default`、`Light`、`MediumLight`、`Medium`、`MediumDark`、`Dark`）。
2. **分类标签栏**（`data-slot="arc-emoji-tabs"`）：按激活分节排列的图标标签（`Recent`、`Smileys`、`People`、`Nature`、`Food`、`Travel`、`Activities`、`Objects`、`Symbols`、`Flags`），底部配有弹簧驱动的 `2px` 强调色指示条（`data-slot="arc-emoji-tab-indicator"`）。搜索时标签栏不透明度降至 `50%`。
3. **虚拟化表情网格与吸顶标题**（`data-slot="arc-emoji-grid-host"`）：高 `288px` 的 `9` 列 × `36px` 单元格可滚动视口（`EmojiVirtualGrid`），顶部叠加吸顶分节标题（`EmojiPinnedHeader`），在下一分节滚入时平滑顶出。
4. **悬停/聚焦预览底栏**（`IsPreviewVisible = true`，`data-slot="arc-emoji-preview"`）：独立的 `40px` 底栏，展示放大后的 `24px` 表情、名称 `DisplayName`、短代码以及当前肤色或关键词；空闲时显示 `Labels.PreviewHint`。

### Unicode 版本门控与肤色修饰

内置数据涵盖 Unicode 16.0，但实际渲染字形依赖宿主系统字体。`MaxEmojiVersion` 默认为 `15.0`，可自动过滤掉部分系统尚未支持的较新表情或双人握手肤色组合（例如将版本调低到 `13.0` 会过滤 Unicode 14.0 新增的 `🫠` 与握手肤色变体）。面向最新系统时可提升至 `16.0`。

`SkinTone` 会对所有支持肤色的条目（包括复杂的 ZWJ 与 VS16 序列）生效，并在用户切换肤色时触发 `OnSkinToneChanged`。

### 最近使用（LRU）追踪

每次选中表情时，组件都会将基础字形移至最近使用列表前端（上限由 `MaxRecent` 控制，默认 `24`）并触发 `OnRecentChanged`。可通过 `InitialRecent` 恢复持久化记录，或将 `MaxRecent` 设为 `0` 隐藏“最近使用”分组。

### 编程辅助方法

- **`FocusSearch()`**：将键盘焦点移入搜索框（若隐藏了搜索栏，则聚焦网格视口）。
- **`ScrollToCategory(EmojiCategory)`**：清空当前搜索词、激活目标分类标签并平滑滚动至对应分节。
- **`EmojiPicker.SearchCatalog(query, maxEmojiVersion)`** 与 **`EmojiPicker.ApplySkinTone(glyph, tone, maxEmojiVersion)`**：静态工具方法，可在组件外复用内置倒排索引检索与肤色合成能力。

## 示例

### 交互式演练场与版本门控

实时调节 `MaxEmojiVersion`（`13.0` 至 `16.0`）、`SkinTone`、`MaxRecent`、搜索栏及预览底栏的可见性，直观观察版本门控如何同时过滤新版表情与新版肤色变体。

<Demo name="Interactive playground & version gating" />

### 自定义数据集与本地化标签

传入精选 `Entries` 与自定义 `EmojiPickerLabels`，将选择器定制为特定表情回应栏、工单标记面板或中文等本地化界面。

<Demo name="Custom catalog & localized labels" />

### 最佳实践

- **结合 `InitialRecent` 与 `OnRecentChanged` 持久化**：保存用户的常用表情顺序可大幅减少高频沟通场景的查找步骤。
- **隔离高频悬停与滚动重建**：`EmojiPreviewFooter`、`EmojiCategoryTabsView`、`EmojiPinnedHeader` 与 `EmojiVirtualGrid` 各自监听独立的局部刷新计数，鼠标掠过单元格或滚动列表时不会触发外层 `EmojiPicker` 重建。
- **整体替换 `Labels`**：进行多语言适配时建议传入完整的 `EmojiPickerLabels` 实例（或接入 `ArcLocalization` 资源目录），确保搜索占位、分节标题、肤色名称与读屏播报保持同一语言。

## 动效

- **分类滚动与标签指示条**：点击分类标签时，网格通过 `EmojiSpringDriver`（`ArcSpring.Smooth`）平滑滚动，底部的 `2px` 指示条通过 `ArcSpring.Snappy` 滑向目标标签；用户滚轮滑动会立即接管并停止程序化滚动弹簧。
- **肤色条展开**：打开 6 肤色选择器时，以 `ArcSpring.Snappy` 驱动透明度、纵向位移与缩放进入。
- **动效等级响应**：遵循 `ArcThemeManager.MotionLevel`（`Full` 启用弹簧动画；`Reduced` 与 `Off` 立即跳转滚动位置与指示条变换）。

## 无障碍与键盘

- **语义角色**：分类条声明 `role="tablist"`（`aria-label = Labels.Categories`）；肤色条声明 `role="radiogroup"` 并为每个肤色按钮提供 `aria-pressed`；虚拟化网格容器声明 `role="grid"`（`aria-label = Labels.Grid`），每个表情单元格都带有完整的 `aria-label` 名称。
- **只读可观测指标**：`TotalEmojiCount`、`TotalRowCount`、`RenderedRowCount` 与 `RenderedCellCount` 实时暴露目录总数与当前虚拟化视口渲染量。

| 按键 | 焦点位置 | 操作 |
| --- | --- | --- |
| `ArrowDown` | 搜索框 | 将焦点移入表情网格，若尚未激活单元格则高亮第一项。 |
| `Enter` | 搜索框 | 在存在搜索词时直接选中当前激活的匹配表情。 |
| `Escape` | 搜索框 / 网格 | 若肤色条已展开则先关闭肤色条，否则清空当前搜索查询。 |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | 网格 | 在表情单元格之间跨分节移动当前激活项。 |
| `Home` / `End` | 网格 | 跳至当前行的首/末个表情（配合 `Ctrl` / `Cmd` 跳至全部表情的首/末项）。 |
| `PageUp` / `PageDown` | 网格 | 向上或向下翻动一整个视口高度的表情行。 |
| `Enter` / `Space` | 网格 | 选中当前激活的表情并更新最近使用列表。 |
| `ArrowLeft` / `ArrowRight` / `Home` / `End` | 分类标签 / 肤色条 | 在分类标签（并跳转网格）或肤色选项间切换（`Enter`/`Space` 确认，`Escape` 收起）。 |

## 响应式与性能说明

- **行级 DOM 虚拟化**：`288px` 高度的网格视口在任意时刻仅实体化可见行及前后 `2` 行缓冲区（可通过 `RenderedRowCount` / `RenderedCellCount` 观测），让 `1,905` 个 Unicode 16.0 表情始终保持流畅滚动。
- **子组件更新隔离**：滚动虚拟窗口切换、吸顶标题顶出位移、分类指示条滑动及悬停预览均独立更新，避免整面板 DOM 重建。

## API 参考

`EmojiPicker` 的公共属性、回调及只读遥测属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Entries` | `IReadOnlyList<EmojiEntry>?` | `Unicode 16.0 (1,905)` | 自定义表情数据集；为 `null` 时使用内置 Unicode 16.0 + CLDR 英文完整目录。 |
| `SkinTone` | `EmojiSkinTone` | `EmojiSkinTone.Default` | 当前激活的 Fitzpatrick 肤色，自动作用于包含 ZWJ/VS16 在内的所有支持肤色表情。 |
| `OnSkinToneChanged` | `Action<EmojiSkinTone>?` | `null` | 用户切换肤色时触发的回调。 |
| `MaxEmojiVersion` | `double` | `15.0` | 排除高于该 Unicode 版本的表情及肤色变体。 |
| `MaxRecent` | `int` | `24` | LRU 最近使用保留上限；设为 `0` 可隐藏“最近使用”分组。 |
| `InitialRecent` | `IReadOnlyList<string>?` | `null` | 可选的初始最近使用表情列表（基础或带肤色字形，最新在前）。 |
| `OnRecentChanged` | `Action<IReadOnlyList<string>>?` | `null` | 选中表情导致最近使用列表更新时触发的回调。 |
| `SearchText` | `string?` | `null` | 可选的受控或初始搜索词。 |
| `OnSearchTextChanged` | `Action<string>?` | `null` | 搜索查询变化时触发的回调。 |
| `SearchPlaceholder` | `string` | `"Search emoji..."` | 搜索输入框内显示的占位文字。 |
| `IsSearchVisible` | `bool` | `true` | 是否显示顶部搜索框与肤色选择器行。 |
| `IsPreviewVisible` | `bool` | `true` | 是否显示底部 `40px` 悬停预览栏。 |
| `Labels` | `EmojiPickerLabels` | `EmojiPickerLabels.Default` | 用于定制搜索框、分类标题、肤色名称、空状态与预览提示的文案集合。 |
| `OnSelect` | `Action<string, EmojiEntry>?` | `null` | 选中表情时携带应用肤色后的字形与 `EmojiEntry` 描述触发的回调。 |
| `OnEmojiSelected` | `Action<EmojiSelectedInfo>?` | `null` | 选中表情时携带完整元数据（`Emoji`、`BaseEmoji`、`Name`、`Category`、`Entry`）触发的回调。 |
| `Class` | `string?` | `null` | 合并到外层 `352px` 面板上的附加 CSS 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的附加 HTML/ARIA 属性。 |
| `ActiveCategory` | `EmojiCategory` | 只读 | 当前处于激活状态的分类标签。 |
| `CurrentSkinTone` | `EmojiSkinTone` | 只读 | 当前生效的 Fitzpatrick 肤色。 |
| `Recent` | `IReadOnlyList<string>` | 只读 | 当前按 LRU 排序的最近使用基础字形列表（最新在前）。 |
| `TotalEmojiCount` | `int` | 只读 | 当前活动分节下已索引的表情总数。 |
| `TotalRowCount` | `int` | 只读 | 当前布局下的虚拟总行数（包含分节标题行与 9 列数据行）。 |
| `RenderedRowCount` | `int` | 只读 | 当前视口 DOM 窗口中实际渲染的虚拟行数。 |
| `RenderedCellCount` | `int` | 只读 | 当前视口 DOM 窗口中实际渲染的表情单元格数。 |

## 配套类型

### `EmojiCategory` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Recent` | `0` | 最近选过的表情（按 LRU 顺序排列）。 |
| `Smileys` | `1` | 笑脸与情感表情分组。 |
| `People` | `2` | 人物与身体手势分组（含支持肤色修饰的条目）。 |
| `Nature` | `3` | 动物与自然分组。 |
| `Food` | `4` | 食物与饮品分组。 |
| `Travel` | `5` | 旅行与地点分组。 |
| `Activities` | `6` | 活动与运动分组。 |
| `Objects` | `7` | 物品与工具分组。 |
| `Symbols` | `8` | 符号、箭头与几何图形分组。 |
| `Flags` | `9` | 国家与地区旗帜分组。 |
| `Gestures` | `10` | 为兼容自定义 `EmojiEntry` 目录而保留的分类值。 |

### `EmojiEntry` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Glyph` | `string` | `—` | 基础表情字形字符串（未叠加肤色修饰符）。 |
| `Name` | `string` | `—` | 用于显示和检索的主要 CLDR 英文名称。 |
| `Category` | `EmojiCategory` | `—` | 该表情在网格中归属的分节分类。 |
| `Keywords` | `string` | `""` | 与 `Name` 一同进入搜索倒排索引的空格分隔关键词。 |
| `SupportsSkinTone` | `bool` | `false` | 指示该条目是否支持应用 Fitzpatrick 肤色修饰。 |

### `EmojiPickerLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Search` | `string` | `"Search emoji"` | 搜索框的无障碍标签与兜底占位文本。 |
| `SearchResults` | `string` | `"Search results"` | 输入搜索词时展示的结果分节标题。 |
| `NoResults` | `string` | `"No emoji found"` | 无匹配表情时显示的空状态提示文本。 |
| `ResultCount` | `Func<int, string>` | `"N emoji found"` | 为屏幕阅读器格式化匹配数量播报的委托。 |
| `Categories` | `string` | `"Emoji categories"` | 分类 `tablist` 的无障碍名称（`aria-label`）。 |
| `Grid` | `string` | `"Emoji"` | 虚拟化表情网格的无障碍名称（`aria-label`）。 |
| `Category` | `Func<EmojiCategory, string>` | 英文分类标题 | 解析各 `EmojiCategory` 分节显示标题的委托。 |
| `SkinTone` | `string` | `"Skin tone"` | 肤色触发按钮与 `radiogroup` 的无障碍名称前缀。 |
| `Tone` | `Func<EmojiSkinTone, string>` | 英文肤色名称 | 解析各 `EmojiSkinTone` 选项显示名称的委托。 |
| `PreviewHint` | `string` | `"Pick an emoji"` | 无表情悬停或激活时底部预览栏显示的提示语。 |
| `Position` | `Func<int, int, string>` | `"{0} of {1}"` | 供辅助技术播报当前位置序号的格式化委托。 |

### `EmojiSelectedInfo` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Emoji` | `string` | `—` | 应用当前 `SkinTone` 后的最终选中字形。 |
| `BaseEmoji` | `string` | `—` | 存入最近使用（LRU）记录的基础无肤色字形。 |
| `Name` | `string` | `—` | 所选表情的可读 CLDR 名称。 |
| `Category` | `EmojiCategory` | `—` | 所选表情所属的分类。 |
| `Entry` | `EmojiEntry` | `—` | 对应的完整 `EmojiEntry` 描述记录。 |

### `EmojiSkinTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Default` | `0` | 默认无修饰黄色表情形态。 |
| `Light` | `1` | Fitzpatrick 1–2 浅肤色（`🏻`）。 |
| `MediumLight` | `2` | Fitzpatrick 3 较浅肤色（`🏼`）。 |
| `Medium` | `3` | Fitzpatrick 4 中等肤色（`🏽`）。 |
| `MediumDark` | `4` | Fitzpatrick 5 较深肤色（`🏾`）。 |
| `Dark` | `5` | Fitzpatrick 6 深肤色（`🏿`）。 |

## 相关组件

- [弹出框](/arc/popover)：用于从消息栏图标按钮锚定弹出 `EmojiPicker`。
- [提及输入](/arc/mention-input)：支持 `@` 触发弹窗与行内提及令牌的文本输入框。
- [令牌文本编辑器](/arc/token-text-editor)：可在正文中混排结构化令牌芯片的富文本编辑器。
- [分段控制器](/arc/segmented-control)：适用于少数固定命名选项的胶囊切换器。
- [日历](/arc/calendar)：带月份导航与强调色选中胶囊的交互式月视图网格。

## 源码

- `src/AwA.Arc.Pro/Pickers/EmojiPicker.cs`
- NuGet 包：`AwAUI.Arc.Pro`
