---
title: "黑洞吞噬"
summary: "一种删除过渡效果：选中的项目沿对数螺线落入微小奇点，周围内容在引力透镜下绕洞弯曲；撤销时再沿原路径旋转放回。"
---

<Demo name="BlackHole" />

## 何时使用

`BlackHole` 包裹列表、网格或卡片，让删除操作获得鲜明的物理分量。把即将移除的实时 `Element` 目标交给它，调用 `SwallowAsync` 后组件会截取高 DPI 快照，令目标沿对数螺线坠入黑色核心，同时其余内容在点质量引力透镜下围绕奇点弯曲，最后伴随一圈柔和冲击波坍缩。任务完成后，被吞噬的行保持隐藏（`opacity: 0`），以便列表安全移除数据并收拢空隙；撤销时调用 `ReleaseAsync`，待恢复元素在布局中落定后沿相同路径倒放旋回。若未传入 `Child` 或 `Children`，组件将内置展示由同一快照与像素扭曲引擎驱动的邮箱示例。

- **删除或归档多行消息、卡片或文件**，并配合撤销（Undo）操作将它们旋回原位。
- **清空回收站、清除通知或批量归档**：希望删除动作具备明确的终结感。
- **产品演示或引导流程**：用一次令人难忘的删除体验传达可逆交互的质感。

## 何时不用

- **高频、微小的移除操作**（如清除标签或筛选条件）：普通高度收拢更易读。
- **不可逆且无撤销的危险删除**：黑洞仅是视觉反馈而非防误触确认，请先配合 [待发开关](/arc/arming-switch) 或 [按住确认](/arc/hold-to-confirm)。
- **直接包裹数千像素长的滚动列表**：快照与逐像素透镜开销随包裹面积增长，请仅包裹可见视口容器而非超长滚动体。
- **每隔数秒连续删除单条的实时流**：1.3 秒过渡会不断排队堆积。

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

用 `<BlackHole>` 包裹列表容器，并为可删除条目保留 `Element` 引用（`Ref`）。先调用 `SwallowAsync` 吞噬目标，待返回的 `Task` 完成后再从状态中移除条目。执行撤销时，先将条目插回状态并立即调用 `ReleaseAsync`：组件会先把新挂载的节点设为 `opacity: 0` 隐藏，等待布局稳定后将它们旋出归位。

### 声明式 `.awaui`

```xml
@using AwA.Arc.Special

<BlackHole OnReady="@(h => _hole = h)">
    <div class="flex flex-col gap-2">
        @foreach (var row in _rows)
        {
            <div @key="@row.Id" data-black-hole-key="@row.Id" class="rounded-panel border border-border bg-surface p-3">
                @row.Title
            </div>
        }
    </div>
</BlackHole>
```

### 编程式 C#

```csharp
using AwA.Arc.Special;

// 吞噬选中行元素，待坍缩完成后再更新业务状态：
await _hole.SwallowAsync(selectedElements, new BlackHoleOptions
{
    OriginElement = deleteButtonElement,
    Duration = TimeSpan.FromSeconds(2),
});
RemoveSelectedRowsFromState();

// 撤销时先将行恢复到状态中，再解析出实时 Element 执行释放动画：
RestoreRowsIntoState();
await _hole.ReleaseAsync(() => ResolveRestoredElements());
```

### 队列调度、奇点位置与事件

内部通过 `BlackHoleQueue` 自动排队：吞噬尚未结束时请求 `ReleaseAsync` 会在吞噬完成后立即衔接；过渡运行或排队期间 `IsRunning` 保持为 `true`，便于在触发按钮中忽略重复点击。

默认情况下奇点在目标元素的合并包围盒中心打开。可通过 `BlackHoleOptions.Origin`（宿主相对 DIP 坐标）或 `BlackHoleOptions.OriginElement`（例如删除按钮）自定义奇点位置，并通过 `BlackHoleOptions.Duration` 覆盖默认的 1.3 秒时长（释放阶段按 `ReleaseSpeed` 即 `0.92` 倍执行）。订阅 `TransitionStarted` 与 `TransitionCompleted`（`BlackHoleTransitionEventArgs`）可获取过渡方向 `Direction` 与数量 `Count`。

### 结构与状态

