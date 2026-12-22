using System;
using System.Globalization;
using System.Linq;
using AwA.Arc.Pro;
using AwAUI.Localization;

namespace AwA.Arc.Tests.Localization;

[Collection("ArcTheme")]
public sealed class LocalizationMigrationChatExtrasProTests
{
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

    static LocalizationManager CreateTestManager(string culture)
    {
        var manager = ArcLocalization.CreateManager(ArcLocalization.GetCulture(culture));
        var assemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(static a => a.GetName().Name?.StartsWith("AwA.Arc", StringComparison.Ordinal) == true)
            .ToArray();
        return manager.AddArcLocalization(assemblies);
    }
}
