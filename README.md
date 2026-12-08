# AwA.Arc

**Arc（[uiarc.dev](https://uiarc.dev)）视觉语言与弹簧动效体系的 AwAUI 原生实现**，参考 [AtomUI.Arc (TKCode.Arc)](https://github.com/AIDotNet/TKCode.Arc) 的架构与设计，基于 **AwAUI + Tailwind v4 + CVA** 构建。

## 特性亮点

- **最大化复用 AtomUI.Arc 核心设计**：
  - 完整移植 OKLCH / OKLab 色域映射（`Oklch`、`ArcColor`、`ArcPaletteGenerator`、`ArcPalette`），内置 Arc 8 套调色预设（Neutral / Violet / Blue / Green / Amber / Orange / Coral / Rose）及任意自定义种子色动态推导。
  - 完整移植物理弹簧引擎（`SpringSpec`、`SpringSolver`、`ArcMotionPresets`、`MotionValue`），支持 CSS Easing 2 `linear(...)` 烘焙与 `UIClock` 保速弹簧驱动，提供 `Full / Reduced / Off` 三级全局动效策略。
  - 完整复用手势物理与文本/数字基元（`RubberBand`、`MomentumProjector`、`ArcFormatting`、`WordDiff`、`WordPacer`、`ArcCornerStyle`），并内置 220+ 枚 Lucide SVG 图标（`ArcIcons`）。
- **Tailwind v4 + CVA 声明式体系**：
  - `Styles/arc.css` 通过 `@theme inline` 将全部 `--arc-*` 设计 Token 映射为原生 Tailwind 语义工具类（`bg-surface`、`bg-surface-muted`、`text-foreground`、`border-border`、`bg-control-on`、`rounded-control`、`shadow-floating` 等）。
  - 运行时通过 `ArcTheme.Apply(t => ...)` 动态切换 Light / Dark、8 套 Accent 预设或自定义 OKLCH 颜色、Comfortable / Compact 密度、Corners 圆角预设（Default / Half / Square）与 Motion 档位。
- **覆盖全部 22 个 Arc 侧边栏大类 + Forms（65+ 组件）**，支持 NativeAOT 与裁剪。

## 解决方案结构

| 项目 | 说明 |
|---|---|
| `src/AwA.Arc.Core` | OKLCH 调色与 8 色预设、设计 Token 与运行时主题管理（`ArcTheme` / `ArcThemeManager`）、物理弹簧引擎（`Springs` / `MotionValue`）、手势物理（`RubberBand` / `MomentumProjector`）、格式化与文本基元（`ArcFormatting` / `WordDiff` / `WordPacer`）、220+ `ArcIcons` SVG 图标 |
| `src/AwA.Arc.Themes.Corners` | 全局圆角主题包（`ArcCornerStyle.Default` / `Half` / `Square` / `Scale(factor)`） |
| `src/AwA.Arc` | 主组件库（扁平命名空间 `AwA.Arc`，无前缀类名，基于 `AwAUI.Tailwind` + `Cva` + `AwAUI.Controls`） |
| `samples/AwA.Arc.Gallery` | 交互式组件画廊（含顶部实时主题/强调色/密度/圆角/动效切换栏，覆盖全部分类） |
| `samples/AwA.Arc.Gallery.Desktop` | 桌面宿主（macOS / Windows / Linux，支持 `--software`、`--dark`、`--devtools` 与 F12 调试） |
| `tests/AwA.Arc.Core.Tests` | 核心算法单元测试（OKLCH、调色预设、弹簧求解、圆角、手势物理、格式化、WordDiff/WordPacer、图标解析） |
| `tests/AwA.Arc.Tests` | 无头 UI 端到端组件测试与 `SoftwareRenderBackend` 像素渲染验证 |

## 组件清单（22 大类 + Forms）

- **Buttons**：`Button`、`CopyButton`、`ActionButton`、`ButtonGroup`、`SplitButton`、`IconMorph`、`ThemeSwitcher`
- **Gestures**：`HoldToConfirm`、`Reactions`
- **Menus**：`DropdownMenu`、`ContextMenu`、`UserMenu`
- **TextFields**：`Input`、`Textarea`、`PasswordField`、`PasswordStrength`、`SearchField`、`InlineEdit`
- **SpecialInputs**：`NumberField`、`TagInput`、`ShortcutRecorder`、`Kbd`
- **Selects**：`Select`、`Combobox`、`ChipGroup`
- **Toggles**：`Switch`、`Checkbox`、`RadioGroup`、`RadioCards`、`SegmentedControl`、`BillingToggle`、`Rating`
- **Sliders**：`Slider`、`ElasticSlider`
- **Pickers**：`Calendar`、`DatePicker`、`ColorPicker`
- **Editors**：`FileDropzone`、`SignaturePad`
- **Navigation**：`Tabs`、`Breadcrumb`、`Pagination`
- **Expand**：`Accordion`、`ExpandableCard`、`ExpandableText`、`ScrollArea`、`ResizablePanels`
- **Overlays**：`Dialog`、`Drawer`、`BottomSheet`、`Popover`、`HoverCard`、`Tooltip`
- **Messages**：`Alert`、`ToastStore` / `ToastStack`、`AnnouncementBar`
- **Progress**：`Progress`、`Skeleton`、`Stepper`、`Countdown`、`UsageMeter`
- **Avatars**：`Avatar`、`AvatarGroup`、`Badge`
- **Cards**：`Card`（Header / Title / Description / Content / Footer）、`MetricCard`、`EmptyState`
- **Charts**：`AnimatedCounter`、`Sparkline`、`BarChart`、`LineChart`、`DonutChart`、`Gauge`
- **Tables**：`Table`、`CodeBlock`、`JsonViewer`、`TreeView`
- **Activity**：`Timeline`、`CommentThread`
- **Media**：`Carousel`、`ImageCompare`
- **TextEffects**：`TextShimmer`、`TextReveal`、`TextMorph`
- **Forms**：`Form`、`FormItem`

## 构建、测试与运行

需要 .NET 11 SDK（见 `global.json`），默认通过 `../AwAUI` 引用本地 AwAUI 仓库（可通过 `-p:AwAUIRoot=/path/to/AwAUI/` 覆盖）：

```sh
# 构建完整解决方案
dotnet build AwA.Arc.slnx

# 运行全部单元测试与无头 UI 测试
dotnet test AwA.Arc.slnx

# 运行交互式桌面画廊
dotnet run --project samples/AwA.Arc.Gallery.Desktop
dotnet run --project samples/AwA.Arc.Gallery.Desktop -- --dark --devtools
```

## 快速上手

```csharp
using AwA.Arc;
using AwA.Arc.Themes.Corners;
using AwAUI.UI;

// 1. 注册 Arc Tailwind 样式表（在应用 Initialize 中调用）
ArcTheme.Register();

// 2. 挂载后绑定 UIRoot 并实时切换主题
ArcTheme.Attach(root);
ArcTheme.Apply(t => t
    .Dark()
    .Accent(ArcAccentPreset.Violet)
    .Compact()
    .HalfCorners()
    .Motion(ArcMotionLevel.Full));
```

## 许可证

MIT License，第三方声明见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
