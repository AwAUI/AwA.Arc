---
title: "撕揭贴纸墙"
summary: "带真实物理折痕的模切乙烯基贴纸画板：悬停翘起边角、拖拽折回露出纸质背衬、拉过阈值揭下并可保存排布位置。"
---

<Demo name="StickerPeel" />

## 何时使用

`StickerPeel` 提供一面可由用户亲手装饰的贴纸表面。每张贴纸自带白色模切描边；指针悬停会轻翘起最近的一角（圆形贴纸从最近圆周点翘起），拉动会沿着真实的垂直平分线折起并露出暖色纸质背衬与光泽高光；拉过剥离阈值后贴纸会抬升 3% 脱离底板并跟随手势移动，松手后平稳贴附在落点上，同时输出归一化位置（`0..1` 坐标与旋转角）供持久化保存。

- **个人主页与团队墙**：让成员用获得的勋章与贴纸自由装点专属角落。
- **发布会与活动专题页**：作为可触碰的趣味亮点，为愿意交互的访客带来惊喜反馈。
- **成就陈列架与贴纸册**：随时间积累新贴纸，并将用户排版写回 `Positions`。

## 何时不用

- **需要表达严格排序或优先级**：贴纸坐标仅用于装饰而非数据顺序；若排序本身具有业务含义，请使用 [Reorderable list](/arc/reorderable-list)。
- **承载大段阅读文本**：贴纸适合图标或简短口号，且折角背面只显示素白背衬纸。
- **高频录入的工具与表单界面**：趣味拖拽物理会分散用户完成任务的注意力。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Motion 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<StickerPeel Label="Laptop lid"
             Height="320"
             Stickers="@_stickers"
             Positions="@_positions"
             PositionsChanged="@HandlePositionsChanged" />
```

### C# 示例

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var board = new StickerPeel
{
    Label = "Laptop lid",
    Height = 320f,
    Stickers =
    [
        new StickerPeelItem
        {
            Id = "ship",
            Label = "Ship it sticker",
            Shape = StickerPeelShape.Pill,
            X = 0.30,
            Y = 0.35,
            Rotate = -6.0,
            Content = new Div
            {
                Class = "flex items-center justify-center",
                Style = "width: 112px; height: 40px; background: #ffd84d;",
                Children = [new Text("Ship it") { Class = "font-bold text-sm text-[#1f1f1f]" }],
            },
        },
        new StickerPeelItem
        {
            Id = "hello",
            Label = "Hello sticker",
            Shape = StickerPeelShape.Circle,
            X = 0.68,
            Y = 0.55,
            Rotate = 8.0,
        },
    ],
    PositionsChanged = args => savedPositions.Value = args.Positions,
};
```

### 模切形状与位置持久化

- **模切轮廓（`StickerPeelShape`）**：`Rounded`（14 px 圆角矩形）与 `Pill`（两端全圆角胶囊）从最近角沿对角线揭起；`Circle`（以较短边为直径）从离指针最近的圆周点揭起。自定义 `Content` 请固定宽高，白色模切边与阴影会自动包裹生成；建议单面画板控制在十余张贴纸以内以保持清晰。
- **底板内容与尺寸**：可通过 `Child`、`Content` 或 `Children` 在贴纸层下方放置衬底内容，并通过 `Height` 或 `MinHeight`（默认 `280px`）控制画板高度。
- **保存与还原 `Positions`**：每张贴纸位置由表面比例 `(X, Y)`（`0..1`）和角度 `AngleDeg`（`Rotate`）组成，容器缩放时排布比例自动保持一致。外部更新 `Positions` 或通过 `OnReady` 调用 `Reset()` / `SetPositions(...)` 时，贴纸会顺滑滑行至目标位置。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **折角物理与剥离**：悬停时最近角翘起 `10px`；拖拽时沿真实中垂线（限制在 `±35°` 倾角内）向后翻折，呈现乙烯基反光高光、向下投影与暖白背衬纸。拉过剥离阈值后整张贴纸抬升 3% 并伴随 `200ms` 投影淡入，拖到画板边缘时触发橡皮筋弹性阻力。
- **临界阻尼弹簧落位**：松手后贴纸无过冲地稳妥贴附到表面，整个动画过程中零逐帧 DOM 重建。
- **动效等级**：遵循 `MotionLevel` 或 `ArcThemeManager.MotionLevel`。在 **Reduced** 与 **Off** 模式下跳过悬停翘角与折叠几何，按下即 1:1 拾起并跟随指针移动。

## 无障碍与键盘

- 画板容器标记为 `role="group"` 并以 `Label` 命名；每张贴纸标记为 `role="button"`、设置 `aria-roledescription="sticker"`，并在拿取中通过 `aria-pressed` 反映状态，同时经 `aria-live="polite"` 实时区播报揭下、拾起、贴附与复位操作。
- 指针点击不显示焦点环，键盘导航时会在当前贴纸外绘制统一的焦点环。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在贴纸间切换焦点；若当前正拿着贴纸，Tab 离开会将其就地贴下。 |
| `Enter` / `Space` | 拾起当前聚焦的贴纸，或将其贴附在当前坐标。 |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | 每次移动拿起的贴纸 `10px`（按住 `Shift` 时步长为 `40px`）。 |
| `Escape` | 取消移动并将贴纸放回拾起前的原始位置。 |

## API 参考

