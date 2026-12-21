using System;
using System.Globalization;
using System.Linq;
using AwA.Arc.Special;
using AwA.Arc.Special.Ai;
using AwAUI.Localization;

namespace AwA.Arc.Tests.Localization;

[Collection("ArcTheme")]
public sealed class LocalizationMigrationSpecialUiTests
{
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

    static LocalizationManager CreateTestManager(string culture)
    {
        var manager = ArcLocalization.CreateManager(ArcLocalization.GetCulture(culture));
        var assemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(static a => a.GetName().Name?.StartsWith("AwA.Arc", StringComparison.Ordinal) == true)
            .ToArray();
        return manager.AddArcLocalization(assemblies);
    }
}
