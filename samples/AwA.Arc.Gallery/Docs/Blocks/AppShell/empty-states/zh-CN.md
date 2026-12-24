---
title: "空状态集 (EmptyStates)"
summary: "集成四个交互场景的空状态展示区块，通过顶部标签切换图形徽章、语义色调与恢复操作。"
---

<Demo name="Empty states" />

## 何时使用

`EmptyStates` 将四种常见空状态场景（无匹配结果 `No Results`、收件箱清空 `Empty Inbox`、首个项目引导 `First Project` 与离线恢复 `Offline`）收拢在一个可切换卡片中。顶部 `SegmentedControl` 用于切换场景，同步更新语义色调图标框、状态徽章、标题说明以及主/次恢复操作按钮，并在界面下方即时反馈触发的动作。

- **设计系统规范与多场景预览**：在设计评审或组件库中并排对比四种常见业务恢复态，统一核对 `Neutral`、`Success`、`Accent`、`Warning` 语义色调与文案。
- **筛选无结果、消息清空、首次引导或断网恢复**：用清晰的原因说明配合 `Primary` 主恢复按钮（如 `"Clear filters"`、`"Retry connection"`）与 `Secondary` 备选按钮（如 `"Browse all items"`、`"View cached data"`）。
- **交互原型与恢复流验证**：通过 `OnSceneAction` 统一捕获各个场景下的恢复操作，在拆分为独立页面前先行验证交互路径。

## 何时不用

- **仅需展示单一空列表或表格占位**：请使用 [空状态](/arc/empty-state)，它只提供居中的图标、说明文案与可选操作按钮，没有顶部场景切换器。
- **数据仍在加载中**：请使用 [骨架屏](/arc/skeleton)，用占位轮廓告知用户内容即将到达，避免误报“暂无数据”。
- **页面已有内容且需要提示局部错误或警告**：请使用 [警告提示](/arc/alert)，在不遮挡现有数据的前提下给出提示。
- **保存或发送后的瞬时确认反馈**：请使用 [轻提示](/arc/toast)，信息展示后自动消失。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<EmptyStates Scenes="@_scenes"
             OnSceneAction="@HandleSceneAction" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<EmptyStates.EmptyScene> scenes =
[
    new("no-results", "无结果", "没有匹配“2026 年 3 月”的发票",
        "当前状态筛选隐藏了 14 张已付款发票，可清除筛选或查看全部记录。",
        "清除筛选", "浏览全部", ArcIcons.Search, BlockStatusTone.Neutral, "0 匹配"),
    new("offline", "已离线", "当前似乎处于离线状态",
        "本地修改已安全保存，网络恢复后将自动同步。",
        "重试连接", "查看缓存数据", ArcIcons.Wifi, BlockStatusTone.Warning, "重连中"),
];

