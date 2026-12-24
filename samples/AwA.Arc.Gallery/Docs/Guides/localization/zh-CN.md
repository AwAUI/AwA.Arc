---
title: "本地化"
summary: "通过 ArcLocalization.AddArcLocalization 按包加载内嵌 en/zh-Hans JSON 词库，并安全支持 InvariantGlobalization。"
---

<Demo name="Preview" />

## 按包内嵌词库

每个支持多语言的 `AwA.Arc` 包都内嵌自己的 JSON 词库（`AwA.Arc.Localization.{culture}.json`），应用只会加载实际引用包的翻译资源。

当未挂载 `LocalizationProvider` 且未配置 `LocalizationManager.Default` 时，组件会直接使用内置英文默认文案，零额外分配开销。

## 注册词库

```csharp
using AwA.Arc;
using AwAUI.Localization;

// 方式 A：为 LocalizationProvider 创建专用管理器
var localization = ArcLocalization.CreateManager(
    culture: ArcLocalization.GetCulture("zh-Hans"),
    fallbackCulture: ArcLocalization.GetCulture("en"),
    typeof(AvatarUploadLabels).Assembly,
    typeof(MyApp).Assembly);

// 方式 B：向现有管理器附加包词库
localization.AddArcLocalization(typeof(AvatarUploadLabels).Assembly);
```

## 在 `InvariantGlobalization=true` 下安全切换语言

在启用了 `InvariantGlobalization=true` 的 NativeAOT 或 NetWasm 环境中，直接调用 `CultureInfo.GetCultureInfo("zh-Hans")` 会抛出 `CultureNotFoundException`。请始终通过 `SetArcCulture` 或 `ArcLocalization.GetCulture` 切换语言：

```csharp
localization.SetArcCulture("zh-Hans");
localization.SetArcCulture("zh-TW");   // 回退链：zh-TW -> zh-Hant -> zh -> en
localization.SetArcCulture("zh-CN");   // 回退链：zh-CN -> zh-Hans -> zh -> en
localization.SetArcCulture("en");
```

如需在缺少 ICU 数据时安全格式化日期、数字和货币，请使用 `ArcCulture.EnUs` / `ArcCulture.Get("en-US")`。

## Gallery 文档语言切换

点击顶部工具栏中的 **EN / 中文** 按钮即可实时切换文档语言。已翻译页面显示简体中文；尚未翻译的页面会自动回退至英文原文并展示提示横幅。
