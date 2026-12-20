using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using AwA.Arc.Pro;
using AwA.Arc.Special;
using AwAUI.Localization;
using AwAUI.UI;

namespace AwA.Arc.Tests.Localization;

[Collection("ArcTheme")]
public sealed partial class ArcLocalizationTests
{
    [Fact]
    public void Built_in_catalogs_resolve_english_and_simplified_chinese()
    {
        using var manager = CreateTestManager("en");
        Assert.Equal("All cards", manager.T("arc.WalletStack.AllCards"));

        manager.SetCulture(ArcLocalization.GetCulture("zh-Hans"));
        Assert.Equal("全部卡片", manager.T("arc.WalletStack.AllCards"));
        Assert.Equal("第 ", manager.T("arc.WalletStack.CountBefore"));
    }

    [Fact]
    public void Custom_source_added_after_arc_catalog_overrides_translations()
    {
        using var manager = CreateTestManager("zh-Hans");
        var custom = new DictionaryLocalizationSource();
        manager.AddSource(custom);
        custom.Add("zh-Hans", "arc.WalletStack.AllCards", "所有卡片");

        Assert.Equal("所有卡片", manager.T("arc.WalletStack.AllCards"));
    }

    [Fact]
    public void Missing_catalog_falls_back_to_english_defaults()
    {
        using var manager = new LocalizationManager(ArcLocalization.GetCulture("zh-Hans"));
        Assert.Equal("Fallback value", ArcLocalization.Text(manager, "arc.Missing.Key", "Fallback value"));
    }

    [Fact]
    public void WalletStack_labels_from_manager_use_catalog_and_culture_arguments()
    {
        using var manager = CreateTestManager("zh-Hans");
        var labels = WalletStackLabels.FromLocalization(manager);
        var card = new WalletStackCard(
            "card-1", "AwA", "Cash", "4242", "Ada Lovelace", "12/29",
            WalletStackMaterial.Metal, 1250.50m, "Balance", []);

        Assert.Equal("全部卡片", labels.AllCards);
        Assert.Equal("有效期至", labels.ValidThru);
        Assert.Equal("第 ", labels.CountBefore(3));
        Assert.Equal(" 张，共 4 张", labels.CountAfter(4));
        Assert.Equal("AwA Cash 已打开", labels.OpenAnnouncement(card));
        Assert.Contains("尾号 4242", labels.CardName(card, 1, 4, "1,250.50"));
        Assert.Equal("AwA 的活动记录", labels.ActivityName(card));
        Assert.Equal("AwA 的近期交易", labels.TransactionsName(card));
    }

    [Fact]
    public void AvatarUpload_labels_from_manager_use_catalog_templates()
    {
        using var manager = CreateTestManager("zh-Hans");
        var labels = AvatarUploadLabels.FromLocalization(manager);

        Assert.Equal("上传照片", labels.Upload);
        Assert.Equal("应用照片", labels.Save);
        Assert.Equal("正在上传 42%", labels.Uploading(42));
        Assert.Equal("avatar.png 不是 PNG、JPG、WebP 或 GIF 图片", labels.WrongType("avatar.png"));
        Assert.Equal("photo.png 不是 application/pdf 图片", labels.WrongTypeOf("photo.png", "application/pdf"));
        Assert.Equal("big.png 超过了 10 MB", labels.TooLarge("big.png", "10 MB"));
        Assert.Equal("无法读取 broken.png", labels.Unreadable("broken.png"));
        Assert.Equal("拖动以调整位置", labels.DragHint);
    }
    [Fact]
    public void Component_localization_rebuilds_when_culture_changes()
    {
        using var manager = CreateTestManager("en");
        using var host = new ArcTestHost();
        host.Mount(new LocalizationProvider
        {
            Manager = manager,
            Child = new ProbeComponent("arc.WalletStack.AllCards", "All cards"),
        });

        Assert.Equal("All cards", host.FindById("probe")!.TextContent);

        manager.SetCulture(ArcLocalization.GetCulture("zh-Hans"));
        host.Frame();

        Assert.Equal("全部卡片", host.FindById("probe")!.TextContent);
    }

