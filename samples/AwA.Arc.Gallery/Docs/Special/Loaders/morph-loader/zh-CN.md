---
title: "变形加载器"
summary: "由四根连续矢量笔画构成的小巧加载器：在跳跃圆点、呼吸竖条、旋转圆环与翻滚方块之间平滑形变，任务完成时原位折叠为对勾或叉号。"
---

<Demo name="MorphLoader" />

## 何时使用

`MorphLoader` 是在 24 单位矢量网格上仅用四根连续圆头笔画绘制的紧凑加载指示器。工作运行时它在四种形态（`Dots`、`Bars`、`Ring` 或 `Square`）之间循环；当 `Status` 变为 `Success` 或 `Error` 时，同一组四根笔画会在原位以 35 ms 逐笔错开折叠为对勾或叉号，并伴随 1.14× 轻弹。将 `Status` 设回 `Loading` 会重新收拢笔画回到加载形状，使单个实例可以无缝复用而不引发布局位移。

- **结果应原位呈现的行内进度**：置于按钮、表格行、输入框后缀或工具栏中紧邻保存操作。
- **结果明确的短时操作**：保存、发布、上传、发送或同步。
- **图标尺度下的清晰矢量指示**：默认继承文字前景色（`Foreground`）或主题语义色，在 16–48 px 尺寸下均锐利协调。

## 何时不用

- **工作总量已知的确定进度**：请使用 [进度条](/arc/progress) 或带 `Progress` 的 [点阵加载器](/arc/dot-matrix-loader)。
- **结构化卡片或列表的内容占位**：请使用 [骨架屏](/arc/skeleton) 或 [骨架变形](/arc/skeleton-morph)。
- **需要整颗按钮切换文案并庆祝里程碑**：请使用 [庆祝按钮](/arc/celebrate-button) 或带加载态的 [按钮](/arc/button)，或在自建按钮内嵌入装饰性的 `MorphLoader`。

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

用业务状态驱动 `Status`，并在产品中保持统一的 `Variant`。未设置参数时，加载器默认渲染 24 px 的三点波浪跳跃形态（第四根笔画隐藏于中心，在切换至 `Bars`、`Ring`、`Square` 或结果态时顺滑伸展）。

### 声明式 `.awaui`

```xml
@using AwA.Arc.Special

<MorphLoader Variant="MorphLoaderVariant.Ring"
             Size="20"
             StrokeWidth="2.5f"
             Status="@_saveStatus"
             OnSettled="@HandleLoaderSettled" />
```

### 编程式 C#

```csharp
using AwA.Arc.Special;

var loader = new MorphLoader
{
    Variant = MorphLoaderVariant.Ring,
    Size = 20f,
    StrokeWidth = 2.5f,
    Status = MorphLoaderStatus.Loading,
    OnSettled = e =>
    {
        // 在对勾或叉号完成折叠、轻弹与变色后触发。
        if (e.Status is MorphLoaderStatus.Success or MorphLoaderStatus.Error)
        {
            ScheduleReset();
        }
    },
};
```

### 形态、尺寸与语义色调

| 形态 | `Loading` 期间的动画 |
| --- | --- |
| `Dots`（默认） | 三个圆点沿波浪轨迹跳跃 3.2 网格单位并在顶端略微放大；第四根笔画隐藏在中心 |
| `Bars` | 四条竖条自左向右依次在 4.5 到 12 单位之间伸长与缩短 |
| `Ring` | 四段圆弧以每秒 330° 顺时针旋转并交替呼吸弧长 |
| `Square` | 方块短暂静止后翻转四分之一圈，同时四角张开又合拢 |

| 状态 | 呈现结果 |
| --- | --- |
| `Loading` | 播放当前 `Variant` 循环动画 |
| `Success` | 折叠为对勾，`Tone = true` 时使用 `SuccessColor`（默认主题 `Success`） |
| `Error` | 折叠为叉号，`Tone = true` 时使用 `DangerColor`（默认主题 `Danger`） |

画布将 24 单位网格等比缩放至 `Size × Size`（默认 `24` px），状态切换从不改变占位尺寸。行内使用推荐 `16–32 px`（`16 px` 时可将 `StrokeWidth` 设为 `3` 以匹配相邻图标线宽），空状态推荐 `48 px` 及以上。关闭 `Tone = false` 可让结果图形保持前景色；开启 `ShowLabel = true` 可在方形下方显示状态文本。

### 在按钮内部作为装饰性加载器

当把 `MorphLoader` 放入自身会播报状态的 [按钮](/arc/button) 或列表行内部时，请设置 `IsDecorative = true` 避免屏幕阅读器重复播报，并监听 `Settled` / `OnSettled` 在轻弹结束后复位按钮。

### 最佳实践

- 在产品内选定单一 `Variant` 保持一致的加载视觉语言。
- 重试时直接将 `Status` 切回 `MorphLoaderStatus.Loading` 复用同一实例——每条笔画弹簧都会继承当前速度流畅回归循环。
- 独立作为状态指示器使用时，提供贴合场景的 `Labels`（`"Saving"`、`"Saved"`、`"Couldn't save"`）或 `Label`。

## 动效

- 每根笔画的中心坐标、长度、方向、弯曲度、线宽与透明度均由临界阻尼弹簧驱动，全程零每帧堆分配与零 DOM 重建；运行途中切换 `Variant` 会保留动量并在约 0.46 s 内平滑过渡到位。
- 进入 `Success` 或 `Error` 时，循环先在静止姿态停顿一帧，四根笔画每隔 35 ms 依次折叠（视觉时长约 0.52 s），同时整体转正（约 0.6 s）、在 420 ms 内完成 `1 → 1.14 → 1` 轻弹，并在 240 ms 内于 OKLab 色彩空间过渡到成功或危险色调。
- 遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：**Full** 播放完整弹簧形变、旋转、轻弹与 OKLab 变色；**Reduced** 停留在静态代表形状，`Loading` 时以 `1.8 s` 周期呼吸透明度（`1 ↔ 0.45`），结果态立即切换；**Off** 以全不透明静态呈现所有状态且不呼吸。