var emptyStates = new EmptyStates
{
    Scenes = scenes,
    OnSceneAction = (sceneId, action) => HandleRecovery(sceneId, action),
};
```

## 结构与状态

### 结构组成

1. **顶部标题栏**：通过 `BlockParts.HeaderBar` 展示 `Sparkles` 图标、`"Empty states"` 标题、副标题，以及由 `Scenes`（`Id`、`TabLabel`、`Icon`）驱动的 `ControlSize.Small` 规格 `SegmentedControl`。
2. **语义色调图标徽章**：居中 `64px` 圆角容器（`rounded-surface border-2 shadow-resting`），边框与背景根据 `EmptyScene.Tone`（`Neutral`、`Accent`、`Success`、`Warning`、`Danger`）切换。
3. **状态徽章与文案区**：依次渲染带状态圆点的 `BadgeText`（`BlockParts.ToBadgeVariant`）、场景 `Title` 与最大宽度 `max-w-md` 的 `Description` 说明。
4. **恢复操作按钮组**：并排提供 `PrimaryAction`（`ButtonVariant.Primary`）与 `SecondaryAction`（`ButtonVariant.Secondary`）两个 `ControlSize.Medium` 按钮；点击后会在下方显示操作反馈胶囊（`"<TabLabel>: triggered \"<Action>\""`）并回调 `OnSceneAction`。

### 场景切换与默认数据

- 通过顶部 `SegmentedControl` 切换场景时，画布内容立即更新并自动清除上一次的操作反馈提示。
- 未覆盖 `Scenes` 时，组件内置四个 `EmptyScene`：`no-results`（`Neutral`）、`empty-inbox`（`Success`）、`first-project`（`Accent`）与 `offline`（`Warning`）。

### 最佳实践

- **按原因而非外观选择 `Tone`**：断网或同步异常用 `Warning` 或 `Danger`，队列清零用 `Success`，新项目引导用 `Accent`，无搜索匹配用 `Neutral`。
- **在 `Title` 中点明具体原因**：相比泛泛的“暂无数据”，“未找到匹配记录”能让用户更快判断下一步操作。

### 组合与通用属性

所有 AwA.Arc 区块共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到 `arc-block-empty-states` 卡片根容器，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`OnSceneAction` 采用标准 `Action<string, string>?` 委托回调（参数为 `sceneId` 与按钮文案）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 切换不同 `BlockStatusTone` 的场景时，`64px` 图标徽章通过 `transition-colors` 平滑过渡边框、背景与前景色，同时顶部 `SegmentedControl` 的高亮滑块在各标签之间平滑滑动。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放颜色过渡与分段滑块动画；**Reduced** 退化为无位移淡入淡出；**Off** 立即切换至目标状态。

## 无障碍与键盘

- 顶部 `SegmentedControl` 以及主/次 `Button` 均支持标准键盘导航（`Tab` / `Shift+Tab` 切换焦点，方向键切换分段标签，`Enter` / `Space` 激活按钮）。
- 点击任意恢复按钮时，内置 `BlockAnnouncer` 实时区域（`role="status"`、`aria-live="polite"`）会礼貌地播报当前场景与触发的动作。
- 若同一页面中存在多个 `EmptyStates` 区块，可通过 `Rest` 补充有区分度的 `aria-label`。

## API 参考

`EmptyStates` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Scenes` | `IReadOnlyList<EmptyScene>` | `4 items` | 驱动顶部场景切换器与主画布内容的 `EmptyScene` 有序列表。 |
| `OnSceneAction` | `Action<string, string>?` | `null` | 点击主按钮或次按钮时触发，依次传入 `(scene.Id, actionLabel)`。 |
| `Class` | `string?` | `null` | 合并到组件根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `BlockStatusTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Neutral` | `0` | 默认中性灰边框与浅底色，适用于常规无搜索结果或空筛选状态。 |
| `Accent` | `1` | 品牌强调色调，适用于创建首个项目等正向引导场景。 |
| `Success` | `2` | 成功绿色语义色调，适用于收件箱清零、任务全部完成等状态。 |
| `Warning` | `3` | 警告琥珀色调，用于提示离线、同步中断等需要留意的降级状态。 |
| `Danger` | `4` | 危险红色语义色调，保留给严重错误或受阻的恢复状态。 |

### `EmptyScene` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 场景唯一标识符，由头部 `SegmentedControl` 追踪并在 `OnSceneAction` 中传回。 |
| `TabLabel` | `string` | `—` | 顶部 `SegmentedControl` 选项卡标签及操作反馈胶囊中的简称。 |
| `Title` | `string` | `—` | 图标徽章下方展示的场景主标题。 |
| `Description` | `string` | `—` | 解释为何为空以及如何恢复的说明文字（最大宽度 `max-w-md`）。 |
| `PrimaryAction` | `string` | `—` | `Primary` 主恢复按钮的文案。 |
| `SecondaryAction` | `string` | `—` | `Secondary` 备选按钮的文案。 |
| `Icon` | `SvgDocument` | `—` | 同时用于顶部标签选项与画布 `64px` 徽章的图标。 |
| `Tone` | `BlockStatusTone` | `—` | 应用于图标徽章外框与状态 `Badge` 的语义色调。 |
| `BadgeText` | `string` | `—` | 渲染在标题上方、带语义圆点的简短状态胶囊文案。 |

## 相关组件

- [空状态](/arc/empty-state)：不带顶部场景切换器的单一空状态基础组件。
- [骨架屏](/arc/skeleton)：数据加载期间用于还原预期版式的占位组件。
- [警告提示](/arc/alert)：用于与已有页面内容并排展示的局部告警或错误横幅。
- [搜索结果](/arc/search-results)：内置无结果空状态与重置筛选按钮的工作区搜索页。
- [通知中心](/arc/notification-center)：在当前视图无通知时展示内置空状态的通知面板。
- [命令面板](/arc/command-palette)：无匹配命令时展示内置空搜索提示的键盘操作面板。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/EmptyStates.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`
