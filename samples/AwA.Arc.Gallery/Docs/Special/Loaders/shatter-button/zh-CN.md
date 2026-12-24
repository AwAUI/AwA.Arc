---
title: "碎裂按钮"
summary: "两步破坏性删除按钮：点击确认后从按压点将外层 Shatter 容器碎裂为坠落的 Voronoi 玻璃碎片并收拢空隙，撤销时沿原轨迹拼合还原。"
---

<Demo name="Delete a draft" />

## 何时使用

`ShatterButton` 将安全的两步确认按钮与 `Shatter` 容器结合：`Shatter` 对内部子树截取独立快照（`CaptureSubtreeSnapshot`），并在确认瞬间从精准按压点出发将其碎裂为带冲击权重分布的 Voronoi 玻璃碎片。首次点击使按钮进入待确认态（`Child` 与 `ConfirmLabel` 叠放在同一 CSS 网格单元中，切换时按钮宽度绝不跳动）；再次点击触发 `OnConfirm`，使外层 `Shatter` 碎裂坠落并以临界阻尼弹簧收拢高度。撤销时将 `Shatter.Shattered` 设回 `false`，所有碎片将沿原路径倒放拼合。当单独置于 `Shatter` 外部时，`ShatterButton` 也可作为独立的两步确认按钮使用。

- **带撤销功能的可删除列表行、草稿或卡片**：以强烈的玻璃碎裂触感凸显删除重量，同时保持可逆拼合体验。
- **行内破坏性触发器**（`"Delete"` → `"Confirm"`、`"Archive"` → `"Archive draft?"`）：无需弹出模态对话框，轻点两下即可完成防误触确认。
- **独立的防误触操作按钮**：在 `Shatter` 之外凭借自动超时复位（`TimeoutMs`）、`Escape` 取消与失焦复位避免误触发。

## 何时不用

- **同时批量删除列表或网格中的多个选中项**：请使用 [黑洞吞噬](/arc/black-hole) 将多项目一并吸入奇点。
- **生产发布或高危不可逆操作**：请使用 [待发开关](/arc/arming-switch) 或打开确认 [对话框](/arc/dialog)。
- **需要定时长按防误触的紧凑工具栏按钮**：请使用 [按住确认](/arc/hold-to-confirm)。
- **带自定义操作按钮的内联确认提示**：请使用 [变形确认](/arc/confirm-morph)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与特殊动效控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

用 `<Shatter>` 包裹可删除的行或卡片（绑定 `Shattered` 与 `OnShatteredChange`），并将 `<ShatterButton>` 放入其中任意位置——`Shatter` 会向下提供 `ShatterScope` 上下文，使 `ShatterButton` 自动从指针按压点（或键盘激活时的按钮中心点）引爆碎裂。

### 声明式 `.awaui`

```xml
@using AwA.Arc.Special

<Shatter Shattered="@_deleted"
         Pieces="16"
         Collapse="true"
         OnShatteredChange="@(v => _deleted = v)">
    <div class="flex items-center justify-between gap-3 rounded-panel border border-border bg-surface p-4">
        <span>Release notes.md</span>
        <ShatterButton Child="Delete"
                       ConfirmLabel="Confirm"
                       AriaLabel="Remove Release notes.md"
                       TimeoutMs="3000" />
    </div>
</Shatter>
```

