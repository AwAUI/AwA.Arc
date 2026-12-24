---
title: "按钮"
summary: "页面、表单、对话框或工具栏中单一操作的默认按钮：提供五种视觉层级、三种尺寸与保宽加载态。"
---

<Demo name="Playground" />

## 何时使用

`Button` 是页面、表单、对话框或工具栏中触发单一操作的基础控件。它提供五种视觉权重（`Primary`、`Secondary`、`Ghost`、`Danger`、`Text`）、三种高度规格（`Small`、`Medium`、`Large`）、非对称按压弹性缩放、保持原宽度的 `IsLoading` 加载指示器，以及纯文本标签更新时的原地平滑变形。

- **保存表单或客户记录**：在表单底部将单个 `Primary` 按钮（“保存更改”）放在最右侧，旁边配一个同为 `Medium` 高度的 `Secondary`“取消”按钮，让主次操作一目了然。
- **对话框与弹窗页脚**：用 `Primary` 承载“创建发票”，搭配 `Secondary`“存为草稿”，再用低强调的 `Ghost` 按钮放置“查看历史”等辅助跳转。
- **短时异步请求**：在“导出报表”等按钮上启用 `IsLoading="true"`，等待期间隐藏文字但保留宽度并居中显示加载环，既避免底部布局抖动，又阻止重复提交。
- **破坏性操作**：对“删除项目”或“移除卡片”使用 `Variant="Danger"`，并在布局上与 `Primary` 按钮保持间隔，避免误触。

## 何时不用

- **需要在按钮自身显示“已保存”“已发送”等结果文案的异步提交**：请使用 [操作按钮](/arc/action-button)，它内置空闲、加载、成功与失败状态流转及自动复位。
- **一个默认操作附带多个相近的备选方式**：请使用 [分割按钮](/arc/split-button)，把默认操作放在主半区，其余选项收进下拉菜单。
- **需要刻意长按或原地二次确认的破坏性操作**：请使用 [确认变形](/arc/confirm-morph) 或 [长按确认](/arc/hold-to-confirm)，防止误点击导致数据丢失。
- **需要保持选中状态的选择项（如视图模式或时间周期）**：请使用 [分段控制器](/arc/segmented-control)；按钮只负责执行一次操作，不保存选中状态。
- **同一对象上的多个相关操作需要拼接成一组**：请使用 [按钮组](/arc/button-group)，无需手动拼接边框与间距。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-2">
    <Button Variant="ButtonVariant.Ghost" OnClick="_ => Cancel()">取消</Button>
    <Button Variant="ButtonVariant.Secondary" OnClick="_ => SaveDraft()">存为草稿</Button>
    <Button Variant="ButtonVariant.Primary"
            Size="ControlSize.Medium"
            IsLoading="@_saving.Value"
            OnClick="_ => SaveAsync()">保存更改</Button>
</div>
```

### 命令式 C# 用法

```csharp
var saveButton = new Button
{
    Variant = ButtonVariant.Primary,
    Size = ControlSize.Medium,
    IsLoading = isSaving,
    OnClick = _ => HandleSave(),
    Children = [new Text("保存更改")],
};
```

## 示例

### 变体

五种视觉权重：`Primary` 用于唯一的主操作，`Secondary` 用于并列次要操作，`Ghost` 用于工具栏低强调操作，`Danger` 用于危险命令，`Text` 用于无内边距的行内触发。

<Demo name="Variants" />

### 尺寸

三种控制高度：`Small`（`36px`，`--arc-control-sm`）、`Medium`（`44px`，`--arc-control-md`，默认）与 `Large`（`50px`，`--arc-control-lg`）。

<Demo name="Sizes" />

### 加载与标签变形

点击启用 `IsLoading` 后在保持按钮原宽度的同时居中展示 `ArcSpinner`；更新纯文本内容时通过 `ArcSpringWidth` 平滑过渡宽度。

<Demo name="Loading morph" />

### 禁用状态

禁用态在 `Primary`、`Secondary`、`Ghost` 与 `Danger` 变体下均降低对比度并阻止激活，同时保持几何尺寸不变。

<Demo name="Disabled" />

## 结构与状态

### 变体说明

| 变体 | 填充与边框 | 文字颜色 | 适用场景 |
| --- | --- | --- | --- |
| `Primary` | 前景色填充与边框 | 背景色 | 表面上唯一的主要行动号召（“保存更改”“创建发票”） |
| `Secondary` | 表面色填充搭配标准边框 | 前景色 | 主按钮旁的次要备选操作（“取消”“存为草稿”） |
| `Ghost` | 透明无边框，悬停浅底色 | 次要文字，悬停转前景色 | 卡片、页头与工具栏中的低强调或图标操作 |
| `Danger` | 表面色填充搭配边框，悬停转危险边框 | 危险色 | 破坏性操作（“删除项目”“移除卡片”） |
| `Text` | 无填充、无边框、无内边距与最小高度 | 次要文字，悬停转前景色 | 结构化行内的纯文字或纯图标触发器 |

### 尺寸规格

- **`Small`**：最小高度 `--arc-control-sm`（`36px`），水平内边距 `--arc-btn-px-sm`，`13px` 字号，`14px` 图标/加载环。
- **`Medium`**（默认）：最小高度 `--arc-control-md`（`44px`），水平内边距 `--arc-btn-px-md`，`14px`（`text-sm`）字号，`16px` 图标/加载环。
- **`Large`**：最小高度 `--arc-control-lg`（`50px`），水平内边距 `--arc-btn-px-lg`，`15px` 字号，`18px` 图标/加载环。
- 注意：`ButtonVariant.Text` 会将内边距与最小高度重置为 `0`，使按钮紧贴内容大小。

### 交互状态与 `AsChild`

- **加载中（`IsLoading`）**：将标签槽淡出（`opacity-0`）但保留原有占位宽度，居中叠加 `ArcSpinner`，设置 `cursor-progress`、`aria-busy="true"` 与 `aria-disabled="true"`，并拦截 `OnClick` 而不移除键盘焦点。
- **禁用（`Disabled`）**：设置原生禁用属性（`cursor-not-allowed`）、降低视觉对比度并移出 `Tab` 焦点顺序。
- **插槽合并（`AsChild`）**：设为 `true`（或作为 `SlottableComponent` 子节点传入）时，将 `Button` 的变体样式、属性与 `OnClick` 直接合并到唯一子元素上，不再额外包裹 `<button>`。

### 组合与通用属性

`Class` 通过 `ArcParts.Cn` 合并 Tailwind/Arc 工具类，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收任意 `NodeList` 内容。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-btn-px-lg`、`--arc-btn-px-md`、`--arc-btn-px-sm`、`--arc-control-lg`、`--arc-control-md`、`--arc-control-sm`、`--arc-danger-disabled`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **自适应按压缩放**：布局后自动测量宽度并设置 `data-width-tier`（`<= 48px` 的图标按钮为 `narrow`，`> 220px` 为 `wide`），在 `IsPressScaleEnabled` 为 `true` 且非加载态时播放非对称按压/回弹动画。用作弹层或菜单触发器时建议将 `IsPressScaleEnabled` 设为 `false`。
- **标签变形**：单文本子节点自动包裹在 `ArcSpringWidth`（`ArcSpring.Morph`）中，文案切换时平滑过渡宽度并交叉淡化。
- **加载退出过渡**：关闭 `IsLoading` 时会先播放 `150ms` 退出动画（`Full` 下为 `animate-arc-spinner-out`，`Reduced` 下为 `animate-arc-fade-out`），随后卸载遮罩层。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放完整弹簧与过渡动效，**Reduced** 退化为短时交叉淡化并移除位移缩放，**Off** 立即切换至目标状态。

