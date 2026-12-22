using System;
using System.Globalization;
using System.Linq;
using AwA.Arc.Special;
using AwA.Arc.Special.Ai;
using AwAUI.Localization;

namespace AwA.Arc.Tests.Localization;

[Collection("ArcTheme")]
public sealed class LocalizationMigrationSpecialAiTests
{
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

    static LocalizationManager CreateTestManager(string culture)
    {
        var manager = ArcLocalization.CreateManager(ArcLocalization.GetCulture(culture));
        var assemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(static a => a.GetName().Name?.StartsWith("AwA.Arc", StringComparison.Ordinal) == true)
            .ToArray();
        return manager.AddArcLocalization(assemblies);
    }
}