`StickerPeel` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Height` | `float?` | `null` | 显式设置画板的固定高度（逻辑像素）。 |
| `Label` | `string` | `"Stickers"` | 贴纸画板的无障碍名称。 |
| `MinHeight` | `float?` | `null` | 画板最小高度（像素，默认 `280`）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 单实例动效等级覆盖（默认读取 `ArcThemeManager.MotionLevel`）。 |
| `Positions` | `IReadOnlyDictionary<string, StickerPlacement>?` | `null` | 按贴纸 `Id` 索引的受控位置映射；更新后贴纸会平滑滑行至新坐标。 |
| `Stickers` | `IReadOnlyList<StickerPeelItem>?` | `null` | 贴纸数据集合；为 `null` 时渲染内置 4 张示例贴纸。 |
| `Child` | `Node?` | `null` | 绘制在贴纸层下方的单个衬底节点。 |
| `Content` | `Node?` | `null` | `Child` 的别名。 |
| `OnPositionsChanged` | `Action<IReadOnlyDictionary<string, StickerPlacement>>?` | `null` | 任意贴纸落定新位置时触发，传入完整位置字典。 |
| `OnReady` | `Action<StickerPeel>?` | `null` | 挂载后回传组件实例，便于调用 `Reset()` 或 `SetPositions(...)`。 |
| `PositionsChanged` | `Action<StickerPeelPositionsChangedEventArgs>?` | `null` | 贴纸落定新位置时触发，提供移动的贴纸 `Id` 与完整位置映射。 |
| `Children` | `NodeList?` | `null` | 绘制在贴纸层下方的多个衬底节点。 |
| `Class` | `string?` | `null` | 合并到根表面容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配特性字典。 |
| `CurrentPositions` | `IReadOnlyDictionary<string, StickerPlacement>` | `—` | 只读属性，返回当前所有活跃贴纸的归一化位置快照。 |

公开方法：`Reset()`、`SetPositions(IReadOnlyDictionary<string, StickerPlacement>? positions)`、`GetPhase(string id)`、`HasFold(string id)`、`GetFoldLength(string id)`。

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用悬停翘角、中垂线折痕、背衬纸与临界阻尼弹簧落位。 |
| `Reduced` | `1` | 减弱动效：跳过悬停翘角与折角几何，按下直接 1:1 跟随指针移动。 |
| `Off` | `2` | 关闭全部动效，位置变更立即到位。 |

### `StickerPeelItem`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 用于在 `Positions` 字典中匹配的稳定标识符。 |
| `Label` | `string` | `""` | 无障碍名称（省略 `Content` 时同时作为默认徽章主标题）。 |
| `Tagline` | `string` | `""` | 省略 `Content` 时渲染在默认徽章上的副标题。 |
| `Content` | `Node?` | `null` | 包裹在白色模切边内的自定义 AwAUI 节点。 |
| `Shape` | `StickerPeelShape` | `Rounded` | 模切轮廓形状（`Rounded`、`Pill` 或 `Circle`）。 |
| `InitialX` | `double` | `0.5` | 初始中心点横向比例位置（`0..1`）。 |
| `InitialY` | `double` | `0.5` | 初始中心点纵向比例位置（`0..1`）。 |
| `InitialAngle` | `double` | `0` | 初始静止旋转角度（度）。 |
| `Accent` | `Color?` | `null` | 省略 `Content` 时默认徽章的可选背景强调色。 |
| `X` | `double` | `0.5` | `InitialX` 属性的别名。 |
| `Y` | `double` | `0.5` | `InitialY` 属性的别名。 |
| `Rotate` | `double` | `0` | `InitialAngle` 属性的别名。 |

### `StickerPeelPositionsChangedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 本次移动并落定的贴纸 `Id`。 |
| `Positions` | `IReadOnlyDictionary<string, StickerPlacement>` | `—` | 画板上所有贴纸的最新归一化位置映射。 |

### `StickerPeelShape`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Rounded` | `0` | 带 `14px` 模切圆角的矩形，从最近角沿对角线揭起。 |
| `Badge` | `0` | 向后兼容的 `Rounded` 别名。 |
| `Pill` | `1` | 两端全圆角胶囊形状，从最近角沿对角线揭起。 |
| `Circle` | `2` | 圆形模切（直径取较短边），从离指针最近的圆周点揭起。 |

### `StickerPlacement`（结构）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `X` | `double` | `0` | 贴纸中心在画板宽度上的归一化坐标（`0..1`）。 |
| `Y` | `double` | `0` | 贴纸中心在画板高度上的归一化坐标（`0..1`）。 |
| `AngleDeg` | `double` | `0` | 贴纸静止时的旋转角度（度）。 |
| `Rotate` | `double` | `0` | `AngleDeg` 属性的别名。 |

## 相关组件

- [Dot grid](/arc/dot-grid)：随指针靠近产生柔和扰动的矩阵圆点画布。
- [Gravity well](/arc/gravity-well)：吸引并围绕指针排布视觉卡片的引力场表面。
- [Reorderable list](/arc/reorderable-list)：当条目顺序具有真实业务含义时的拖拽排序列表。
- [Ticket tear](/arc/ticket-tear)：沿齿孔撕开票根完成核销的拟物门票。
- [Page curl](/arc/page-curl)：支持抓角折叠并实时渲染背面的翻页预览书册。

## 源码

- `src/AwA.Arc.Special.Motion/Playful/StickerPeel.cs`
- NuGet 包：`AwAUI.Arc.Special`
