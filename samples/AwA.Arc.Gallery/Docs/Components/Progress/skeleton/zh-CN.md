---
title: "骨架屏"
summary: "提供矩形、圆形与多行文本形状的流光加载占位组件，支持加载完成后的模糊切换显隐。"
---

<Demo name="Into Content" />

## 何时使用

`Skeleton` 在异步数据到达前预留头像、标题、多行段落或卡片区域的版面轮廓。由于占位形状与最终内容布局高度匹配，数据就绪替换时不会引发页面跳动或视觉偏移。

- **个人资料头部与账号卡片**：在用户信息拉取期间，将 `SkeletonShape.Circle`（`Width="44px"`）与两行 `SkeletonShape.Text` 组合排版。
- **活动动态与评论列表**：堆叠多组头像加多行文本占位，提前呈现动态流结构而不暗示具体条数。
- **订单摘要与仪表板卡片**：为账单合计、摘要面板或指标卡固定占位高度，避免异步接口返回前后控件发生位移。
- **原地平滑切换加载态**：将真实内容放入 `<Skeleton IsLoading="@_loading">`，当 `IsLoading` 变为 `false` 时自动以模糊切换动效展示 `Children`。

## 何时不用

- **可精确度量完成度的任务**：文件上传、行级导入等可计算百分比的任务，请使用 [Progress](/arc/progress) 或 [Progress ring](/arc/progress-ring)。
- **加载完成但列表为空**：数据已返回零条记录时，请使用 [Empty state](/arc/empty-state) 解释空原因并提供操作引导。
- **行内 AI 思考或单行状态提示**：类似 `"正在整理发票..."` 的流光短句，请使用 [Text shimmer](/arc/text-shimmer)。
- **不同骨架形态之间的连续变形**：需要骨架轮廓平滑变形为内容结构时，请使用 [Skeleton morph](/arc/skeleton-morph)。
- **单个按钮等待服务端响应**：请直接使用 [Button](/arc/button) 的加载状态，而不要用骨架块替换操作按钮。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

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

<div class="flex flex-col gap-4 rounded-panel border border-border bg-surface p-5">
    <div class="flex items-center gap-3">
        <Skeleton Shape="@SkeletonShape.Circle" Width="44px" />
        <div class="flex flex-1 flex-col gap-2">
            <Skeleton Shape="@SkeletonShape.Text" Width="45%" />
            <Skeleton Shape="@SkeletonShape.Text" Width="30%" Height="10px" />
        </div>
    </div>
    <Skeleton Shape="@SkeletonShape.Text" Lines="3" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc;
using AwAUI.UI;

