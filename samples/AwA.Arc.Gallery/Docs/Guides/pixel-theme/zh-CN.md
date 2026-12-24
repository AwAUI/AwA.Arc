---
title: "像素主题"
summary: "Sweetie-16 复古明暗像素色板、直角边框、零模糊硬阴影与 AwA.Arc.Themes.Pixel 像素渲染。"
---

<Demo name="Preview" />

## 安装

```bash
dotnet add package AwAUI.Arc.Themes.Pixel
dotnet add package AwAUI.Arc.Fonts.Pixel
```

## 启用像素主题

注册内嵌像素字体（`Silkscreen` 与 `VT323`，OFL 协议），并协同开启 Sweetie-16 色板与 `ArcPixelRendering.Apply`：

```csharp
using AwA.Arc;
using AwA.Arc.Fonts;
using AwA.Arc.Themes.Pixel;

// 在 OnMount() 中调用：
root.UseArcPixelFonts();
ArcTheme.Apply(t => t.Pixel().UseArcPixelFonts(root.TextEngine?.Fonts));
ArcPixelRendering.Apply(root, enabled: true);

// 恢复标准 Arc 外观：
ArcTheme.Apply(t => t.ClearPixel().UseArcFonts(root.TextEngine?.Fonts));
ArcPixelRendering.Apply(root, enabled: false);
```

## 像素模式下的变化

- **色板**：以 Sweetie-16 校准的明暗双套像素色板替代柔和中性灰阶。
- **圆角**：所有控件圆角锁定为 `0px` 直角。
- **阴影**：柔化投影切换为零模糊的硬边偏移阴影。
- **字体**：正文与标题自动切换至 Silkscreen / VT323 像素字体栈。
