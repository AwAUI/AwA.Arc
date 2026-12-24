---
title: "Localization"
summary: "Per-package embedded en/zh-Hans JSON catalogs via ArcLocalization.AddArcLocalization and InvariantGlobalization-safe culture fallback."
---

<Demo name="Preview" />

## Per-package embedded catalogs

Each localized `AwA.Arc` package embeds its own JSON catalogs (`AwA.Arc.Localization.{culture}.json`) so applications only ship translations for the packages they reference.

When no `LocalizationProvider` is mounted and `LocalizationManager.Default` is unconfigured, components use their built-in English defaults with zero extra allocations.

## Registering catalogs

```csharp
using AwA.Arc;
using AwAUI.Localization;

// Option A: build a dedicated manager for your LocalizationProvider
var localization = ArcLocalization.CreateManager(
    culture: ArcLocalization.GetCulture("zh-Hans"),
    fallbackCulture: ArcLocalization.GetCulture("en"),
    typeof(AvatarUploadLabels).Assembly,
    typeof(MyApp).Assembly);

// Option B: attach package catalogs to an existing manager
localization.AddArcLocalization(typeof(AvatarUploadLabels).Assembly);
```

## Switching cultures safely under `InvariantGlobalization=true`

Under NativeAOT or NetWasm builds where `InvariantGlobalization=true`, calling `CultureInfo.GetCultureInfo("zh-Hans")` throws `CultureNotFoundException`. Always switch cultures via `SetArcCulture` or `ArcLocalization.GetCulture`:

```csharp
localization.SetArcCulture("zh-Hans");
localization.SetArcCulture("zh-TW");   // falls back: zh-TW -> zh-Hant -> zh -> en
localization.SetArcCulture("zh-CN");   // falls back: zh-CN -> zh-Hans -> zh -> en
localization.SetArcCulture("en");
```

For formatting dates, numbers, and currencies without ICU data, use `ArcCulture.EnUs` / `ArcCulture.Get("en-US")`, which safely falls back to `CultureInfo.InvariantCulture`.

## Gallery documentation language switcher

Click the **EN / 中文** toggle in the gallery top bar to switch documentation language live. Translated pages render in Simplified Chinese; pages without a Chinese translation yet gracefully display the English original with a clear notice banner.
