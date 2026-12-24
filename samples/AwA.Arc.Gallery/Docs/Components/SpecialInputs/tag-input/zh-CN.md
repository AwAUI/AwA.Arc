---
title: "标签输入"
summary: "支持回车/逗号创建、逗号粘贴拆分、防重复校验、MaxTags 上限控制与退格移除的多标签胶囊编辑框。"
---

<Demo name="Preview" />

## 何时使用

`TagInput` 将用户输入的简短词条转换为可独立移除的胶囊标签，并排布在自动换行的单一表单容器内。用户键入内容后按 `Enter` 或输入英文逗号 `,`（或粘贴包含逗号的多段文本）即可生成标签；在草稿为空时按 `Backspace` 可快速删除最后一个标签，点击任意标签上的 `×` 按钮可精准移除对应项。

- **工单与 CRM 客户标签**：让客服自由输入业务标签（如 `billing`、`export`、`p2`），无需等待管理员预先维护枚举列表。
- **定时报表收件人与域名白名单**：在同一换行区域内汇总多个邮箱或允许登录的域名，并借助 `AllowDuplicates="false"` 自动忽略大小写去重。
- **知识库关键词与配额限制列表**：通过 `MaxTags` 限定最大标签数，达到上限后自动隐藏内联输入框，同时保留已有标签的删除能力。

## 何时不用

- **从既定目录或角色列表中挑选**：请使用 [多选框](/arc/multi-select) 或 [组合框](/arc/combobox)，避免用户手动拼写错误。
- **用于筛选表格或列表的分面开关**：选项固定时请使用 [标签芯片组](/arc/chip-group)。
- **单个字符串输入**：单个邮箱、姓名或 URL 请使用 [文本输入框](/arc/input)。
- **正文中的 `@人员` 或 `#频道` 提及**：请使用 [提及输入框](/arc/mention-input) 或 [令牌文本编辑器](/arc/token-text-editor)。
- **需要数值解析与格式化的金额或数量**：请使用 [金额输入框](/arc/money-input) 或 [数字输入框](/arc/number-field)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### `.awaui` 声明式写法

```xml
@using AwA.Arc

<Field Label="标签" Description="按 Enter 或输入逗号即可添加标签。">
    <TagInput Tags="@_tags.Value"
              TagsChanged="next => _tags.Value = next"
              Placeholder="输入标签后按回车..."
              MaxTags="6" />
</Field>

@code {
    readonly State<IReadOnlyList<string>> _tags = new((IReadOnlyList<string>)["design-system", "oklch", "springs"]);
}
```

### C# 组件写法

```csharp
using AwA.Arc;

var tags = new TagInput
{
    DefaultTags = ["billing", "export"],
    Placeholder = "添加标签...",
    MaxTags = 8,
    AllowDuplicates = false,
    TagsChanged = next => Console.WriteLine($"当前标签 ({next.Count})：{string.Join(", ", next)}"),
};
```

### 结构

1. **自动换行容器**（`data-slot="arc-tag-input"`）：圆角表单外壳（`min-h-[var(--arc-control-md)]`），承载多行排布的胶囊与输入框，点击容器空白处自动聚焦内联输入区。
2. **标签胶囊**（`data-slot="arc-tag-pill"`）：紧凑圆角胶囊（文字最大宽 `180px` 超出省略），在非禁用状态下右侧附带 `×` 删除按钮。
3. **内联草稿输入框**（`data-slot="arc-tag-input-control"`）：无边框弹性输入区（`min-w-[84px]`），标签列表为空时展示 `Placeholder`；达到 `MaxTags` 上限或 `Disabled` 为 `true` 时自动隐藏。

### 受控/非受控状态与去重机制

传入 `Tags` + `TagsChanged` 进行受控管理（每次增删均会生成新的 `IReadOnlyList<string>`），或使用 `DefaultTags` 进行组件内部托管。内部通过 `TryAppend` 自动去除首尾空白、过滤空字符串、校验 `MaxTags`，并在 `AllowDuplicates="false"` 时执行忽略大小写的重复检查；失焦时若草稿仍包含非空白文本也会自动提交为标签。

### 组合与通用属性

`TagInput` 支持通过 `Class` 合并根节点 Tailwind/Arc 样式类、通过 `Ref` 获取挂载后的 `Element`，并可直接包裹在 `Field` 或 `FormItem` 中获取标准表单标签、说明文案与错误提示。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **聚焦与胶囊交互**：外层容器应用 CSS `transition-[border-color,box-shadow]`，各胶囊删除按钮应用 `transition-colors`，全程保持零动画定时器开销。

## 无障碍与键盘

- **ARIA 属性**：每个标签的删除按钮均设置了 `aria-label="Remove {tag}"`、`type="button"` 以及清晰的键盘焦点环（`focus-visible:ring-2`）。
- **表单标签**：建议外层包裹 `Field` 或 `FormItem` 提供清晰 `Label`，确保屏幕阅读器准确播报该标签编辑器的用途。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Enter` / `,` | 修剪空白并将当前草稿提交为新标签（遵循 `MaxTags` 与 `AllowDuplicates` 规则）。 |
| `Backspace`（草稿为空时） | 移除列表中的最后一个标签胶囊。 |
| `Enter` / `Space`（聚焦删除按钮时） | 移除对应的标签胶囊。 |
| `Tab` / `Shift+Tab` | 在各标签删除按钮与内联文本框之间移动焦点。 |

## API 参考

`TagInput` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowDuplicates` | `bool` | `false` | 为 `true` 时允许添加忽略大小写的重复标签。 |
| `DefaultTags` | `IReadOnlyList<string>?` | `null` | 非受控模式下的初始标签列表。 |
| `Disabled` | `bool` | `false` | 禁用输入、隐藏删除按钮并呈现禁用态视觉样式。 |
| `MaxTags` | `int?` | `null` | 可选最大标签数量限制；达到上限后隐藏内联输入框。 |
| `Placeholder` | `string?` | `"Add tag..."` | 尚无标签时在内联输入框中显示的占位文本。 |
| `Tags` | `IReadOnlyList<string>?` | `null` | 受控标签字符串列表。 |
| `TagsChanged` | `Action<IReadOnlyList<string>>?` | `null` | 添加或移除标签后触发的回调，返回更新后的列表。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |

## 相关组件

- [多选框](/arc/multi-select)：需要从固定选项列表中多选时使用。
- [标签芯片组](/arc/chip-group)：适用于固定分面筛选与选项切换的胶囊组。
- [提及输入框](/arc/mention-input)：适合在富文本段落中插入 `@人员` 与 `#频道` 引用。
- [令牌文本编辑器](/arc/token-text-editor)：基于触发符的命令与变量令牌编辑器。
- [文本输入框](/arc/input)：适合单行单一文本值的标准输入框。

## 源码

- `src/AwA.Arc.Primitives/SpecialInputs/TagInput.cs`
- NuGet 包：`AwAUI.Arc`
