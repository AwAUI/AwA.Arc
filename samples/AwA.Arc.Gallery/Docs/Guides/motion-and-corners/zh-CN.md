---
title: "动效与圆角"
summary: "物理阻尼谐振弹簧、CSS linear() 曲线、Full/Reduced/Off 动效等级与 AwA.Arc.Themes.Corners。"
---

<Demo name="Preview" />

## 动效系统

`AwA.Arc` 采用物理阻尼谐振弹簧（`ArcSpring`）与 CSS `linear()` 缓动曲线（`--ease-arc-snappy`、`--ease-arc-smooth`、`--ease-arc-morph`、`--ease-arc-settle`）。所有动画都会响应 `ArcThemeManager.MotionLevel`：

| 等级 | 行为 |
| --- | --- |
| `ArcMotionLevel.Full` | 默认。完整播放弹簧物理、按压缩放、模糊文字切换与滑动指示条。 |
| `ArcMotionLevel.Reduced` | 移除位移动画、缩放与回弹，仅保留短暂的透明度淡入淡出和呼吸提示。 |
| `ArcMotionLevel.Off` | 立即切换最终状态，无过渡时长。 |

```csharp
ArcTheme.Apply(t => t.Motion(ArcMotionLevel.Reduced));
```

## 圆角风格

安装 `AwAUI.Arc.Themes.Corners` 即可一键切换全局圆角比例（默认圆角、半圆角或方角）：

```bash
dotnet add package AwAUI.Arc.Themes.Corners
```

```csharp
using AwA.Arc.Themes.Corners;

ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Half));
ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Square));
ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Default));
```

所有组件圆角均按比例派生自 `--arc-radius-control` 与 `--arc-radius-panel`，因此对话框、弹层、输入框、徽章和按钮在任何圆角设置下都保持协调嵌套。
