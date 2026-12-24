---
title: "快速开始"
summary: "安装 AwA.Arc，注册 Tailwind v4 主题样式表，并将 ArcTheme 附加到 UIRoot。"
---

<Demo name="Preview" />

## 环境要求

- **.NET 10 或 .NET 11** SDK（AwA.Arc 同时面向 `net10.0;net11.0`，并支持 `net10.0-netwasm` WebAssembly 宿主）
- **AwAUI** 应用宿主（Desktop、WebAssembly 或无头测试宿主）
- NuGet 包 `AwAUI.Arc`（或按需引用 `AwAUI.Arc.Primitives`、`AwAUI.Arc.Tables`、`AwAUI.Arc.Charts`、`AwAUI.Arc.Pro` 等独立包）

## 安装 NuGet 包

安装汇总包即可获得核心组件、图表、表格和主题 Token：

```bash
dotnet add package AwAUI.Arc
```

若需要精简裁剪或减小 WebAssembly 包体积，可只安装所需子包：

| NuGet 包 | 包含内容 |
| --- | --- |
| `AwAUI.Arc.Core` | OKLCH 主题引擎、设计 Token、弹簧动效、`ArcIcons`、`ArcLocalization` |
| `AwAUI.Arc.Primitives` | 按钮、输入、开关、滑块、选择、日期选择器、弹层、导航、进度、卡片 |
| `AwAUI.Arc.Tables` | `Table`、`TreeTable`、`ReorderableList`、`FilterToolbar`、`CodeBlock`、`JsonViewer`、`TreeView` |
| `AwAUI.Arc.Charts` | `Sparkline`、`BarChart`、`LineChart`、`DonutChart`、`Gauge`、`Heatmap`、`Treemap`、`Streamgraph` |
| `AwAUI.Arc.Pro` | `EmojiPicker`、`AvatarUpload`、`MegaMenuMorph`、`ShareAccess`、`PresenceStack`、`SplitBar` |
| `AwAUI.Arc.Blocks` | 159 个预制业务区块与完整页面模板 |
| `AwAUI.Arc.Special` / `AwAUI.Arc.Special.Ai` | 质感交互组件、玻璃态导航、加载动效与 AI 智能体组件 |

## 注册并附加 ArcTheme

在应用启动时调用一次 `ArcControls.Register()` 和 `ArcTheme.Register()`，并在根组件挂载时将 `ArcTheme` 附加到 `UIRoot`：

```csharp
using AwA.Arc;
using AwAUI.UI;

public sealed class MyApp : Application
{
    public override void Initialize()
    {
        ArcControls.Register();
        ArcTheme.Register();
    }
}

public sealed partial class MainView : Component
{
    protected override void OnMount()
    {
        if (Root is { } root)
        {
            ArcTheme.Attach(root);
        }
    }

    protected override Node Build() => new Card
    {
        Elevated = true,
        Children =
        [
            new CardHeader
            {
                Children =
                [
                    new CardTitle { Children = [new Text("Arc 运行时已连接")] },
                    new CardDescription { Children = [new Text("主题 Token 变更后，所有组件会立即同步刷新。")] },
                ],
            },
            new CardFooter
            {
                Children =
                [
                    new Button
                    {
                        Variant = ButtonVariant.Primary,
                        OnClick = _ => ArcTheme.Apply(t => t.Dark(ArcThemeManager.Peek().Appearance != ArcAppearance.Dark)),
                        Children = [new Text("切换明暗模式")],
                    },
                ],
            },
        ],
    };
}
```

### 声明式 `.awaui` 示例

```xml
@using AwA.Arc

<Card Elevated="true">
    <CardHeader>
        <CardTitle>Arc 运行时已连接</CardTitle>
        <CardDescription>主题 Token 变更后，所有已挂载的 AwA.Arc 组件都会即时响应。</CardDescription>
    </CardHeader>
    <CardFooter>
        <Button Variant="ButtonVariant.Primary"
                OnClick="@(_ => ArcTheme.Apply(t => t.Dark(!_isDark)))">
            切换明暗模式
        </Button>
    </CardFooter>
</Card>
```

## 运行时主题切换

使用 `ArcTheme.Apply` 在一次批处理中同时更新明暗外观、强调色、紧凑密度、圆角与动效等级：

<Demo name="Fluent theme presets" />

```csharp
ArcTheme.Apply(t => t
    .Dark(true)
    .Accent(ArcAccentPreset.Violet)
    .Compact(false));
```

## 下一步

- [设计 Token](/arc/design-tokens)：语义化 OKLCH 色阶、阴影、圆角与密度尺寸。
- [动效与圆角](/arc/motion-and-corners)：物理阻尼弹簧、`ArcMotionLevel` 与 `AwAUI.Arc.Themes.Corners`。
- [像素主题](/arc/pixel-theme)：Sweetie-16 复古像素色板、直角边框与像素字体。
- [本地化](/arc/localization)：兼容 `InvariantGlobalization=true` 的内嵌 `en` / `zh-Hans` 资源体系。