    [Fact]
    public void Provider_direction_follows_rtl_culture()
    {
        using var manager = CreateTestManager("en");
        var arabic = ArcLocalization.GetCulture("ar");
        if (!arabic.TextInfo.IsRightToLeft) return;
        var rtl = new DictionaryLocalizationSource();
        rtl.Add("ar", "arc.WalletStack.AllCards", "كل البطاقات");
        manager.AddSource(rtl);
        using var host = new ArcTestHost();
        host.Mount(new LocalizationProvider
        {
            Manager = manager,
            ApplyDirection = true,
            Child = new ProbeComponent("arc.WalletStack.AllCards", "All cards"),
        });

        var hostElement = host.FindAll(e => e.GetAttribute("dir") is not null).Single();
        Assert.Equal("ltr", hostElement.GetAttribute("dir"));
        Assert.Equal("en", hostElement.GetAttribute("lang"));

        manager.SetCulture(arabic);
        host.Frame();

        hostElement = host.FindAll(e => e.GetAttribute("dir") is not null).Single();
        Assert.Equal("rtl", hostElement.GetAttribute("dir"));
        Assert.Equal("ar", hostElement.GetAttribute("lang"));
        Assert.Equal("كل البطاقات", host.FindById("probe")!.TextContent);
    }

    [Fact]
    public void Built_in_catalogs_have_identical_keys_and_cover_source_references()
    {
        string root = FindRepoRoot();
        var en = new Dictionary<string, string>(StringComparer.Ordinal);
        var zh = new Dictionary<string, string>(StringComparer.Ordinal);
        string srcDir = Path.Combine(root, "src");
        int catalogFiles = 0;
        foreach (string dir in Directory.EnumerateDirectories(srcDir))
        {
            string locDir = Path.Combine(dir, "Localization");
            if (!Directory.Exists(locDir) || !Directory.EnumerateFiles(locDir, "*.json").Any()) continue;
            Assert.True(File.Exists(Path.Combine(locDir, "en.json")), $"Missing en.json in {locDir}");
            Assert.True(File.Exists(Path.Combine(locDir, "zh-Hans.json")), $"Missing zh-Hans.json in {locDir}");
            Merge(Path.Combine(locDir, "en.json"), en);
            Merge(Path.Combine(locDir, "zh-Hans.json"), zh);
            catalogFiles += 2;
        }
        Assert.True(catalogFiles > 0, "No per-package localization catalogs found.");

        Assert.Equal(en.Keys.OrderBy(k => k, StringComparer.Ordinal), zh.Keys.OrderBy(k => k, StringComparer.Ordinal));
        Assert.All(zh, pair => Assert.False(string.IsNullOrWhiteSpace(pair.Value), $"Empty zh-Hans value for {pair.Key}"));
        var placeholderPattern = new Regex(@"\{([A-Za-z0-9_]+)", RegexOptions.Compiled);
        foreach (var pair in en)
        {
            var enParams = placeholderPattern.Matches(pair.Value).Select(m => m.Groups[1].Value).OrderBy(s => s, StringComparer.Ordinal);
            var zhParams = placeholderPattern.Matches(zh[pair.Key]).Select(m => m.Groups[1].Value).OrderBy(s => s, StringComparer.Ordinal);
            Assert.Equal(enParams, zhParams);
        }

        static void Merge(string file, Dictionary<string, string> target)
        {
            foreach (var kv in Flatten(File.ReadAllText(file)))
            {
                Assert.False(target.ContainsKey(kv.Key), $"Duplicate catalog key {kv.Key}");
                target[kv.Key] = kv.Value;
            }
        }

        var used = new HashSet<string>(StringComparer.Ordinal);
        var keyPattern = new Regex("\"(arc\\.[A-Za-z0-9_.]+)\"", RegexOptions.Compiled);
        foreach (string file in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            string text = File.ReadAllText(file);
            foreach (Match m in keyPattern.Matches(text))
            {
                used.Add(m.Groups[1].Value);
            }
        }

        var missingEn = used.Where(k => !en.ContainsKey(k)).OrderBy(k => k).ToArray();
        var missingZh = used.Where(k => !zh.ContainsKey(k)).OrderBy(k => k).ToArray();
        Assert.Empty(missingEn);
        Assert.Empty(missingZh);
    }


    [Fact]
    public void Culture_helpers_preserve_custom_languages_and_script_parents()
    {
        using var manager = ArcLocalization.CreateManager(
            ArcLocalization.GetCulture("zh-Hans"),
            ArcLocalization.GetCulture("en"));
        manager.AddArcLocalization(typeof(WalletStackLabels).Assembly);
        var translated = new DictionaryLocalizationSource();
        translated.Add("ja", "arc.WalletStack.AllCards", "すべてのカード");
        translated.Add("fr", "arc.WalletStack.AllCards", "Toutes les cartes");
        translated.Add("zh-Hant", "arc.WalletStack.AllCards", "所有卡片");
        manager.AddSource(translated);

        manager.SetArcCulture("ja-JP");
        Assert.Equal("ja-JP", manager.Culture.Name);
        Assert.Equal("すべてのカード", WalletStackLabels.FromLocalization(manager).AllCards);

        manager.SetArcCulture("fr");
        Assert.Equal("fr", manager.Culture.Name);
        Assert.Equal("Toutes les cartes", WalletStackLabels.FromLocalization(manager).AllCards);

        manager.SetArcCulture("zh-TW");
        Assert.Equal("zh-TW", manager.Culture.Name);
        Assert.Equal("所有卡片", WalletStackLabels.FromLocalization(manager).AllCards);

        manager.SetArcCulture("zh-CN");
        Assert.Equal("zh-CN", manager.Culture.Name);
        Assert.Equal("全部卡片", WalletStackLabels.FromLocalization(manager).AllCards);
    }

