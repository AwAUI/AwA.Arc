---
title: "Folder stack 文件夹堆叠"
summary: "带 3D 翻折磨砂玻璃前盖的交互式文件夹预览，卡片可如手牌般扇形展开并支持飞出大图预览。"
---

<Demo name="FolderStack" />

## 何时使用

`FolderStack` 呈现一个带有半透明磨砂玻璃前盖的文件夹口袋，内部照片边缘微微露出。鼠标悬停或点击时，前盖以 3D 透视向前翻折打开，文件卡片随之中轴向外呈扇形展开如同一手纸牌；悬停或聚焦任意卡片会将其向上抬起并轻轻推开相邻卡片；点击卡片则会将其飞出至舞台中央，在模糊遮罩前大图预览，其余卡片随之收回文件夹内。

- **首屏焦点与空状态引导**：无需铺开整页网格即可直观展示文件夹、相册或工作区内包含的内容。
- **附件与交付物预览**：为少量图片附件或设计稿提供富有触感与层次感的展开交互。
- **作品集与灵感锦集**：在紧凑卡片空间内精致呈现一组精选视觉作品。

## 何时不用

- **密集的文件管理场景**：当用户需要排序、筛选或扫描大量文件时，请改用 [Table](/arc/table)、[Data grid](/arc/data-grid) 或 [Photo grid](/arc/photo-grid)。
- **大批量图片集合**：超过约 7 张可见卡片时扇形手牌会显得拥挤；请使用 [Lightbox gallery](/arc/lightbox-gallery) 或 [Photo grid](/arc/photo-grid)。
- **无缩略图的纯文本列表**：卡片专为照片缩略图或 `Painter` 矢量视觉作品设计。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Visuals 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<FolderStack Label="Moodboard"
             StageHeight="400"
             MaxVisible="5"
             OpenOnHover="true"
             Items="@moodboardFiles" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var files = new[]
{
    new FolderStackItem { Id = "chair", Title = "lounge-chair.jpg", Alt = "Oak lounge chair", SceneIndex = 0 },
    new FolderStackItem { Id = "lamp", Title = "ceramic-lamp.jpg", Alt = "Ceramic lamp", SceneIndex = 1 },
    new FolderStackItem { Id = "throw", Title = "linen-throw.jpg", Alt = "Linen throws", SceneIndex = 3 },
};

