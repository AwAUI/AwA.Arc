---
title: "开关"
summary: "Arc 42x24 / 34x20 胶囊开关，具备弹簧滑块位移动效与按压拉伸反馈。"
---

<Demo name="Playground" />

## 何时使用

`Switch` 用于控制即时生效的二元开/关设置，用户拨动后变更立即生效，无需额外点击“保存”或“提交”按钮。胶囊滑轨与滑动圆钮在设置列表、通知偏好及属性检查器行中能一目了然地传达当前状态。

- **即时生效的通知与偏好项**：例如“每 30 秒自动保存草稿”、“桌面发布通知”或“邮件通知”，切换即刻保存。
- **功能开关与工作区模式**：就地开启或关闭“测试版报告”、“显示已归档项目”或“减弱弹簧动效”等开关。
- **隐私与运维开关**：清晰表达遥测数据共享或暂停部署等状态；若某项受组织策略锁定，配合 `Disabled="true"` 保持可见并禁止修改。
- **自定义设置行右对齐**：省略 `Label` 并通过 `Rest` 传入 `aria-label`，将开关放置在整行设置标题与说明的右侧。

## 何时不用

- **随表单提交才生效的勾选项**：需要等待点击底部“保存/提交”按钮才生效时（如“同意服务条款”），请使用 [复选框](/arc/checkbox)。
- **需要半选（`Indeterminate`）态**：父子联动全选框请使用 [复选框](/arc/checkbox)。
- **在两个或多个具名模式间切换**：短视图模式切换请使用 [分段控件](/arc/segmented-control)，按月/按年计费请使用 [计费切换](/arc/billing-toggle)，带说明的多选项请使用 [单选组](/arc/radio-group)。
- **一次性立即触发的动作**：如“重启服务”或“发送测试邮件”，请使用 [按钮](/arc/button)。

## 用法

安装 `AwAUI.Arc`，并确保在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<div class="flex flex-col gap-3.5">
    <Switch Label="Auto-save drafts every 30s"
            Checked="@_autoSave.Value"
            CheckedChanged="v => _autoSave.Value = v" />
    <Switch Label="Desktop release notifications"
            Checked="@_notifications.Value"
            CheckedChanged="v => _notifications.Value = v" />
    <Switch Label="Reduce motion springs"
            Checked="@_reducedMotion.Value"
            CheckedChanged="v => _reducedMotion.Value = v" />
</div>

@code {
    readonly State<bool> _autoSave = new(true);
    readonly State<bool> _notifications = new(true);
    readonly State<bool> _reducedMotion = new(false);
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var emailNotifications = new State<bool>(true);

new Switch
{
    Label = "Email notifications",
    Checked = emailNotifications.Value,
    CheckedChanged = v => emailNotifications.Value = v,
};
```

### 文案建议

- **用名词短语命名设置项**：优先写 `"每周营收摘要"` 而非 `"开启后给我发送每周摘要"`，确保开关处于开启或关闭态时文案都通顺自然。
- **在旁侧说明禁用原因**：设置 `Disabled="true"` 时，建议在附近附上一句原因说明（如 `"由组织管理员统一设定"`）。

## 示例

### 偏好设置组

多个受控开关联动更新实时摘要状态。

<Demo name="Preferences group" />

### 状态总览

展示未开启、已开启及禁用状态下的开关外观。

<Demo name="States" />

## 结构与状态

### 结构

1. **胶囊滑轨（`arc-switch`）**：具备 `Role.Switch` 角色的按钮（`arc.css` 定义默认 `42×24 px` / 紧凑 `34×20 px`），在关闭底色与 `--arc-control-on` 开启色之间平滑过渡。
2. **滑动圆钮（`arc-switch-thumb`）**：滑轨内的圆形滑块（`aria-hidden="true"`），切换时横向滑移并在按住时轻微拉伸。
3. **可点击标签**：位于 `arc-switch-field` 容器中的可选 `text-sm` 标签（`gap-3`）；启用状态下点击标签同样会切换开关。

### 交互状态

- **开启 / 关闭态**：同步反映在 `data-state="checked"|"unchecked"` 与 `aria-checked="true"|"false"` 上。
- **禁用态（`Disabled`）**：禁止切换、降低不透明度（`disabled:opacity-50`）、显示 `cursor-not-allowed`，并将标签文字转为 `text-muted`。
- **受控与非受控**：传入 `Checked` + `CheckedChanged`（或 `OnCheckedChange`）由外部接管状态；省略 `Checked` 并使用 `DefaultChecked` 可自管理状态。

### 组合与通用属性

当设置了 `Label` 时，`Class` 会合并到外层 `arc-switch-field` 容器；省略 `Label` 时直接作用于开关按钮。`Rest`、`Ref` 与 `Id` 均绑定至底层开关按钮元素。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-control-on`, `--arc-control-glyph`, `--arc-surface`, `--arc-surface-muted`, `--arc-border-strong`, `--arc-foreground`, `--arc-muted`, `--arc-focus-ring`, `--arc-background`

## 动效

- **弹簧滑块位移**：通过 `arc.css` 驱动滑块在开启与关闭位置间平滑弹动。
- **按压拉伸反馈**：指针或按键按住期间，滑块会向对侧轻微拉长，松手后滑向目标位置。
- **动效等级**：遵循 `ArcThemeManager.MotionLevel`：**Full** 播放弹簧滑动与按压拉伸，**Reduced** 减弱空间位移，**Off** 立即切换。

## 无障碍与键盘

- **语义角色**：开关按钮使用 `Role.Switch`。
- **ARIA 属性**：按钮自动维护 `aria-checked="true"|"false"`，内部滑块标注 `aria-hidden="true"`。若在设置行右侧使用无文本的纯开关（省略 `Label`），请通过 `Rest` 提供描述性的 `aria-label`。
- **键盘交互**：使用 `Tab` / `Shift+Tab` 聚焦开关（显示 `focus-visible:ring-2 focus-visible:ring-focus-ring`），按 `Space` 或 `Enter` 切换开关状态。

## API 参考

`Switch` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | 受控选中状态；省略时以非受控方式运行。 |
| `DefaultChecked` | `bool` | `false` | 非受控模式下的初始状态。 |
| `Disabled` | `bool` | `false` | 禁止切换并置灰开关与标签。 |
| `Id` | `string?` | `null` | 赋予底层开关按钮的稳定标识符。 |
| `Label` | `string?` | `null` | 开关旁可选的可点击标签文本。 |
| `CheckedChanged` | `Action<bool>?` | `null` | 开关状态切换时触发的回调。 |
| `OnCheckedChange` | `Action<bool>?` | `null` | 与 `CheckedChanged` 组合调用的别名回调。 |
| `OnClick` | `Action<PointerEvent>?` | `null` | 用户激活开关按钮时触发的指针事件回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Ref` | `Ref<Element>?` | `null` | 用于测量、聚焦或访问底层开关按钮元素的引用。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染开关按钮元素的未匹配属性集合。 |

## 相关组件

- [复选框](/arc/checkbox)：支持勾选、未勾选与半选状态的圆角复选框。
- [分段控件](/arc/segmented-control)：带凸起滑块的紧凑模式切换器。
- [计费切换](/arc/billing-toggle)：按月与按年计费周期切换器，附带内联节省徽标。
- [单选组](/arc/radio-group)：带清晰强调色圆点指示器的互斥选项列表。
- [切换按钮组](/arc/toggle-group)：支持单选滑动高亮与多选融合胶囊的扁平切换行。

## 源码

- `src/AwA.Arc.Primitives/Toggles/Switch.cs`
- NuGet 包：`AwAUI.Arc`