var cardBody = new Skeleton
{
    Shape = SkeletonShape.Text,
    Lines = 3,
    IsLoading = isLoading,
    Children =
    [
        new Text(loadedSummary) { Class = "text-sm leading-relaxed text-foreground" },
    ],
};
```

### 线条与几何形状

内置 `SkeletonShape.Rectangle`（`rounded-control h-12 w-full`）、`SkeletonShape.Circle`（`rounded-pill size-10 shrink-0`）与 `SkeletonShape.Text`（`rounded-pill h-3.5 w-full`）三种几何预设，覆盖卡片、头像与文本块。当 `Shape` 为 `Text` 且 `Lines > 1` 时，最后一行会自动缩窄为 `w-3/4`（`75%` 宽度）以贴近自然段落排版。

<Demo name="Lines & Shapes" />

### 结构与状态

1. **占位形状层**：底色采用 `--arc-surface-muted`（`bg-surface-muted`）。对于 `SkeletonShape.Circle`，只设置 `Width` 或只设置 `Height` 时会自动镜像同步另一维尺寸，确保保持正圆。
2. **流光扫掠层（`arc-skeleton-sheen`）**：内置自适应浅色/深色主题的线性渐变扫光层（浅色峰值透明度 `0.48`，深色 `0.09`），并设置 `pointer-events-none`。
3. **加载完成显隐（`IsLoading == false`）**：当 `IsLoading` 变为 `false` 且传入了 `Children` 时，内容以 `animate-arc-blur-swap` 动效呈现；若未传入 `Children` 则返回空 `Fragment`。

### 最佳实践

- **尽量匹配真实内容高度**：合理设置 `Lines`、`Width` 和 `Height`，使 `IsLoading` 切换为 `false` 时的布局位移降到最低。
- **按独立数据区分别包裹**：为不同异步数据源的卡片分别设置 `Skeleton`，避免慢接口阻塞页面其他已就绪区块。
- **加载失败时及时退出加载态**：请求异常时务必将 `IsLoading` 置为 `false` 并在 `Children` 中展示错误 [Alert](/arc/alert) 或重试按钮，不要让骨架屏无限闪烁。

## 动效

- **合成器流光波**：当 `IsLoading` 为 `true` 且 `ArcThemeManager.MotionLevel != ArcMotionLevel.Off` 时，每个占位条会挂载 `ArcAmbientMotion`（`ArcAmbientEffect.SkeletonWave`）驱动流畅扫光。
- **模糊切换过渡**：`IsLoading` 转为 `false` 并渲染 `Children` 时应用 `animate-arc-blur-swap` 过渡动画；在 `ArcMotionLevel.Off` 下跳过流光与切换动画，直接显现真实内容。

## 无障碍与键盘

- **隐藏装饰性占位**：所有占位条与扫光覆盖层均标记 `aria-hidden="true"`，防止屏幕阅读器读出无意义的占位块。
- **忙碌区域提示**：如需要辅助技术播报加载状态，请在外层业务容器设置 `aria-busy="true"` 或配合礼貌的 `role="status"` 状态文本。
- **焦点无干扰**：`Skeleton` 不可聚焦，也不会在加载完成切换为真实内容时抢占用户当前键盘焦点。

## API 参考

`Skeleton` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Shape` | `SkeletonShape` | `SkeletonShape.Rectangle` | 占位几何预设：`Rectangle`、`Circle` 或 `Text`。 |
| `Width` | `string?` | `null` | 可选 CSS 宽度覆盖（如 `"120px"` 或 `"60%"`）；在 `Circle` 下未设 `Height` 时同步为高。 |
| `Height` | `string?` | `null` | 可选 CSS 高度覆盖（如 `"40px"`）；在 `Circle` 下未设 `Width` 时同步为宽。 |
| `Lines` | `int` | `1` | `Shape` 为 `SkeletonShape.Text` 时渲染的行数；最后一行自动缩窄至 `75%`。 |
| `IsLoading` | `bool` | `true` | 为 `true` 时显示骨架占位；为 `false` 时显示 `Children`（若为空则不渲染内容）。 |
| `Children` | `NodeList?` | `null` | `IsLoading` 变为 `false` 后以模糊切换动效呈现的真实内容。 |
| `Class` | `string?` | `null` | 合并到根元素的附加 Tailwind/Arc 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根元素的未匹配属性字典。 |

## 配套类型

### `SkeletonShape`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Rectangle` | `0` | 圆角矩形块（`rounded-control h-12 w-full`），适合图片、输入框与卡片占位。 |
| `Circle` | `1` | 圆形占位（`rounded-pill size-10 shrink-0`），适合头像与圆形图标。 |
| `Text` | `2` | 胶囊端文本行（`rounded-pill h-3.5 w-full`），配合 `Lines` 渲染多行文本。 |

## 相关组件

- [Skeleton morph](/arc/skeleton-morph)：在骨架线框与真实布局之间执行平滑变形过渡。
- [Progress](/arc/progress)：用于可度量完成度的线性进度条。
- [Progress ring](/arc/progress-ring)：环形加载与确定进度指示器。
- [Text shimmer](/arc/text-shimmer)：适用于行内处理中或 AI 思考提示的流光文字。
- [Empty state](/arc/empty-state)：加载完成但无数据可展示时的空状态引导。
- [Avatar](/arc/avatar)：与 `SkeletonShape.Circle` 配对的真实用户头像组件。

## 源码

- `src/AwA.Arc.Primitives/Progress/Skeleton.cs`
- NuGet 包：`AwAUI.Arc`
