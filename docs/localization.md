# Localization (`ArcLocalization`)

`AwA.Arc` integrates with `AwAUI.Localization` through `AwA.Arc.ArcLocalization` (in `AwAUI.Arc.Core`).
Each Arc package ships its own embedded `en` and `zh-Hans` JSON catalogs so applications only load translations for the packages they actually reference.

## 1. Per-Package Embedded Catalogs

`Directory.Build.targets` automatically embeds every JSON file under `<Package>/Localization/*.json` as:

```text
AwA.Arc.Localization.{culture}.json
```

Currently bundled catalogs (`en.json` and `zh-Hans.json`):

- `AwA.Arc.Pro` (`arc.AvatarUpload.*`)
- `AwA.Arc.Special.Motion` (`arc.MorphLoader.*`)
- `AwA.Arc.Special.Surfaces` (`arc.WalletStack.*`)

When a package has no `LocalizationProvider` and `LocalizationManager.Default` has not been configured, components keep their built-in English defaults without extra allocations or startup cost.

## 2. Registering Package Catalogs

Register only the Arc assemblies your host uses. `AddArcLocalization` is idempotent per `(manager, assembly)` pair and skips assemblies without embedded `AwA.Arc.Localization.*` resources.

```csharp
using AwA.Arc;
using AwAUI.Localization;

// Option A: configure an explicit manager for a LocalizationProvider
var localization = ArcLocalization.CreateManager(
    culture: ArcLocalization.GetCulture("zh-Hans"),
    fallbackCulture: ArcLocalization.GetCulture("en"),
    typeof(AvatarUploadLabels).Assembly,
    typeof(MyApp).Assembly);

// Option B: attach package catalogs to an existing manager (or LocalizationManager.Default)
localization.AddArcLocalization(
    typeof(AvatarUploadLabels).Assembly);
```

Inside a component's `Build()`, read localized labels with `ArcLocalization.GetLabels<T>(...)` (cached per manager, culture name, and catalog version — and reactive when culture changes) or `ArcLocalization.Text(...)` / `ArcLocalization.Plural(...)`.

## 3. Switching Cultures & `InvariantGlobalization=true`

Under `InvariantGlobalization=true` (such as NetWasm or trimmed NativeAOT containers without ICU data), `CultureInfo.GetCultureInfo("zh-Hans")` throws `CultureNotFoundException`.

Always switch cultures via `ArcLocalization.GetCulture(...)` or the `SetArcCulture(...)` extension method:

```csharp
localization.SetArcCulture("zh-Hans");
localization.SetArcCulture("zh-TW");   // falls back: zh-TW -> zh-Hant -> zh -> en
localization.SetArcCulture("zh-CN");   // falls back: zh-CN -> zh-Hans -> zh -> en
localization.SetArcCulture("ja-JP");   // falls back: ja-JP -> ja -> en
localization.SetArcCulture("en");
```

`ArcLocalization` creates lightweight `NamedCulture` instances with an explicit parent chain and registers an internal `InvariantFallbackSource` bridge so parent-culture fallback and host overrides keep working without ICU data.

For formatting dates, numbers, and currencies safely under `InvariantGlobalization=true`, use `ArcCulture.Get("en-US")` (or `ArcCulture.EnUs`), which falls back to `CultureInfo.InvariantCulture` instead of throwing.

## 4. Extending or Overriding Strings

Because `LocalizationManager` resolves sources in priority order, register your application's JSON or dictionary source after (or with higher precedence than) `AddArcLocalization(...)` to add additional locales (e.g. `ja`, `fr`) or override individual `arc.*` keys.
