---
title: "Glass card 磨砂玻璃卡片"
summary: "具备真实背景模糊、1px 方向性高光描边、指针光泽及可选 3D 透视倾斜的折射磨砂玻璃卡片容器。"
---

<Demo name="GlassCard" />

## 何时使用

`GlassCard` 是一块由磨砂玻璃质感打造的内容卡片，专为背景本身也是画面设计一部分的场景而生——例如摄影作品、渐变色彩、插画或交互地图之上。组件通过 AwAUI 合成器的背景模糊能力（`DrawBackdrop`）对卡片后方的画面进行实时模糊与中性着色，既保留背后色彩与轮廓层次，又确保前景文字锐利清晰。卡片四周环绕着左上最亮、右下渐隐的 1px 方向性边缘高光，同时柔和的径向光泽随指针在表面游走，配合 `MaxTilt` 还能在 3D 透视空间中向指针微微倾侧。

- **首屏大图上的信息摘要**：在风景摄影或城市地图上浮动展示天气预报、行程卡片或核心数据摘要。
- **插画与渐变页面上的浮动面板**：用于登录表单、套餐选择或重要公告浮层。
- **陈列区重点展品卡片**：为通行证、版本发布卡或主打产品赋予如同真实玻璃物件般的立体触感。

## 何时不用

- **纯色背景的常规页面**：背后没有色彩或纹理需要模糊时，请使用更轻快清晰的 [Card](/arc/card)。
- **大段正文或高密度表单**：半透明背景会降低小号文本对比度；请保持文案简短醒目，或改用不透明的 [Card](/arc/card)。
- **大面积网格卡片**：每张卡片都会触发合成器背景模糊；同一视口内建议仅在一到两张焦点卡片上使用玻璃材质。
- **带全息箔与翻面效果的收藏卡**：请改用 [Holo card](/arc/holo-card)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Surfaces 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<GlassCard Width="320" MaxTilt="6" BlurRadius="22">
  <Div Class="flex flex-col gap-2">
    <Text Class="text-lg font-semibold text-foreground">Evening swim</Text>
    <Text Class="text-sm text-foreground opacity-80">
      Low tide at 18:40. The north cove stays calm until dark.
    </Text>
  </Div>
</GlassCard>
```

### C# 示例

```csharp
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;