### 编程式 C#

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var row = new Shatter
{
    Shattered = _deleted.Value,
    Pieces = 16,
    Collapse = true,
    OnShatteredChange = value => _deleted.Value = value,
    OnShatterEnd = () => Log("Row shattered"),
    OnRestoreEnd = () => Log("Row restored"),
    Child = new Div
    {
        Class = "flex flex-wrap items-center justify-between gap-3 rounded-panel border border-border bg-surface p-4",
        Children =
        [
            new Span("Release notes.md"),
            new ShatterButton
            {
                Child = "Delete",
                ConfirmLabel = "Confirm",
                AriaLabel = "Remove Release notes.md",
                TimeoutMs = 3000,
                OnConfirm = () => ArchiveDraft(),
            },
        ],
    },
};
// 撤销时将 _deleted.Value 设回 false 并重绘即可拼合还原该行。
```

## 示例

### 仅确认模式

置于 `Shatter` 包装器之外时，`ShatterButton` 作为独立的两步确认按钮工作。首次按下进入待确认态（`data-armed="true"`），在 `TimeoutMs` 内再次按下执行 `OnConfirm`，按 `Escape` 或失去焦点则取消。

<Demo name="Confirmation only" />

### 结构与状态

1. **确认按钮（`ShatterButton`）**：原生 `<button type="button">`，内部通过单个 `grid place-items-center` 单元格重叠放置默认 `Child`（`"Delete"`）与待确认 `ConfirmLabel`（`"Confirm"`），确保切换时不发生水平宽度跳变。
2. **屏幕阅读器播报器**：隐藏的 `role="status"` / `aria-live="polite"` 元素，进入待确认态时播报 `"Press again to confirm."`。
3. **内容宿主（`Shatter`）**：承载 `Child` / `Children`，碎裂后自动标记 `inert` 与 `aria-hidden="true"`，并在 140 ms 裂纹蔓延阶段轻微震颤。
4. **Voronoi 碎片叠加层（`DrawingSurface`）**：基于独立子树 `Bitmap` 快照裁剪出 `Pieces`（`3..48`，默认 `16`）块受冲击点加权的多边形玻璃碎片，在重力（`1500 px/s²`）与 3D 透视下翻滚坠落并反射高光。

### 最佳实践

- 当多行均展示相同的 `"Delete"` 按钮时，务必提供具象的 `AriaLabel`（如 `"Remove Release notes.md"`）。
- 破坏性行项目建议保持 `Confirm = true`；仅当行旁紧邻即刻可用的 Undo 按钮时再考虑设为 `false`。
- 在列表中保持 `Collapse = true`，使后续行在碎片坠落过程中平稳滑入补位。

## 动效

- **待确认切换**：默认标签与确认标签在同一网格单元内以 `150 ms` 缓出曲线交叉淡变与微幅位移；超时 `TimeoutMs`（默认 `3000 ms`）、按下 `Escape` 或失焦会自动复位。
- **碎裂动画（`Shatter`）**：裂纹在 `140 ms` 内从撞击点向外蔓延并伴随宿主高频微颤；靠近撞击点的碎片率先高速弹出并在 `PerspectiveDistance = 900` 透视层中翻滚坠落与闪烁镜面高光（`900 ms`），同时容器高度以 `0.42 s` 临界阻尼弹簧收拢。
- **还原动画（`Shatter`）**：将 `Shattered` 置回 `false` 后在 `640 ms` 内以三次缓出曲线倒放原碎片轨迹并重新展开高度，且支持双向随时打断衔接。
- 遵循 `ArcThemeManager.MotionLevel`（或 `Shatter.MotionLevelOverride`）：**Full** 播放 Voronoi 裂纹与 3D 翻滚碎片；**Reduced** 以 `200 ms` 内容淡出与高度收拢替代；**Off** 立即切换碎裂/还原状态。

## 无障碍与键盘

- `ShatterButton` 渲染为可聚焦的 `<button type="button">`，同步 `data-armed`、可选 `AriaLabel`（`aria-label`）以及通过 `Rest` 透传的其余属性。
- 进入待确认态时向隐藏的 `role="status"` / `aria-live="polite"` / `aria-atomic="true"` 区域写入 `"Press again to confirm."`。
- 通过键盘激活（`IsSynthetic` 或 `PointerId < 0`）时，`Shatter` 自动以按钮中心点作为裂纹撞击原点。
- 碎裂完成后，`Shatter` 为隐藏的内容宿主设置 `inert` 与 `aria-hidden="true"`，防止焦点落入已删除内容。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 移入或移出 `ShatterButton`（失焦时自动取消待确认状态）。 |
| `Enter` / `Space` | 当 `Confirm = true` 时首次按下进入待确认态；第二次按下执行 `OnConfirm` 并击碎外层 `Shatter`。 |
| `Escape` | 取消待确认状态，恢复初始按钮文案。 |

## 响应式与性能说明

- `Shatter` 每次碎裂仅截取一次独立子树快照，并根据全部碎片轨迹动态计算 `DrawingSurface` 覆盖矩形；静止时零后台计时器开销。
- 两个按钮文案共享同一 CSS 网格单元（`col-start-1 row-start-1`），待确认态切换不会改变按钮宽度或导致外层弹性布局换行。

## API 参考

### `ShatterButton` 属性与回调

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Child` | `Node?` | `null` | 静止状态按钮文案（为 `null` 时默认 `"Delete"`；支持字符串隐式转换）。 |
| `ConfirmLabel` | `Node?` | `null` | 等待第二次点击时显示的文案（为 `null` 时默认 `"Confirm"`）。 |
| `Confirm` | `bool` | `true` | 是否需要二次点击确认；设为 `false` 时首次点击直接触发。 |
| `TimeoutMs` | `int` | `3000` | 未确认状态自动复位的超时毫秒数。 |
| `Disabled` | `bool` | `false` | 禁用按钮并以 50% 不透明度显示。 |
| `AriaLabel` | `string?` | `null` | 原生按钮的无障碍名称（如 `"Remove Ada Lovelace"`）。 |
| `OnConfirm` | `Action?` | `null` | 确认完成后、击碎外层 `Shatter` 之前触发。 |
| `Class` | `string?` | `null` | 合并到按钮元素上的额外 Tailwind 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到 `<button>` 元素的其余未匹配属性。 |