## 无障碍与键盘

- 渲染为原生 `<button type="button">`（除非启用 `AsChild`），支持 `Tab` / `Shift+Tab` 聚焦、`focus-visible:ring-2` 键盘焦点环以及 `Enter` / `Space` 激活。
- `IsLoading` 为 `true` 时设置 `aria-busy="true"` 与 `aria-disabled="true"`，并为装饰性加载遮罩添加 `aria-hidden="true"`。
- 当按钮仅显示图标而无可见文字时，请通过 `Rest` 提供清晰的 `aria-label`（例如 `aria-label="关闭"`）。

## API 参考

`Button` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AsChild` | `bool` | `false` | 将按钮样式、属性与 `OnClick` 直接合并到唯一子元素上，不再生成外层 `<button>`。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘交互并应用禁用态对比度样式。 |
| `IsLoading` | `bool` | `false` | 在保持按钮宽度的前提下居中显示 `ArcSpinner` 并拦截点击事件。 |
| `IsPressScaleEnabled` | `bool` | `true` | 启用 Arc 触感按压弹性缩放动画（作为弹出菜单锚点时建议关闭）。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 控件高度与水平内边距规格（`Small`、`Medium`、`Large`）。 |
| `Variant` | `ButtonVariant` | `ButtonVariant.Primary` | 视觉权重（`Primary`、`Secondary`、`Ghost`、`Danger`、`Text`）。 |
| `OnClick` | `Action<PointerEvent>?` | `null` | 点击激活回调（`IsLoading` 为 `true` 时会被吞掉）。 |
| `Children` | `NodeList?` | `null` | 按钮内部渲染的文本、图标或自定义子元素。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Ref` | `Ref<Element>?` | `null` | 获取底层已挂载根元素的引用。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 配套类型

### `ButtonVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Primary` | `0` | 高对比度前景色填充，用于当前界面的主要操作。 |
| `Secondary` | `1` | 带边框的表面样式，用于主按钮旁的次要备选操作。 |
| `Ghost` | `2` | 透明背景配悬停浅底色，用于低强调的工具栏与页头操作。 |
| `Danger` | `3` | 带危险色文字与悬停边框的表面样式，用于破坏性操作。 |
| `Text` | `4` | 无边框无内边距的行内触发器，尺寸紧贴自身内容。 |

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 36 px 最小高度，适合紧凑工具栏与表格行内操作。 |
| `Medium` | `1` | 44 px 默认高度，适合表单、对话框与卡片。 |
| `Large` | `2` | 50 px 醒目高度，适合登录页或关键引导操作。 |

## 相关组件

- [操作按钮](/arc/action-button)：在按钮自身经历空闲、加载、成功与失败状态的单次异步提交按钮。
- [状态切换按钮](/arc/action-swap)：多状态变形胶囊（关注 / 已关注、发送 / 已发送），支持弹簧宽度与异步折叠加载环。
- [按钮组](/arc/button-group)：将相关按钮沿水平或垂直接缝拼接在一起并共享滑动悬停高亮。
- [分割按钮](/arc/split-button)：主操作搭配下拉菜单，收纳相近的备选命令。
- [确认变形](/arc/confirm-morph)：支持点击、长按与倒计时模式的原地确认胶囊。
- [复制按钮](/arc/copy-button)：复制文本到剪贴板并在原地变形为对勾确认。

## 源码

- `src/AwA.Arc.Primitives/Buttons/Button.cs`
- NuGet 包：`AwAUI.Arc`
