---
title: "Getting started"
summary: "Install AwA.Arc, register the Tailwind v4 theme sheet, and attach ArcTheme to your UIRoot."
---

<Demo name="Preview" />

## What you need

- **.NET 10 or .NET 11** SDK (AwA.Arc multi-targets `net10.0;net11.0`, plus `net10.0-netwasm` for WebAssembly hosts)
- An **AwAUI** application host (Desktop, WebAssembly, or headless test host)
- NuGet package `AwAUI.Arc` (or targeted satellite packages such as `AwAUI.Arc.Primitives`, `AwAUI.Arc.Tables`, `AwAUI.Arc.Charts`, `AwAUI.Arc.Pro`)

## Install the package

Add the umbrella package for core components, charts, tables, and theme tokens:

```bash
dotnet add package AwAUI.Arc
```

To keep trimmed or WebAssembly deployments small, install only the packages you use:

| Package | Contents |
| --- | --- |
| `AwAUI.Arc.Core` | OKLCH theme engine, design tokens, motion springs, `ArcIcons`, `ArcLocalization` |
| `AwAUI.Arc.Primitives` | Buttons, inputs, toggles, sliders, selects, pickers, overlays, navigation, progress, cards |
| `AwAUI.Arc.Tables` | `Table`, `TreeTable`, `ReorderableList`, `FilterToolbar`, `CodeBlock`, `JsonViewer`, `TreeView` |
| `AwAUI.Arc.Charts` | `Sparkline`, `BarChart`, `LineChart`, `DonutChart`, `Gauge`, `Heatmap`, `Treemap`, `Streamgraph` |
| `AwAUI.Arc.Pro` | `EmojiPicker`, `AvatarUpload`, `MegaMenuMorph`, `ShareAccess`, `PresenceStack`, `SplitBar` |
| `AwAUI.Arc.Blocks` | 159 pre-built UI blocks and full-page workspace screens |
| `AwAUI.Arc.Special` / `AwAUI.Arc.Special.Ai` | Tactile surfaces, glass chrome, loaders, and AI agent widgets |

## Register and attach ArcTheme

Call `ArcControls.Register()` and `ArcTheme.Register()` once during application startup, then attach `ArcTheme` to your `UIRoot` when your root component mounts:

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
                    new CardTitle { Children = [new Text("Arc Runtime Connected")] },
                    new CardDescription { Children = [new Text("Components update live when theme tokens change.")] },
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
                        Children = [new Text("Toggle appearance")],
                    },
                ],
            },
        ],
    };
}
```

### Declarative `.awaui` example

```xml
@using AwA.Arc

<Card Elevated="true">
    <CardHeader>
        <CardTitle>Arc Runtime Connected</CardTitle>
        <CardDescription>Every attached AwA.Arc component updates immediately when theme tokens change.</CardDescription>
    </CardHeader>
    <CardFooter>
        <Button Variant="ButtonVariant.Primary"
                OnClick="@(_ => ArcTheme.Apply(t => t.Dark(!_isDark)))">
            Toggle appearance
        </Button>
    </CardFooter>
</Card>
```

## Runtime theme configuration

Switch appearance, accent preset, density, corner radii, and motion level atomically with `ArcTheme.Apply`:

<Demo name="Fluent theme presets" />

```csharp
ArcTheme.Apply(t => t
    .Dark(true)
    .Accent(ArcAccentPreset.Violet)
    .Compact(false));
```

## Next steps

- [Design tokens](/arc/design-tokens): semantic OKLCH color ramps, shadows, radii, and density scales.
- [Motion & corners](/arc/motion-and-corners): physical springs, `ArcMotionLevel`, and `AwAUI.Arc.Themes.Corners`.
- [Pixel theme](/arc/pixel-theme): retro Sweetie-16 palette with crisp square corners and pixel fonts.
- [Localization](/arc/localization): embedded `en` / `zh-Hans` catalogs safe under `InvariantGlobalization=true`.