    [Fact]
    public void Catalogs_register_per_package_and_public_factories_do_not_alias_cache()
    {
        using var manager = ArcLocalization.CreateManager(ArcLocalization.GetCulture("en"));
        Assert.Empty(manager.Sources);

        manager.AddArcLocalization(typeof(WalletStackLabels).Assembly);
        Assert.Contains(manager.Sources, s => s.Name is not null && s.Name.Contains("AwA.Arc.Special.Surfaces", StringComparison.Ordinal));
        Assert.DoesNotContain(manager.Sources, s => s.Name is not null && s.Name.Contains("AwA.Arc.Pro", StringComparison.Ordinal));

        var first = WalletStackLabels.FromLocalization(manager);
        var second = WalletStackLabels.FromLocalization(manager);
        Assert.NotSame(first, second);
        first.AllCards = "Mutated";
        Assert.Equal("All cards", second.AllCards);

        manager.SetArcCulture("zh-Hans");
        Assert.Equal("全部卡片", WalletStackLabels.FromLocalization(manager).AllCards);
        manager.SetArcCulture("en");

        var avatarA = AvatarUploadLabels.FromLocalization(manager);
        var avatarB = AvatarUploadLabels.FromLocalization(manager);
        Assert.Same(avatarA, avatarB);

        manager.AddArcLocalization(typeof(AvatarUploadLabels).Assembly);
        Assert.Contains(manager.Sources, s => s.Name is not null && s.Name.Contains("AwA.Arc.Pro", StringComparison.Ordinal));
        Assert.Contains(manager.Sources, s => s.Name is not null && s.Name.Contains("AwA.Arc.Special.Surfaces", StringComparison.Ordinal));
    }

    [Fact]
    public void Real_components_update_on_runtime_culture_switch_and_labels_contract_is_non_breaking()
    {
        using var manager = CreateTestManager("en");
        using var host = new ArcTestHost();
        var avatar = new AvatarUpload { DefaultHasPhoto = false };
        var loader = new MorphLoader { Status = MorphLoaderStatus.Success, ShowLabel = true };
        var wallet = new WalletStack();
        host.Mount(new LocalizationProvider
        {
            Manager = manager,
            Child = new Div { Children = [avatar, loader, wallet] },
        });

        Assert.Null(avatar.Labels);
        Assert.Null(loader.Labels);
        Assert.Null(wallet.Labels);
        Assert.Contains(host.FindAll(e => e.Tag == "button"), e => e.TextContent.Contains("Upload photo", StringComparison.Ordinal));
        Assert.Contains(host.FindAll(e => e.TextContent == "Done"), _ => true);
        Assert.Contains(host.FindAll(e => e.TextContent == "All cards"), _ => true);
        Assert.Contains(" of ", host.FindBySlot("arc-wallet-stack-count")!.GetAttribute("data-text"));
        wallet.Open(0);
        host.Frame();
        Assert.Contains("activity", host.FindBySlot("arc-wallet-stack-detail")!.GetAttribute("aria-label"));

        manager.SetArcCulture("zh-Hans");
        host.Frame();
        Assert.True(avatar.BuildCount > 1, $"avatar builds={avatar.BuildCount}, diags={string.Join(" | ", host.Diagnostics)}");
        Assert.Null(avatar.Labels);
        Assert.Null(wallet.Labels);
        Assert.Contains(host.FindAll(e => e.Tag == "button"), e => e.TextContent.Contains("上传照片", StringComparison.Ordinal));
        Assert.Contains(host.FindAll(e => e.TextContent == "完成"), _ => true);
        Assert.Contains(host.FindAll(e => e.TextContent == "全部卡片"), _ => true);
        Assert.Contains("共", host.FindBySlot("arc-wallet-stack-count")!.GetAttribute("data-text"));
        Assert.Contains("活动记录", host.FindBySlot("arc-wallet-stack-detail")!.GetAttribute("aria-label"));

        var customAvatar = new AvatarUploadLabels { Upload = "Custom upload" };
        avatar.Labels = customAvatar;
        Assert.Same(customAvatar, avatar.Labels);
        avatar.Labels = null;
        Assert.Null(avatar.Labels);

        var customLoader = new MorphLoaderLabels { Success = "Custom done" };
        loader.Labels = customLoader;
        Assert.Same(customLoader, loader.Labels);
        loader.Labels = null;
        Assert.Null(loader.Labels);

        var customWallet = new WalletStackLabels { AllCards = "My cards" };
        wallet.Labels = customWallet;
        Assert.Same(customWallet, wallet.Labels);
        wallet.Labels = null;
        Assert.Null(wallet.Labels);
    }