## 无障碍与键盘

- 非交互被动指示器（`pointer-events: none`），不接收焦点或键盘事件。
- 默认暴露 `role="status"` 与 `aria-live="polite"`，`aria-label` 取自 `Label` 或 `Labels`（默认 `"Loading"`、`"Done"`、`"Failed"`），并以清晰的图形变化（对勾/叉号）配合颜色传达结果。
- 设为 `IsDecorative = true` 时移除 `role` 与 `aria-live` 并附加 `aria-hidden="true"`。

## 响应式与性能说明

- 始终占据精确的 `Size × Size` 正方形尺寸（开启 `ShowLabel = true` 时包含下方单行标签），绝不拉伸变形。
- `UIClock` 帧循环仅在 `Loading`（`Full` 或 `Reduced` 等级）或折叠落定期间运行，静止或卸载后自动停止。

## API 参考

`MorphLoader` 的公开属性、回调与事件：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Variant` | `MorphLoaderVariant` | `MorphLoaderVariant.Dots` | 加载形态（`Dots`、`Bars`、`Ring` 或 `Square`）。 |
| `Status` | `MorphLoaderStatus` | `MorphLoaderStatus.Loading` | 当前状态（`Loading`、`Success` 或 `Error`）。 |
| `Size` | `float` | `24` | 逻辑像素正方形边长（24 单位矢量网格等比缩放）。 |
| `StrokeWidth` | `float` | `2.5` | `Ring`、`Square`、对勾与叉号的描边粗细（24 单位网格基准）。 |
| `Tone` | `bool` | `true` | 结果态是否自动切换主题 `Success`/`Danger` 语义色；`false` 保留 `Foreground`。 |
| `IsDecorative` | `bool` | `false` | 设为 `true` 时添加 `aria-hidden="true"` 并静默实时区域播报。 |
| `Label` | `string?` | `null` | 可选单字符串无障碍标签（及开启 `ShowLabel` 时的可见文本）覆盖。 |
| `Labels` | `MorphLoaderLabels?` | `null` | 按状态配置的无障碍标签包；为 `null` 时从本地化目录解析。 |
| `ShowLabel` | `bool` | `false` | 为 `true` 时在加载器下方显示当前状态文案。 |
| `Foreground` | `Color?` | `null` | 加载态笔画颜色；依次回退至 `Color` 与主题 `Foreground`。 |
| `Color` | `Color?` | `null` | `Foreground` 的兼容别名属性。 |
| `SuccessColor` | `Color?` | `null` | 可选覆盖 `Success` 对勾颜色（默认主题 `Success`）。 |
| `DangerColor` | `Color?` | `null` | 可选覆盖 `Error` 叉号颜色（默认主题 `Danger`）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖。 |
| `OnStatusChanged` | `Action<MorphLoaderStatus>?` | `null` | `Status` 切换为新值时触发。 |
| `OnSettled` | `Action<MorphLoaderSettledEventArgs>?` | `null` | 结果图形完成折叠、轻弹与着色后触发的回调。 |
| `Settled` | `event EventHandler<MorphLoaderSettledEventArgs>?` | `—` | 与 `OnSettled` 同步触发的结果落定事件。 |
| `OnReady` | `Action<MorphLoader>?` | `null` | 组件挂载时触发，传入当前实例。 |
| `Class` | `string?` | `null` | 合并到根节点上的 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |

## 配套类型

### `MorphLoaderVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Dots` | `0` | 三个圆点呈波浪形跳跃。 |
| `Bars` | `1` | 四条竖条依次伸长与缩短。 |
| `Ring` | `2` | 四段圆弧在呼吸长度的同时顺时针旋转。 |
| `Square` | `3` | 方块每次翻转四分之一圈并张合四角。 |

### `MorphLoaderStatus`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Loading` | `0` | 加载中状态，循环播放当前 `Variant` 形态。 |
| `Success` | `1` | 成功状态，四根笔画折叠为对勾。 |
| `Error` | `2` | 失败状态，四根笔画折叠为叉号。 |

### `MorphLoaderLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Loading` | `string` | `"Loading"` | `Loading` 状态下的无障碍名称。 |
| `Success` | `string` | `"Done"` | `Success` 状态下的无障碍名称。 |
| `Error` | `string` | `"Failed"` | `Error` 状态下的无障碍名称。 |

### `MorphLoaderSettledEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Status` | `MorphLoaderStatus` | `—` | 当前静止展示的结果状态（`Success` 或 `Error`）。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧笔画形变、旋转、轻弹与 240 ms OKLab 色彩缓动。 |
| `Reduced` | `1` | 减弱动效：静态形态并在 `Loading` 期间以 1.8 s 呼吸透明度，结果立即切换。 |
| `Off` | `2` | 关闭动效，以全不透明静态形态呈现且不呼吸。 |

## 相关组件

- [点阵加载器](/arc/dot-matrix-loader)：支持六种不确定图案与确定 `Progress` 填充的 LED 点阵加载器。
- [进度条](/arc/progress)：适用于已知完成比例的线性确定进度条。
- [骨架屏](/arc/skeleton)：适用于内容初次加载的静态或呼吸占位块。
- [骨架变形](/arc/skeleton-morph)：从占位骨架平滑伸展变形为真实布局块的容器。

## 源码

- `src/AwA.Arc.Special.Motion/Loaders/MorphLoader.cs`
- NuGet 包：`AwAUI.Arc.Special`
