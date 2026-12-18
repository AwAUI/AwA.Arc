using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using AwA.Arc.Pro;
using AwA.Arc.Special;
using AwA.Arc.Special.Ai;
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
    public void Chat_labels_from_manager_use_catalog_templates()
    {
        using var manager = CreateTestManager("zh-Hans");
        var labels = ChatThreadLabels.FromLocalization(manager);

        Assert.Equal("发送", labels.Send);
        Assert.Equal("移除 notes.txt", labels.RemoveFile("notes.txt"));
        Assert.Equal("已读：Ada, Bob", labels.ReadBy(["Ada", "Bob"]));
        Assert.Equal("Ada 正在输入", labels.Typing(["Ada Lovelace"]));
        Assert.Equal("Ada 和 Bob 正在输入", labels.Typing(["Ada Lovelace", "Bob Stone"]));
        Assert.Equal("多人在输入", labels.Typing(["Ada", "Bob", "Cy"]));
        Assert.Equal("1 条新消息", labels.NewMessages(1));
        Assert.Equal("3 条新消息", labels.NewMessages(3));
        Assert.Equal("用 👍 回应", labels.ReactWith("👍"));
        Assert.Equal("👍 2（含你）", labels.ReactionCount("👍", 2, true));
        Assert.Equal("👍 2", labels.ReactionCount("👍", 2, false));
    }

    [Fact]
    public void Small_label_tables_from_manager_use_catalog()
    {
        using var manager = CreateTestManager("zh-Hans");

        var morph = MorphLoaderLabels.FromLocalization(manager);
        Assert.Equal("加载中", morph.Loading);
        Assert.Equal("完成", morph.Success);
        Assert.Equal("失败", morph.Error);

        var stretch = StretchRefreshLabels.FromLocalization(manager);
        Assert.Equal("下拉刷新", stretch.PullHint);
        Assert.Equal("刷新失败", stretch.Error);
        Assert.Equal("刷新", stretch.RefreshButton);

        var undo = UndoToastLabels.FromLocalization(manager);
        Assert.Equal("忽略", undo.Dismiss);
        Assert.Equal("撤销：会话已归档", undo.UndoName("撤销", "会话已归档"));
        Assert.Equal("撤销", undo.UndoName("撤销", ""));
        Assert.Equal("按 Ctrl+Z 撤销", undo.ShortcutHint("Ctrl+Z"));
        Assert.Equal("已恢复", undo.Restored);

        var toc = TocProgressLabels.FromLocalization(manager);
        Assert.Equal("本页目录", toc.Title);
        Assert.Equal("目录，已读 42%", toc.CompactName(null, 42));
        Assert.Equal("设置，已读 42%", toc.CompactName("设置", 42));
        Assert.Equal("还剩 4 分钟", toc.TimeLeft(4));
        Assert.Equal("已读完", toc.Finished);

        var sheet = SheetStackLabels.FromLocalization(manager);
        Assert.Equal("关闭", sheet.Close);
        Assert.Equal("全部关闭", sheet.CloseAll);
        Assert.Equal("返回", sheet.BackName("返回"));

        var card = CardToArticleLabels.FromLocalization(manager);
        var item = new CardToArticleItem { Title = "标题", Meta = "5 分钟", Body = "" };
        Assert.Equal("关闭文章", card.Close);
        Assert.Equal("标题，5 分钟", card.CardName(item));
        Assert.Equal("标题", card.CardName(item with { Meta = "" }));
        Assert.Equal("标题", card.ArticleName(item));
    }

    [Fact]
    public void Mascot_labels_from_manager_use_catalog()
    {
        using var manager = CreateTestManager("zh-Hans");

        var aiMascot = AiMascotLabels.FromLocalization(manager);
        Assert.Equal("助手", aiMascot.DefaultName);
        Assert.Equal("小助手，思考中", aiMascot.Label("小助手", "思考中"));

        var spark = AiSparkLabels.FromLocalization(manager);
        Assert.Equal("就绪", spark.Ready);
        Assert.Equal("AI 未能完成", spark.ErrorPhrase);

        var blocks = BuildingBlocksLabels.FromLocalization(manager);
        Assert.Equal("等待提示词", blocks.Idle);
        Assert.Equal("重播", blocks.Replay);

        var cube = CubeMascotLabels.FromLocalization(manager);
        Assert.Equal("助手，思考中", cube.LabelFor("助手", CubeMascotStatus.Thinking));

        var ghost = GhostMascotLabels.FromLocalization(manager);
        Assert.Equal("助手，休眠中", ghost.LabelFor("助手", GhostMascotStatus.Sleeping));

        var pixel = PixelMascotLabels.FromLocalization(manager);
        Assert.Equal("助手 出错了", pixel.Describe("助手", PixelMascotStatus.Error));
    }

    [Fact]
    public void Illustration_playback_labels_from_manager_use_catalog()
    {
        using var manager = CreateTestManager("zh-Hans");

        var agent = AgentLoopPlaybackLabels.FromLocalization(manager);
        Assert.Equal("播放", agent.Play);
        Assert.Equal("重新播放", agent.Replay);
        Assert.Equal("下一步", agent.Step);
        Assert.Equal("重新开始", agent.Restart);

        var dns = DnsResolutionPlaybackLabels.FromLocalization(manager);
        Assert.Equal("暂停", dns.Pause);
        Assert.Equal("下一步", dns.Step);

        var prompt = PromptCachePlaybackLabels.FromLocalization(manager);
        Assert.Equal("发送下一个请求", prompt.Step);

        var reasoning = ReasoningTreePlaybackLabels.FromLocalization(manager);
        Assert.Equal("重新播放", reasoning.Replay);
    }

    [Fact]
    public void Audio_video_labels_from_manager_use_catalog()
    {
        using var manager = CreateTestManager("zh-Hans");

        var now = NowPlayingLabels.FromLocalization(manager);
        Assert.Equal("展开播放器，{0}，{1}", now.ExpandButton);
        Assert.Equal("播放 {0}", now.PlayButton);
        Assert.Equal("上一首", now.PreviousButton);
        Assert.Equal("播放中", now.Playing);
        Assert.Equal("−", now.RemainingSign);

        var orb = VoiceOrbLabels.FromLocalization(manager);
        Assert.Equal("已静音", orb.For(VoiceOrbState.Listening, isMuted: true));
        Assert.Equal("正在说话", orb.For(VoiceOrbState.Speaking, isMuted: false));

        var controls = VoiceControlsLabels.FromLocalization(manager);
        Assert.Equal("开始语音对话", controls.Start);
        Assert.Equal("1 分钟 1 秒", controls.ClockName(1, 1));
        Assert.Equal("1 秒", controls.ClockName(0, 1));
        Assert.Equal("2 分钟 3 秒", controls.ClockName(2, 3));

        var recorder = VoiceRecorderLabels.FromLocalization(manager);
        Assert.Equal("点击麦克风录制语音留言", recorder.Hint);
        Assert.Equal("停止录制，已录 0:07", recorder.StopAt("0:07"));
        Assert.Equal("播放 Ada 的语音留言，0:07", recorder.PlayIncoming("Ada", "0:07"));
        Assert.Equal("已录制 0:07。可以回放或发送。", recorder.AnnounceRecorded("0:07"));
        Assert.Equal("语音留言已发送", recorder.AnnounceSent);
    }

    [Fact]
    public void ResponseFeedback_labels_from_manager_use_catalog()
    {
        using var manager = CreateTestManager("zh-Hans");
        var labels = ResponseFeedbackLabels.FromLocalization(manager);

        Assert.Equal("好评", labels.GoodResponse);
        Assert.Equal("差评", labels.BadResponse);
        Assert.Equal("哪里出了问题？", labels.NegativeTitle);
        Assert.Equal("提交", labels.Submit);
        Assert.Equal("已清除评分", labels.RatingCleared);
        Assert.Equal("复制回复", labels.CopyReply);
        Assert.Equal("撤销", labels.Undo);
    }

    [Fact]
    public void DictationButton_labels_from_manager_use_catalog()
    {
        using var manager = CreateTestManager("zh-Hans");
        var labels = DictationButtonLabels.FromLocalization(manager);

        Assert.Equal("听写", labels.Dictate);
        Assert.Equal("0:07", labels.Time(TimeSpan.FromSeconds(7)));
        Assert.Equal("麦克风被禁用", labels.ErrorShort(DictationErrorCode.NotAllowed));
        Assert.Equal("未找到麦克风", labels.Error(DictationErrorCode.AudioCapture));
        Assert.Equal("已插入 1 个词", labels.InsertedAnnouncement(1));
        Assert.Equal("已插入 3 个词", labels.InsertedAnnouncement(3));
        Assert.Equal("消息已发送", labels.SentAnnouncement);
    }

    [Fact]
    public void EmojiPicker_labels_from_manager_use_catalog()
    {
        using var manager = CreateTestManager("zh-Hans");
        var labels = EmojiPickerLabels.FromLocalization(manager);

        Assert.Equal("搜索表情符号", labels.Search);
        Assert.Equal("找到 1 个表情符号", labels.ResultCount(1));
        Assert.Equal("找到 12 个表情符号", labels.ResultCount(12));
        Assert.Equal("最近使用", labels.Category(EmojiCategory.Recent));
        Assert.Equal("笑脸与情绪", labels.Category(EmojiCategory.Smileys));
        Assert.Equal("旗帜", labels.Category(EmojiCategory.Flags));
        Assert.Equal("肤色", labels.SkinTone);
        Assert.Equal("中浅", labels.Tone(EmojiSkinTone.MediumLight));
        Assert.Equal("默认", labels.Tone(EmojiSkinTone.Default));
        Assert.Equal("3 / 168", labels.Position(3, 168));
    }

    [Fact]
    public void InstallSnippet_labels_from_manager_use_catalog()
    {
        using var manager = CreateTestManager("zh-Hans");
        var labels = InstallSnippetLabels.FromLocalization(manager);

        Assert.Equal("安装", labels.InstallTitle);
        Assert.Equal("添加密钥", labels.KeyTitle);
        Assert.Equal("第 1 步，共 3 步", labels.StepName(1, 3));
        Assert.Equal("安装，已完成", labels.DoneTitle("安装"));
        Assert.Equal("正在显示 Python", labels.FrameworkShown("Python"));
        Assert.Equal("已向代码片段添加新密钥。", labels.KeyAnnouncement);
        Assert.Equal("npm", labels.PackageManagerNames[0]);
    }

    [Fact]
    public void TldrToggle_labels_from_manager_use_catalog()
    {
        using var manager = CreateTestManager("zh-Hans");
        var labels = TldrToggleLabels.FromLocalization(manager);

        Assert.Equal("全文", labels.Full);
        Assert.Equal("摘要", labels.Summary);
        Assert.Equal("要点", labels.KeyPoints);
        Assert.Equal("阅读约 5 分钟", labels.ReadingTime(5));
        Assert.Equal("1 个词", labels.Words(1));
        Assert.Equal("58 个词", labels.Words(58));
        Assert.Equal("1 个要点", labels.Points(1));
        Assert.Equal("4 个要点", labels.Points(4));
        Assert.Equal("正在生成摘要", labels.Summarizing(""));
        Assert.Equal("正在使用 Arc Writer 生成摘要", labels.Summarizing("Arc Writer"));
        Assert.Equal("跳转到第 3 段：重点", labels.JumpTo(3, "重点"));
        Assert.Equal("摘要已就绪，58 个词", labels.SummaryReady(58));
        Assert.StartsWith("-", labels.ReductionPill(1000, 200));
    }

    [Fact]
    public void SocialProofToast_labels_from_manager_use_catalog()
    {
        using var manager = CreateTestManager("zh-Hans");
        var labels = SocialProofToastLabels.FromLocalization(manager);

        Assert.Equal("近期动态", labels.Region);
        Assert.Equal("已验证", labels.Verified);
        Assert.Equal("刚刚", labels.JustNow);
        Assert.Equal("4 分钟前", labels.MinutesAgo(4));
        Assert.Equal("2 小时前", labels.HoursAgo(2));
        Assert.Equal("3 天前", labels.DaysAgo(3));
        Assert.Equal("忽略：Sofia 开始试用", labels.Dismiss("Sofia 开始试用"));
        Assert.Equal("已忽略：Sofia 开始试用", labels.DismissedStatus("Sofia 开始试用"));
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
    public void Catalogs_register_per_package_and_cache_per_culture()
    {
        using var manager = ArcLocalization.CreateManager(ArcLocalization.GetCulture("en"));
        Assert.Empty(manager.Sources);

        manager.AddArcLocalization(typeof(WalletStackLabels).Assembly);
        Assert.Contains(manager.Sources, s => s.Name is not null && s.Name.Contains("AwA.Arc.Special.Surfaces", StringComparison.Ordinal));
        Assert.DoesNotContain(manager.Sources, s => s.Name is not null && s.Name.Contains("AwA.Arc.Pro", StringComparison.Ordinal));

        var enLabels = WalletStackLabels.FromLocalization(manager);
        Assert.Same(enLabels, WalletStackLabels.FromLocalization(manager));

        manager.AddArcLocalization(typeof(AvatarUploadLabels).Assembly);
        Assert.Contains(manager.Sources, s => s.Name is not null && s.Name.Contains("AwA.Arc.Pro", StringComparison.Ordinal));
        Assert.Equal(2, manager.Sources.Count);
        enLabels = WalletStackLabels.FromLocalization(manager);
        Assert.Same(enLabels, WalletStackLabels.FromLocalization(manager));

        manager.SetArcCulture("zh-Hans");
        var zhLabels = WalletStackLabels.FromLocalization(manager);
        Assert.Equal("全部卡片", zhLabels.AllCards);
        Assert.Same(zhLabels, WalletStackLabels.FromLocalization(manager));

        manager.SetArcCulture("en");
        Assert.Same(enLabels, WalletStackLabels.FromLocalization(manager));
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

        Assert.Contains(host.FindAll(e => e.Tag == "button"), e => e.TextContent.Contains("Upload photo", StringComparison.Ordinal));
        Assert.Contains(host.FindAll(e => e.TextContent == "Done"), _ => true);
        Assert.Equal("All cards", wallet.Labels.AllCards);

        manager.SetArcCulture("zh-Hans");
        host.Frame();
        Assert.True(avatar.BuildCount > 1, $"avatar builds={avatar.BuildCount}, diags={string.Join(" | ", host.Diagnostics)}");
        Assert.Equal("上传照片", avatar.Labels.Upload);
        Assert.Equal("全部卡片", wallet.Labels.AllCards);
        var buttons = host.FindAll(e => e.Tag == "button");
        Assert.True(buttons.Any(e => e.TextContent.Contains("上传照片", StringComparison.Ordinal)),
            "buttons=" + string.Join(" || ", buttons.Select(b => b.TextContent)));
        Assert.Contains(host.FindAll(e => e.TextContent == "完成"), _ => true);

        Assert.Same(avatar.Labels, avatar.Labels);
        avatar.Labels = new AvatarUploadLabels { Upload = "Custom upload" };
        Assert.Equal("Custom upload", avatar.Labels.Upload);
        avatar.Labels = null;
        Assert.Equal("上传照片", avatar.Labels.Upload);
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
