---
title: "按钮"
summary: "页面、表单、对话框或工具栏中单个操作的默认按钮：Primary、Secondary、Ghost、Danger 与 Text 五种层级，三种尺寸，加载时保持宽度不变。"
---

<Demo name="Playground" />

## 何时使用

`Button` 是页面、表单、对话框或工具栏上单一操作的默认控件。它提供五种视觉层级、三种高度、保持宽度的加载状态，以及带弹性宽度变化与模糊文字切换的动态标签。

- **在 CRM 中保存客户记录**：表单底部放置一个 `Primary` “保存更改”按钮，左侧配 `Secondary` “取消”按钮。每个区域只保留一个主操作，帮助用户一眼定位下一步。
- **在账单控制台创建发票**：“创建发票”作为对话框底部主操作，“存为草稿”作为次要操作。两者使用统一的 `Medium` 高度保持底栏对齐。
- **在设置页添加支付方式**：“添加卡片”使用 `Primary`，“查看历史”使用低强调的 `Ghost`，不会与主操作争抢视觉焦点。
- **在分析仪表板导出报表**：生成期间开启 `IsLoading`。按钮保留原标签宽度，居中显示加载指示器并忽略重复点击，焦点不会丢失。
- **在项目设置中删除项目**：使用 `Danger` 样式提前发出警告；若操作不可撤销，应配合确认弹窗或 `ConfirmMorph` 使用。

## 何时不用

- **提交后需要在按钮原地显示“已保存/已发送”结果**：使用 [Action button](/arc/action-button)。
- **需要维持“关注 / 已关注”这类持久状态**：使用 [Action swap](/arc/action-swap)。
- **破坏性操作需要刻意按住才能触发**：使用 [Hold to confirm](/arc/hold-to-confirm) 或 [Confirm morph](/arc/confirm-morph)。
- **主操作旁有两到五个相近备选命令**：使用 [Split button](/arc/split-button)。
- **多个操作作用于同一对象且希望合并边框**：使用 [Button group](/arc/button-group)。
- **表示会持续保持的选项（如视图模式）**：使用 [Segmented control](/arc/segmented-control)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册主题与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在根组件挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<Button Variant="ButtonVariant.Primary" OnClick="@(_ => Save())">
    保存更改
</Button>
```

### C# 用法

```csharp
using AwA.Arc;
using AwAUI.UI;

new Button
{
    Variant = ButtonVariant.Primary,
    Size = ControlSize.Medium,
    OnClick = _ => Save(),
    Children = [new Text("保存更改")],
};
```

## 示例

### 变体

五种视觉层级：`Primary` 用于唯一主操作，`Secondary` 用于并列备选，`Ghost` 用于工具栏低强调操作，`Danger` 用于破坏性命令，`Text` 用于行内纯文字/图标触发。

<Demo name="Variants" />

### 尺寸

三种控件高度：`Small`（36 px）、`Medium`（44 px，默认）和 `Large`（50 px）。在紧凑密度模式下会自动缩放为 28 / 34 / 40 px。

<Demo name="Sizes" />

### 加载与标签变形

点击保存后切入居中加载圆环并保持原宽度不变，完成后切换为“已保存”再自动复位。

<Demo name="Loading morph" />

### 禁用态

禁用后降低对比度并阻止指针与键盘激活，同时保留占位几何形状。

<Demo name="Disabled" />

## 结构与样式

### 变体与尺寸

- **`ButtonVariant`**：`Primary`（默认）、`Secondary`、`Ghost`、`Danger`、`Text`
- **`ControlSize`**：`Small`、`Medium`（默认）、`Large`

### 交互状态

- **Disabled**（`Disabled = true`）：禁用激活并降低不透明度，保持按钮外框占位稳定。
- **Loading**（`IsLoading = true`）：隐藏文字但保留宽度，居中旋转加载指示器并吞掉重复点击，同步设置 `aria-busy` 与 `aria-disabled`。
- **Press Scale**（`IsPressScaleEnabled = true`）：按压时播放非对称弹性缩放，松开后以 `ArcSpring` 回弹。

### 组合与通用属性

支持 AwAUI 通用属性：`Class` 合并工具类、`Rest` 透传属性、`Ref` 获取根 `Element`、`AsChild` 将子元素直接作为交互根节点，`Children` 接收 `NodeList`。

### 设计 Token

`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-btn-px-lg`、`--arc-btn-px-md`、`--arc-btn-px-sm`、`--arc-control-lg`、`--arc-control-md`、`--arc-control-sm`、`--arc-danger-disabled`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 按压缩放采用非对称 P1 弹簧（120 ms 按下，Snappy 回弹）；标签变化使用 P2 `BlurSwap` 与 P5 弹性宽度过渡。
- 严格遵循 `ArcThemeManager.MotionLevel`：`Full` 完整播放弹簧与宽度变化，`Reduced` 退化为短交叉淡入，`Off` 立即切换无动画。

## 无障碍与键盘

- 暴露 `aria-busy`、`aria-disabled`、`aria-hidden` 属性。
- 纯图标按钮没有可见文本，务必通过 `Rest` 或 `Attributes` 设置描述性 `aria-label`（例如 `"关闭对话框"`）。
- `IsLoading` 期间保持焦点不丢失，避免屏幕阅读器跳焦；同时吞掉重复激活。

## API 参考

`Button` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | 禁用交互并降低按钮不透明度。 |
| `IsLoading` | `bool` | `false` | 显示居中加载圆环，保持标签宽度并拦截点击。 |
| `IsPressScaleEnabled` | `bool` | `true` | 是否启用 Arc 按压弹性缩放动效。 |
| `Size` | `ControlSize` | `Medium` | 控件高度与内边距：`Small`、`Medium` 或 `Large`。 |
| `Variant` | `ButtonVariant` | `Primary` | 视觉层级：`Primary`、`Secondary`、`Ghost`、`Danger` 或 `Text`。 |
| `OnClick` | `Action<PointerEvent>?` | `null` | 点击激活回调。 |
| `AsChild` | `bool` | `false` | 使用子元素作为交互根节点而非额外包裹容器。 |
| `Children` | `NodeList?` | `null` | 按钮内部内容。 |
| `Class` | `string?` | `null` | 合并到根节点的 Tailwind/Arc 工具类。 |
| `Ref` | `Ref<Element>?` | `null` | 根 `Element` 引用。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传给根节点的未匹配属性。 |

## 配套类型

### `ButtonVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Primary` | `0` | 默认主操作，前景色填充。 |
| `Secondary` | `1` | 带边框次要操作。 |
| `Ghost` | `2` | 透明无边框低强调操作。 |
| `Danger` | `3` | 危险警告操作。 |
| `Text` | `4` | 无内边距/背景的纯内容触发器。 |

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 36 px（紧凑模式 28 px）。 |
| `Medium` | `1` | 44 px（紧凑模式 34 px，默认）。 |
| `Large` | `2` | 50 px（紧凑模式 40 px）。 |

## 相关组件

- [Action button](/arc/action-button)：带空闲/加载/成功/错误状态流转的异步动作按钮。
- [Action swap](/arc/action-swap)：多状态变形胶囊按钮。
- [Confirm morph](/arc/confirm-morph)：原位破坏性二次确认按钮。
- [Button group](/arc/button-group)：将多个相关按钮无缝拼合为一组。

## 源码

- `src/AwA.Arc.Primitives/Buttons/Button.cs`
- NuGet 包：`AwAUI.Arc`