1. **内容宿主**：包裹 `Child` 或 `Children`，静止时正常参与布局与指针/键盘交互。
2. **扭曲舞台**：仅在过渡期间激活的 `aria-hidden="true"` `DrawingSurface` 覆盖层，在后台工作线程（`UseWorkerThread = true`，`ManualUIClock` 下同步运行）中绘制像素扭曲 `Bitmap` 帧。
3. **引力透镜背景**：非目标像素围绕爱因斯坦半径（`4 × HoleRadius`）产生空间弯曲与镜像畸变。
4. **坠落目标**：目标区域被切分为 5 px 网格，顶点沿对数螺线向奇点收缩。
5. **奇点与冲击波**：黑色核心（静态半径 `HoleRadius` 5.5 DIP，吞噬时放大 40% 至 7.7 DIP）外绕细光子环，坍缩时释放 90 DIP 冲击波圆环。

| 状态 | 屏幕呈现 |
| --- | --- |
| 静止 | 正常实时内容；舞台层未激活，零额外开销 |
| 吞噬中 | 舞台叠加层绘制透镜弯曲、螺旋坠落、核心扩张、坍缩与冲击波 |
| 已吞噬 | 恢复实时内容，目标元素保持 `opacity: 0` 直到从状态中移除 |
| 等待释放 | 恢复后的元素先以 `opacity: 0` 隐藏并等待布局稳定（最长 1.5 s） |
| 释放中 | 舞台在 `Duration × ReleaseSpeed` 内倒放吞噬轨迹 |

### 最佳实践

- 传入代表完整条目的容器（整行、卡片、磁贴），而非内部文字节点，这样背景与边框会随之一同吸入。
- 将工具栏、页眉及撤销 [提示条](/arc/toast) 放在 `<BlackHole>` 外部，确保动画期间仍可清晰交互。
- 为条目设置稳定的 `data-black-hole-key` 属性（或元素 `Id`），保证释放时可复用缓存的精灵快照。
- 勿仅依赖视觉扭曲表达结果——请在礼貌型实时区域中播报移除数量与撤销入口。

## 动效

- 核心在 190 ms 内打开（带 10% 过冲），吞噬期间膨胀 40%，并在 95 ms 内坍缩。
- 目标网格点在起始 110 ms 后加上每像素距离 1.84 ms 的延迟开始下落，在 610 ms 内按 $\theta = \theta_0 + 0.88 \cdot \ln(r_0 / r)$ 与缓入正弦半径衰减旋入奇点。
- 坍缩触发一道 6 px 宽的冲击波，在 160 ms 内扩散至 `ShockwaveRadius`（90 DIP）。
- 遵循 `ArcThemeManager.MotionLevel`（或实例级 `MotionLevelOverride`）：**Full** 播放完整透镜、螺线与冲击波；**Reduced** 以 200 ms 淡入淡出替代空间扭曲；**Off** 立即切换可见性。

## 无障碍与键盘

- 舞台 `DrawingSurface` 标记了 `aria-hidden="true"` 与 `pointer-events: none`，确保屏幕阅读器与指针命中始终作用于真实 DOM 控件。
- 独立邮箱模式下，每行均为带可读标签的可聚焦按钮；在包裹模式下建议为列表绑定 `Delete`/`Backspace` 快捷键，并通过带 `aria-live="polite"` 的 [提示条](/arc/toast) 播报操作结果与撤销按钮。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在可选条目行与操作按钮之间移动焦点。 |
| `Space` / `Enter` | 选中/取消选中当前焦点行，或触发撤销按钮。 |
| `Delete` / `Backspace` | 在独立模式或示例宿主中删除当前选中的条目。 |

## 响应式与性能说明

- 快照按当前渲染管线缩放比例截取（上限 `2.0x`），实时播放时 CPU 行带像素扭曲通过专用 `BlackHoleFrameWorker` 线程并行计算，避免阻塞 UI 线程。
- 每次调用 `SwallowAsync` 与 `ReleaseAsync` 时均会重新测量宿主边界，从 320 px 窄卡片到桌面宽面板均可自适应。

## API 参考

`BlackHole` 的公开属性、方法、事件与只读状态：