### `Shatter` 包装器属性与回调

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Child` | `Node?` | `null` | 要快照并碎裂为玻璃碎片的单个子节点。 |
| `Children` | `NodeList?` | `null` | 要快照并碎裂为玻璃碎片的多个子节点。 |
| `Shattered` | `bool?` | `null` | 受控碎裂状态；设回 `false` 即可撤销拼合。为 `null` 时非受控。 |
| `DefaultShattered` | `bool` | `false` | `Shattered` 为 `null` 时的初始碎裂状态。 |
| `Pieces` | `int` | `16` | Voronoi 碎片数量（`3..48`），种子聚集在撞击点附近。 |
| `Collapse` | `bool` | `true` | 碎裂后是否收拢容器高度并在还原时重新展开。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖。 |
| `OnShatteredChange` | `Action<bool>?` | `null` | 内部 `ShatterButton` 确认后触发并传入 `true`。 |
| `OnShatterEnd` | `Action?` | `null` | 碎片坠落且高度收拢全部结束后触发。 |
| `OnRestoreEnd` | `Action?` | `null` | 碎片倒放拼合且内容恢复可交互后触发。 |
| `Class` | `string?` | `null` | 合并到 `Shatter` 根元素上的额外 Tailwind 类。 |
| `Style` | `string?` | `null` | 应用于 `Shatter` 根元素的内联 CSS 样式。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到 `Shatter` 根元素的其余未匹配属性。 |

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 Voronoi 裂纹蔓延、3D 玻璃碎片翻滚、镜面高光与逆向拼合动画。 |
| `Reduced` | `1` | 减弱动效：200 ms 内容交叉淡出并收拢高度，不渲染碎片。 |
| `Off` | `2` | 关闭动效，立即切换碎裂或还原状态。 |

## 相关组件

- [黑洞吞噬](/arc/black-hole)：将多个选中行或文件磁贴一并吸入奇点的引力透镜删除过渡。
- [变形确认](/arc/confirm-morph)：原位展开为确认控制的破坏性按钮。
- [按住确认](/arc/hold-to-confirm)：适用于紧凑工具栏的按住确认触发器。
- [待发开关](/arc/arming-switch)：适用于高风险重要操作的带护盖两步安全开关。

## 源码

- `src/AwA.Arc.Special.Motion/Loaders/ShatterButton.cs`
- NuGet 包：`AwAUI.Arc.Special`