    [Fact]
    public void Invariant_fallback_tracks_dynamic_source_updates()
    {
        using var manager = ArcLocalization.CreateManager(
            ArcLocalization.GetCulture("zh-Hans"),
            ArcLocalization.GetCulture("en"));
        manager.AddArcLocalization(typeof(WalletStackLabels).Assembly);
        var custom = new DictionaryLocalizationSource();
        manager.AddSource(custom);

        custom.Add("zh-Hant", "arc.WalletStack.AllCards", "繁體卡片");
        manager.SetArcCulture("zh-TW");
        Assert.Equal("繁體卡片", WalletStackLabels.FromLocalization(manager).AllCards);

        custom.Add("zh-Hant", "arc.WalletStack.AllCards", "繁體新卡");
        Assert.Equal("繁體新卡", WalletStackLabels.FromLocalization(manager).AllCards);

        custom.Add("ja", "arc.WalletStack.AllCards", "カード");
        manager.SetArcCulture("ja-JP");
        Assert.Equal("カード", WalletStackLabels.FromLocalization(manager).AllCards);

        custom.Add("ja", "arc.WalletStack.AllCards", "新カード");
        Assert.Equal("新カード", WalletStackLabels.FromLocalization(manager).AllCards);
    }

    [Fact]
    public void Invariant_fallback_uses_manager_fallback_and_neutral_zh()
    {
        using var manager = ArcLocalization.CreateManager(
            ArcLocalization.GetCulture("zh-Hans"),
            ArcLocalization.GetCulture("de"));
        manager.AddArcLocalization(typeof(WalletStackLabels).Assembly);
        var custom = new DictionaryLocalizationSource();
        custom.Add("de", "arc.WalletStack.AllCards", "Alle Karten");
        custom.Add("zh", "arc.WalletStack.AllCards", "通用中文");
        manager.AddSource(custom);

        manager.SetArcCulture("ja-JP");
        Assert.Equal("Alle Karten", WalletStackLabels.FromLocalization(manager).AllCards);

        manager.SetArcCulture("zh-Hant");
        Assert.Equal("通用中文", WalletStackLabels.FromLocalization(manager).AllCards);
    }

    [Fact]
    public void Culture_helpers_resolve_named_cultures_and_fallback_under_invariant_globalization()
    {
        using var manager = ArcLocalization.CreateManager(
            ArcLocalization.GetCulture("zh-Hans"),
            ArcLocalization.GetCulture("en"));
        manager.AddArcLocalization(typeof(WalletStackLabels).Assembly);

        manager.SetArcCulture("zh-CN");
        Assert.Equal("全部卡片", WalletStackLabels.FromLocalization(manager).AllCards);

        manager.SetArcCulture("fr");
        Assert.Equal("All cards", WalletStackLabels.FromLocalization(manager).AllCards);
    }

    static LocalizationManager CreateTestManager(string culture)
    {
        var manager = ArcLocalization.CreateManager(ArcLocalization.GetCulture(culture));
        var assemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(static a => a.GetName().Name?.StartsWith("AwA.Arc", StringComparison.Ordinal) == true)
            .ToArray();
        return manager.AddArcLocalization(assemblies);
    }

    static Dictionary<string, string> Flatten(string json)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        using var doc = JsonDocument.Parse(json);
        Walk(doc.RootElement, null, result);
        return result;
    }

    static void Walk(JsonElement element, string? prefix, Dictionary<string, string> result)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var p in element.EnumerateObject())
                    Walk(p.Value, prefix is null ? p.Name : prefix + "." + p.Name, result);
                break;
            case JsonValueKind.String:
                result[prefix!] = element.GetString()!;
                break;
        }
    }

    static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "AwA.Arc.slnx")))
            {
                return dir.FullName;
            }
        }
        throw new InvalidOperationException("Could not locate AwA.Arc repository root.");
    }

    sealed partial class ProbeComponent : Component
    {
        readonly string _key;
        readonly string _default;

        public ProbeComponent(string key, string @default)
        {
            _key = key;
            _default = @default;
        }

        protected override Node Build() =>
            new Div { Id = "probe", Children = { new Text(ArcLocalization.Text(this, _key, _default)) } };
    }
}