| 属性 / 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Child` | `Node?` | `null` | 要用黑洞舞台包裹的单个 AwAUI 子节点。 |
| `Children` | `NodeList?` | `null` | 要用黑洞舞台包裹的多个 AwAUI 子节点。 |
| `Duration` | `TimeSpan?` | `null` | 单次吞噬时长（为 `null` 时默认 `1.3 s`）；释放阶段时长为其 `ReleaseSpeed` 倍。 |
| `DurationMs` | `int` | `1300` | 当 `Duration` 未设置时的吞噬时长（毫秒）。 |
| `ReleaseSpeed` | `double` | `0.92` | 释放阶段相对于 `Duration` 的时长比例。 |
| `HoleRadius` | `float` | `5.5` | 黑色核心静止半径（DIP，吞噬时增大 40%；透镜半径随其缩放）。 |
| `ShockwaveRadius` | `double` | `90` | 坍缩后冲击波圆环扩散的距离（DIP）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖。 |
| `UseWorkerThread` | `bool` | `true` | 实时播放期间是否在专用后台工作线程渲染扭曲帧。 |
| `Title` | `string` | `"Mailbox"` | 未传入子节点时，独立邮箱模式显示的卡片标题。 |
| `Items` | `IReadOnlyList<BlackHoleItem>?` | `null` | 独立邮箱模式的自定义条目列表；为 `null` 时显示 5 条内置示例消息。 |
| `AutoPlay` | `bool` | `true` | 控制独立演示模式下的自动播放行为。 |
| `OnReady` | `Action<BlackHole>?` | `null` | 组件挂载时触发，便于保存实例以调用 `SwallowAsync` / `ReleaseAsync`。 |
| `OnSwallowed` | `Action<IReadOnlyList<BlackHoleItem>>?` | `null` | 独立模式下条目被吞噬后触发。 |
| `OnRestored` | `Action<IReadOnlyList<BlackHoleItem>>?` | `null` | 独立模式下条目被释放恢复后触发。 |
| `TransitionStarted` | `event EventHandler<BlackHoleTransitionEventArgs>?` | `—` | 队列中的吞噬或释放开始时触发。 |
| `TransitionCompleted` | `event EventHandler<BlackHoleTransitionEventArgs>?` | `—` | 吞噬或释放完成时触发。 |
| `Class` | `string?` | `null` | 合并到根节点上的 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `IsRunning` | `bool` | `false` | 只读状态：过渡或减弱动效淡变正在运行或排队时为 `true`。 |

公开方法：`SwallowAsync(IReadOnlyList<Element> targets, BlackHoleOptions? options = null)`、`ReleaseAsync(IReadOnlyList<Element> targets, BlackHoleOptions? options = null)` 以及 `ReleaseAsync(Func<IReadOnlyList<Element>> resolveTargets, BlackHoleOptions? options = null)`。

## 配套类型

### `BlackHoleDirection`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Swallow` | `0` | 目标沿螺线落入黑洞并保持隐藏。 |
| `Release` | `1` | 目标从黑洞中沿逆向螺线旋回原位。 |

### `BlackHoleOptions`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Origin` | `Point?` | `null` | 以内容宿主为参考的奇点坐标（DIP）；为 `null` 时回退至 `OriginElement` 或目标中心。 |
| `OriginElement` | `Element?` | `null` | 当 `Origin` 为 `null` 时，以其中心作为奇点位置的元素。 |
| `Duration` | `TimeSpan?` | `null` | 覆盖单次调用的吞噬时长；为 `null` 时使用 `BlackHole.Duration`。 |

### `BlackHoleTransitionEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Direction` | `BlackHoleDirection` | `—` | 本次过渡方向（`Swallow` 或 `Release`）。 |
| `Count` | `int` | `—` | 本次过渡移动的目标元素数量。 |

### `BlackHoleItem`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 独立邮箱模式条目的稳定标识符。 |
| `Title` | `string` | `—` | 独立模式下显示的主标题或发件人名称。 |
| `Subtitle` | `string` | `—` | 独立模式下显示的副标题或主题摘要。 |
| `Meta` | `string` | `—` | 独立模式下右侧对齐的时间戳或元信息。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整引力透镜、对数螺线吸入与冲击波渲染。 |
| `Reduced` | `1` | 减弱动效：200 ms 淡入淡出替代空间扭曲。 |
| `Off` | `2` | 关闭动效，立即切换目标显隐状态。 |

## 相关组件

- [碎裂按钮](/arc/shatter-button)：删除时将整行碎裂为 Voronoi 玻璃碎片，撤销时拼合还原。
- [骨架变形](/arc/skeleton-morph)：将占位骨架平滑伸展变形为真实布局内容。
- [拉伸刷新](/arc/stretch-refresh)：带橡皮筋拉伸与行重排动效的下拉刷新动态流。
- [提示条](/arc/toast)：用于播报删除数量并提供撤销按钮的悬浮胶囊。

## 源码

- `src/AwA.Arc.Special.Motion/Loaders/BlackHole.cs`
- NuGet 包：`AwAUI.Arc.Special`