var card = new GlassCard
{
    Width = 320f,
    MaxTilt = 6.0,
    SheenIntensity = 1.0,
    BlurRadius = 22.0,
    Children =
    [
        new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                new Text("Evening swim") { Class = "text-lg font-semibold text-foreground" },
                new Text("Low tide at 18:40. Water at 19°C.") { Class = "text-sm text-foreground opacity-80" },
            ],
        },
    ],
};
```

### 结构与光学回退模式

- **磨砂玻璃模式（默认）**：通过 `DrawingContext.DrawBackdrop` 以 `BlurRadius`（默认 `22` px）模糊卡片后方内容，并叠加半透明着色、顶部光学釉面、指针光泽与 1px 方向性边缘光（`IsFrosted == true`）。
- **无背景模糊模式（`NoBackdrop = true`）**：关闭合成器背景模糊并提高半透明底色浓度，使卡片后方的色带、图形或文字清晰透出。
- **减弱透明模式（`ReduceTransparency = true`）**：渲染为带普通 1px 边框的不透明浮起表面，关闭背景模糊与指针光泽（`IsSolid == true`）。
- **默认占位内容**：当未传入 `Children`、`Child` 与 `Content` 时，`GlassCard` 会按 `340 px` 默认宽度展示 `Eyebrow`、`Title` 与 `Subtitle`。

### 指针光泽与外部倾斜信号

`MaxTilt`（默认 `0`，范围 `0..20°`）让卡片以 `TiltDepth`（默认 `1200` px）的透视景深向指针倾斜，同时在透视轮廓内保持真实背景模糊。设置 `Tilt`（各轴 `-1..1` 的 `Point` 向量）可在指针不在卡片上时，通过滑块、滚动位置或设备陀螺仪等外部信号驱动表面光线与倾斜姿态。

### 最佳实践

- 卡片内文字保持简短凝练：一个标题、一两行说明，以及一到两个操作按钮。
- 将玻璃卡片放在色块柔和、轮廓较大的背景上；细碎纹理或小字背景经过模糊后会显得杂乱。
- 同时在浅色（乳白玻璃）和深色（烟熏玻璃）主题下校验可读性，建议正文不低于 `14 px` 并使用中等以上字重。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **指针光泽跟随**：指针移入与移动时，径向光泽通过平滑弹簧跟踪光标位置（`220 ms` 淡入、`300 ms` 淡出）并照亮邻近的高光边缘。
- **3D 透视倾斜**：启用 `MaxTilt` 或更新 `Tilt` 时，倾斜角度通过 `0.45 s` 临界阻尼弹簧（`TiltSpring`）平滑变化，全程零 DOM 节点重建。
- **动效等级支持**：遵循 `ArcThemeManager.MotionLevel` — **Full** 启用光泽跟随与 3D 倾斜弹簧；**Reduced** 与 **Off** 模式下自动关闭空间倾斜与动态光泽。

## 无障碍与键盘

- `GlassCard` 本身是纯视觉容器而非可聚焦控件，置于其中的按钮、链接或输入框均按常规 `Tab` 顺序参与键盘焦点导航。
- 当卡片作为独立信息区块时，可通过 `Rest` 传入 `aria-label`；当用户偏好高对比度实色界面时，可开启 `ReduceTransparency = true`。

## API 参考

`GlassCard` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | 渲染在磨砂玻璃卡片内部的子节点列表。 |
| `Child` / `Content` | `Node?` | `null` | `Children` 为空时渲染的单个子节点（`Content` 为 `Child` 的别名）。 |
| `Eyebrow` | `string` | `"Optical Glass"` | 未提供自定义子节点时显示的默认眉题文案。 |
| `Title` | `string` | `"Frosted Glass Card"` | 未提供自定义子节点时显示的默认主标题。 |
| `Subtitle` | `string` | `"Specular edge light and pointer-driven surface sheen."` | 未提供自定义子节点时显示的默认副标题。 |
| `MaxTilt` | `double` | `0` | 指针悬停时朝向指针的最大 3D 倾角（`0..20°`；`0` 表示保持平面仅移动光泽）。 |
| `SheenIntensity` | `double` | `1` | 指针光泽与局部边缘高光的强度系数（`0..1`；`0` 表示关闭光泽）。 |
| `Tilt` | `Point` | `(0, 0)` | 指针不在卡片上时由外部信号驱动的光线与倾斜方向向量（各轴 `-1..1`）。 |
| `TiltDepth` | `double` | `1200` | 3D 透视倾斜的观察视距（像素；数值越大透视越平缓）。 |
| `BlurRadius` | `double` | `22` | 合成器背景模糊半径（像素）。 |
| `NoBackdrop` | `bool` | `false` | 为 `true` 时关闭背景模糊，改用较高不透明度的半透明回退底色。 |
| `ReduceTransparency` | `bool` | `false` | 为 `true` 时渲染带 1px 边框的不透明浮起表面，关闭模糊与光泽。 |
| `CornerRadius` | `double?` | `null` | 可选圆角半径覆盖（像素）；默认跟随 `RadiusPanel`。 |
| `Width` | `float?` | `null` | 可选固定宽度（像素）；使用默认回退内容时默认 `340 px`。 |
| `Height` | `float?` | `null` | 可选固定高度（像素）；省略时随内容自适应。 |
| `IsFrosted` | `bool` | `true` | 只读属性：当 `NoBackdrop` 与 `ReduceTransparency` 均为 `false` 时为 `true`。 |
| `IsSolid` | `bool` | `false` | 只读属性：当 `ReduceTransparency` 为 `true` 时为 `true`。 |
| `CurrentLean` | `Point` | `(0, 0)` | 只读属性：当前 3D 倾斜角度（度，`X` 对应绕 Y 轴，`Y` 对应绕 X 轴）。 |
| `Class` | `string?` | `null` | 合并到根元素的额外 CSS 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性字典。 |

## 相关组件

- [Card](/arc/card)：适用于常规纯色背景的轻量化内容卡片。
- [Holo card](/arc/holo-card)：支持 3D 倾斜、全息镭射膜与背面翻转的收藏卡组件。
- [Glass menu](/arc/glass-menu)：带弹簧滑动高亮胶囊的磨砂玻璃命令菜单。
- [Glass segmented](/arc/glass-segmented)：带拉伸液态玻璃滑块的分段控制器。
- [Glass tab bar](/arc/glass-tab-bar)：悬浮在滚动内容之上的磨砂玻璃底部导航栏。

## 源码

- `src/AwA.Arc.Special.Surfaces/Glass/GlassCard.cs`
- NuGet 包：`AwAUI.Arc.Special`