var folder = new FolderStack
{
    Label = "Moodboard",
    StageHeight = 400f,
    MaxVisible = 5,
    OpenOnHover = true,
    Items = files,
    OnOpenChange = isOpen => Console.WriteLine($"文件夹展开状态: {isOpen}"),
    OnSelectionChanged = (_, item) => Console.WriteLine($"当前预览: {item?.Title ?? "无"}"),
};
```

### 悬停展开、固定与命令式控制

- `OpenOnHover`（默认 `true`）允许鼠标指针移入文件夹时自动展开、移出舞台时自动收起，点击触发器将其固定打开后除外。触控与键盘始终通过点按或激活切换开关。
- `MaxVisible`（默认 `5`，范围 `1..12`）限制同时扇形展开的卡片数量，而底部的统计标签仍会计算全部 `IsVisible = true` 的文件数。
- 传入 `IsOpen` 与 `SelectedItem` 可进入受控模式，也可直接调用 `Open()`、`Close()`、`Toggle()`、`OpenPreview(item)` 与 `ClosePreview()` 进行命令式控制。
- 设置 `ReduceTransparency = true` 可关闭前盖与预览遮罩的背景模糊，改用不透明表面渲染。

### 最佳实践

- 建议将 `MaxVisible` 保持在 `3` 到 `7` 之间，确保扇形展开的卡片易于点选和辨识。
- 为每张 `FolderStackItem` 填写 `Title` 与 `Alt`，让飞出预览标题与屏幕阅读器播报内容清晰准确。
- 当卡片需要飞出到中央大图预览时，建议保留至少 `360px`–`400px` 的 `StageHeight`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **3D 翻盖与错峰扇形展开**：磨砂前盖通过物理弹簧沿底边进行 3D 透视翻折，同时卡片自中心向两侧错峰展开；悬停或聚焦卡片会将其抬升并轻轻推开左右邻近卡片。
- **飞出预览形变**：激活卡片时，该卡片通过形变弹簧飞至模糊遮罩前的舞台中央，其余卡片收回文件夹内；关闭时可从任意中途状态平滑逆向还原。
- **DrawingSurface 渲染**：前盖透视、弹簧物理与卡片矩阵全部在 `DrawingSurface` 上直接绘制，每帧零节点重建，并完整遵循 `ArcThemeManager.MotionLevel`（**Full** 播放物理弹簧，**Reduced** 改为不带空间飞行的快速淡入淡出，**Off** 立即切换）。

## 无障碍与键盘

- 根容器暴露 `role="group"` 与由 `Label` 提供的 `aria-label`。
- 文件夹触发器同步更新 `aria-expanded`，并使用 `Label` 与 `CountFormat` 拼接的无障碍标签描述当前文件数量。
- 打开大图预览时预览容器设置 `aria-hidden="false"`，关闭按钮采用 `CloseLabel` 作为 `aria-label`；按 `Escape` 优先关闭当前预览，再次按 `Escape` 收起打开的文件夹。

### 键盘操作

| 按键 | 操作 |
| --- | --- |
| `Enter` / `Space` | 在文件夹触发器上展开或收起文件夹；在扇形卡片上打开飞出预览。 |
| `ArrowLeft` / `ArrowUp` | 将焦点移至扇形手牌中的上一张启用卡片。 |
| `ArrowRight` / `ArrowDown` | 将焦点移至扇形手牌中的下一张启用卡片。 |
| `Escape` | 关闭当前飞出预览；若无预览打开，则合上文件夹。 |

## API 参考

`FolderStack` 的公开属性、方法与回调：

| 属性 / 方法 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<FolderStackItem>?` | `null` | 文件夹中的文件列表；为 `null` 或空时默认展示内置 7 份灵感板文件。 |
| `IsOpen` | `bool?` | `null` | 受控模式下的展开状态；为 `null` 时从 `DefaultIsOpen` 开始内部管理。 |
| `DefaultIsOpen` | `bool` | `false` | 非受控模式下的初始展开状态。 |
| `SelectedItem` | `FolderStackItem?` | `null` | 受控模式下当前处于飞出预览状态的文件，未预览时为 `null`。 |
| `MaxVisible` | `int` | `5` | 同时扇形展开的最大可见文件数（限制在 `1..12`）。 |
| `OpenOnHover` | `bool` | `true` | 鼠标悬停时是否自动展开、离开舞台时收起（点击固定后除外）。 |
| `StageHeight` | `float` | `400` | 文件夹舞台的固定高度（像素）。 |
| `Label` | `string` | `"Folder"` | 显示在文件夹下方并作为无障碍名称的文件夹标题。 |
| `CountFormat` | `string` | `"{0} files"` | 文件夹下方可见文件数量的格式化字符串。 |
| `PreviewLabelFormat` | `string` | `"Preview {0}"` | 每张文件卡片的无障碍名称格式（`{0}` 为文件标题）。 |
| `CloseLabel` | `string` | `"Close preview"` | 预览关闭按钮的无障碍标签。 |
| `ReduceTransparency` | `bool` | `false` | 为 `true` 时关闭前盖与预览遮罩的背景模糊，改用不透明表面。 |
| `OnOpenChange` | `Action<bool>?` | `null` | 文件夹展开/收起状态变化时触发。 |
| `OnSelectionChanged` | `Action<FolderStackItem, FolderStackItem>?` | `null` | 飞出预览文件变化时触发，参数为 `(oldItem, newItem)`。 |
| `OnItemInvoked` | `Action<FolderStackItem, int>?` | `null` | 用户激活某张启用卡片时触发。 |
| `CurrentIsOpen` | `bool` | `false` | 只读属性，反映当前文件夹是否处于展开状态。 |
| `CurrentSelectedItem` | `FolderStackItem?` | `null` | 只读属性，反映当前正在预览的文件项。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性字典。 |
| `Open()` / `Close()` / `Toggle()` | `void` | `—` | 命令式打开、关闭或切换文件夹展开状态。 |
| `OpenPreview(item)` / `ClosePreview()` | `void` | `—` | 命令式打开或关闭指定文件的大图飞出预览。 |

## 配套类型

### `FolderStackItem`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 文件的可选稳定标识符。 |
| `Title` | `string` | `""` | 飞出预览下方展示并供辅助技术朗读的文件短标题。 |
| `Caption` | `string?` | `null` | 可选副标题或附加说明信息。 |
| `Alt` | `string?` | `null` | 图像的无障碍替代描述；当 `Title` 为空时也用作回退标题。 |
| `Image` | `Bitmap?` | `null` | 可选位图，按 `UniformToFill` 裁切绘制在卡片上。 |
| `Painter` | `Action<DrawingContext, Rect>?` | `null` | 可选自定义矢量绘制委托，用于程序化绘制卡片画面。 |
| `SceneIndex` | `int?` | `null` | 可选内置风景插画索引（`0..11`），以纯矢量方式绘制。 |
| `AccentColor` | `Color?` | `null` | 未提供图片或内置场景时，程序化占位视觉的可选强调色。 |
| `IsEnabled` | `bool` | `true` | 该文件卡片是否允许聚焦、悬停抬起及打开预览。 |
| `IsVisible` | `bool` | `true` | 该文件是否计入总数并参与文件夹扇形展开。 |

## 相关组件

- [Cover flow](/arc/cover-flow)：带镜像地面倒影的 3D 透视专辑封面轮播。
- [Infinite moodboard](/arc/infinite-moodboard)：支持惯性漫游与缩放的无限二维灵感画布。
- [Lightbox gallery](/arc/lightbox-gallery)：点击缩略图网格展开全视口灯箱查看。
- [Photo grid](/arc/photo-grid)：支持等高行与瀑布流的响应式摄影图库布局。
- [Product gallery](/arc/product-gallery)：带缩略图条与悬停放大的多角度商品图库。

## 源码

- `src/AwA.Arc.Special.Visuals/Galleries/FolderStack.cs`
- NuGet 包：`AwAUI.Arc.Special`
