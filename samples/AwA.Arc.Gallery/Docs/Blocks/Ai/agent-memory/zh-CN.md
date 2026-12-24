---
title: "助手记忆"
summary: "展示助手跨会话记住的事实卡片：按分组筛选、关键词搜索高亮、原地编辑句子、删除后通过横幅撤销、归档刚记下的记忆以及手动添加新记忆。"
---

<Demo name="Agent memory" />

## 何时使用

`AgentMemory` 是供用户查看、更正和清理助手跨会话记忆的管理卡片。它将带实时计数的分组筛选胶囊、带匹配高亮的搜索框、顶部“刚从对话中记下”的归档提示条、原地行内编辑、带撤销横幅的删除操作以及底部手动添加栏整合在一个结构清晰的面板中。

- **助手个性化设置页**：向用户透明展示影响后续回复的偏好（`Preferences`）、项目（`Projects`）、人物（`People`）与风格（`Style`）事实。
- **对话后的信任确认**：在卡片顶部展示刚捕获的记忆，让用户一键归档到 `Projects` 或直接忽略，防止未经确认的信息静默写入。
- **安全纠错与清理**：支持原地改写表述不准确的条目，并在点击删除后立即弹出撤销横幅，避免误删。
- **团队工作区预置**：通过底部添加表单手动录入规范、术语或关键联系人分工。

## 何时不用

- **按时间顺序记录的事件日志**：记忆是简短的单一事实；完整历史记录请使用 [时间轴](/arc/timeline) 或 [动态信息流](/arc/activity-feed)。
- **长篇笔记或多段文档**：撰写长文本请使用 [多行文本框](/arc/textarea) 或 [富文本编辑器](/arc/rich-text-editor)。
- **非记忆类的布尔开关或系统设置**：请使用 [开关](/arc/switch)、[选择器](/arc/select) 或 [设置页](/arc/settings-page)。
- **多轮问答对话**：需要完整来回交互时请使用 [AI 对话](/arc/ai-chat)。

## 用法

安装 `AwAUI.Arc.Blocks.Ai`，并在应用启动时注册 Arc 主题令牌与 AI 区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<div class="mx-auto max-w-3xl">
    <AgentMemory Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var memory = new AgentMemory
{
    Class = "max-w-3xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("AgentMemory");
```

## 结构与状态

### 内置交互流程与状态

- **顶部栏**：展示大脑图标、`"Agent memory"` 标题、副标题以及统计当前记忆总数的徽标。
- **筛选与搜索工具栏**：通过 `BlockParts.PillButton` 渲染 `All`、`Preferences`、`Projects`、`People`、`Style` 五个分组筛选按钮及数量徽标，右侧搭配 `SearchField` 忽略大小写匹配记忆文本与分组名，并高亮命中片段。
- **待归档提示条**：显示 `"Just noted from chat"` 提示及 **File to Projects** 与 **Dismiss** 按钮；归档后将新记忆插入列表顶部并收起提示条。
- **撤销横幅**：点击行末删除按钮后移除该条记忆，并展示警告色调横幅（`"Forgot memory: …"`）与 **Undo** 按钮用于恢复。
- **记忆行与行内编辑**：每行展示分组 `Badge`、相对时间、高亮文本以及编辑/删除按钮；进入编辑态后替换为 `Input` 输入框与 **Cancel** / **Save** 按钮。
- **手动添加栏**：由分组 `Select`、支持回车提交的 `Input` 与 **Remember** 主按钮组成。

### 组合与外壳属性

`AgentMemory` 底层调用 `BlockParts.Shell("arc-block-agent-memory", Class, Rest, ...)`：`Class` 通过 `TailwindMerge.Cn` 将工具类合并至根容器，`Rest` 将未匹配属性透传到根元素。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`, `--arc-warning-subtle`

## 动效

- 分组筛选按钮使用 `.arc-block-pill` 过渡（`150ms` 背景、文字与边框色过渡）。
- 外层卡片遵循 `.arc-block-card` 过渡令牌，并响应 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 退化为 `120ms` 不透明度过渡并关闭位移变换，**Off** 立即切换无动画。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），在归档、更新、忘记、恢复及新增记忆时向读屏软件播报状态反馈。
- **按压态与焦点环**：筛选胶囊输出 `type="button"` 与 `aria-pressed="true|false"`，并具备 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环；装饰性 SVG 均标记 `aria-hidden="true"`。
- **键盘操作**：`Tab` 依次流经分组筛选胶囊、搜索框、待归档操作、每行的编辑/删除按钮以及底部添加表单；在添加输入框中按 `Enter` 直接提交新增记忆。

## 响应式

- 顶部栏、筛选工具栏、待归档提示条与底部添加栏均使用 `flex-wrap`，在窄栏或侧边面板中自动折行而不溢出。
- 记忆正文处于 `min-w-0` 容器内并自动换行，确保长句不会挤压右侧操作按钮。

## API 参考

`AgentMemory` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [AI 对话](/arc/ai-chat)：具备会话切换、模型选择、推理折叠与消息操作的完整助手对话面板。
- [AI 输入框](/arc/ai-composer)：支持斜杠命令与提及令牌、附件上传、工具开关与模型推理强度选择的提示输入框。
- [AI 回答](/arc/ai-answer)：文章式问答页面，包含推理过程、来源卡片、编号引用联动与追问栏。
- [模型选择器](/arc/model-picker)：紧凑的模型与推理强度选择控件，支持按厂商分组与成本摘要。
- [时间轴](/arc/timeline)：当需要按时间顺序展示不可变活动历史而非可编辑记忆时使用。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AgentMemory.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`
