using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Curated editorial sample stories for <see cref="CardToArticle"/> demos and tests: six short magazine pieces
/// (field guide, interview, recipe, science note, craft how-to, and sky-watching tip) with 800×600 vector scenes.
/// Every call returns fresh instances so two controls never share mutable state.
/// </summary>
public static class CardToArticleSamples
{
    /// <summary>Four stories for the default preview: field guide, interview, recipe, and science note.</summary>
    public static List<CardToArticleItem> Stories() =>
    [
        new(
            "cloud-reading",
            "Field guide",
            "Reading the clouds before a long hike",
            "5 min read",
            "Sigrid Vale",
            "Oct 21, 2026",
            """
            Most mountain storms announce themselves hours ahead. You only need to know which clouds are messengers and which are just passing through.

            Flat grey sheets that thicken from the west usually mean a front by evening. White heaps that keep growing before noon are the ones to watch from a summer ridge.

            > If the cloud tops are still climbing at lunch, plan to be off the summit by two.

            Keep a small notebook of what you saw at the trailhead and what the afternoon brought. After a season, the sky over your own hills becomes easy to read.
            """,
            0)
        {
            ImageAlt = "Tall white clouds building over layered mountain ridges at midday",
        },
        new(
            "island-ferry",
            "Interview",
            "A morning aboard the island ferry",
            "4 min read",
            "Tomas Brekke",
            "Oct 14, 2026",
            """
            Captain Elin Haug has crossed the same eleven kilometres of water four times a day for nineteen years. She still checks the wind before her coffee.

            Her crew of three loads bicycles, a mail van and, on Tuesdays, a crate of live crabs for the restaurant across the sound.

            > Every crossing looks the same from the shore. From the bridge, no two are alike.

            Asked what she would change, she points at the worn wooden bench by the stern rail. Nothing, she says, as long as that stays.
            """,
            1)
        {
            ImageAlt = "A small white ferry crossing dark water in front of a row of painted waterfront houses",
        },
        new(
            "overnight-bread",
            "Recipe",
            "Slow-proof bread for weeknight bakers",
            "6 min read",
            "Hana Okafor",
            "Oct 3, 2026",
            """
            Mix the dough after dinner, leave it in the fridge, and bake before work. The cold does the kneading while you sleep.

            You need 500 g of bread flour, 375 g of water, 10 g of salt and a pinch of yeast. Stir until no dry flour remains, cover the bowl and chill it for twelve to eighteen hours.

            > A slow rise gives the yeast time to build flavour that a quick loaf never reaches.

            In the morning, shape the dough on a floured board, let it rest for half an hour and bake it in a lidded pot at 240 °C.
            """,
            2)
        {
            ImageAlt = "A round scored loaf on a wooden board with a dusting of flour under a warm light",
        },
        new(
            "desert-moss",
            "Science",
            "How moss survives a year without rain",
            "3 min read",
            "Arjun Mehra",
            "Sep 26, 2026",
            """
            Some mosses dry out completely in summer, turning brittle and brown. Months later, a single shower brings them back to green within hours.

            Special proteins protect the cell walls while the plant is dry, and repair work starts the moment water returns.

            > A dried moss is not dead. It is simply waiting.

            Researchers study these plants to learn how crops might cope with longer droughts.
            """,
            3)
        {
            ImageAlt = "Grey stones covered in patches of bright green moss with a few drops of water",
        },
    ];

    /// <summary>Two more stories (craft how-to and sky-watching tip) for narrow and extended demos.</summary>
    public static List<CardToArticleItem> MoreStories() =>
    [
        new(
            "chisel-sharpening",
            "Craft",
            "Sharpening a chisel, one stone at a time",
            "7 min read",
            "Lucas Ferrand",
            "Sep 12, 2026",
            """
            A sharp chisel cuts end grain cleanly and needs less force, which also makes it safer to use.

            Work through three stones, from coarse to fine, and hold the bevel angle with a simple guide. Flatten the back first: an edge is only as good as the face it meets.

            > Sharpening rewards patience far more than strength.

            Finish with a few passes on a leather strop and test the edge on a scrap of pine.
            """,
            4)
        {
            ImageAlt = "Stacked planks of pale and dark wood under a warm lamp in a workshop",
        },
        new(
            "city-meteors",
            "Sky",
            "Counting meteors from a city balcony",
            "2 min read",
            "Odile Marchetti",
            "Aug 30, 2026",
            """
            Even under city lights, a good shower shows a dozen meteors an hour if you know where and when to look.

            Turn off the balcony lamp, give your eyes twenty minutes to adjust and face away from the brightest part of the sky.

            > The best equipment for a meteor shower is a reclining chair.

            Note each streak and the time you saw it; your counts can join a public tally that astronomers use.
            """,
            5)
        {
            ImageAlt = "A dark blue night sky with stars and three meteor streaks above a city skyline",
        },
    ];

    /// <summary>All six curated stories.</summary>
    public static List<CardToArticleItem> AllStories()
    {
        var list = Stories();
        list.AddRange(MoreStories());
        return list;
    }
}

/// <summary>
/// Six 800×600 vector scenes matching <c>TKCode.Arc.CardToArticleSampleArt</c> 1:1 (Clouds, Ferry, Bread, Moss,
/// Workshop, NightSky), cover-cropped cleanly into any target rectangle without bitmap blur.
/// </summary>
internal static class CardToArticleSampleArt
{
    private const float SceneW = 800f;
    private const float SceneH = 600f;

    public static void DrawScene(DrawingContext dc, Rect dest, int sceneIndex)
    {
        if (dest.Width <= 0.5f || dest.Height <= 0.5f)
        {
            return;
        }

        // Object-fit: cover transform mapping the 800×600 artboard cleanly onto dest.
        Rect src = CardToArticleLayout.CoverSource(new Size(SceneW, SceneH), dest.Size);
        float scaleX = dest.Width / src.Width;
        float scaleY = dest.Height / src.Height;

        dc.Save();
        dc.ClipRect(dest);
        dc.Translate(dest.X - src.X * scaleX, dest.Y - src.Y * scaleY);
        dc.Transform(Matrix3x2.CreateScale(scaleX, scaleY));

        int normalized = ((sceneIndex % 6) + 6) % 6;
        switch (normalized)
        {
            case 0:
                DrawClouds(dc);
                break;
            case 1:
                DrawFerry(dc);
                break;
            case 2:
                DrawBread(dc);
                break;
            case 3:
                DrawMoss(dc);
                break;
            case 4:
                DrawWorkshop(dc);
                break;
            default:
                DrawNightSky(dc);
                break;
        }

        dc.Restore();
    }

    private static Color Argb(uint argb) => CardToArticleLayout.Rgba(
        (byte)((argb >> 16) & 0xFF),
        (byte)((argb >> 8) & 0xFF),
        (byte)(argb & 0xFF),
        (byte)((argb >> 24) & 0xFF));

    private static Paint Vertical(float top, float bottom, params (float Offset, uint Argb)[] stops)
    {
        var list = new GradientStop[stops.Length];
        for (int i = 0; i < stops.Length; i++)
        {
            list[i] = new GradientStop(stops[i].Offset, Argb(stops[i].Argb));
        }
        return new Paint(new LinearGradientBrush(new Point(0f, top), new Point(0f, bottom), list));
    }

    private static Paint EllipseGlow(Rect bounds, uint inner, uint outer)
    {
        float radius = MathF.Max(bounds.Width, bounds.Height) * 0.5f;
        return new Paint(new RadialGradientBrush(
            bounds.Center,
            radius,
            [new GradientStop(0f, Argb(inner)), new GradientStop(1f, Argb(outer))]));
    }

    private static void FillPolygon(DrawingContext dc, Color color, ReadOnlySpan<(float X, float Y)> pts)
    {
        if (pts.Length < 3) return;
        var pb = new PathBuilder();
        pb.MoveTo(pts[0].X, pts[0].Y);
        for (int i = 1; i < pts.Length; i++)
        {
            pb.LineTo(pts[i].X, pts[i].Y);
        }
        pb.Close();
        dc.FillPath(pb.ToPath(), color);
    }

    /// <summary>0: Tall cumulus clouds building over four mountain ridges under a clear blue sky.</summary>
    private static void DrawClouds(DrawingContext dc)
    {
        dc.FillRect(new Rect(0f, 0f, SceneW, SceneH), Vertical(0f, SceneH, (0f, 0xFF5B8FD0), (0.6f, 0xFF9CC2E8), (1f, 0xFFD8E6F2)));
        dc.FillEllipse(new Rect(250f, 60f, 220f, 200f), Argb(0xFFF7F9FC));
        dc.FillEllipse(new Rect(180f, 140f, 200f, 160f), Argb(0xFFEDF2F8));
        dc.FillEllipse(new Rect(370f, 120f, 220f, 180f), Argb(0xFFE6EDF5));
        dc.FillEllipse(new Rect(560f, 190f, 160f, 110f), Argb(0xFFF2F6FA));

        FillPolygon(dc, Argb(0xFF7E95A8), [(0, 330), (130, 280), (250, 320), (380, 250), (520, 310), (660, 260), (800, 300), (800, 600), (0, 600)]);
        FillPolygon(dc, Argb(0xFF56707F), [(0, 390), (150, 330), (280, 380), (420, 320), (560, 370), (700, 330), (800, 360), (800, 600), (0, 600)]);
        FillPolygon(dc, Argb(0xFF34505A), [(0, 450), (170, 390), (320, 440), (470, 380), (620, 440), (800, 400), (800, 600), (0, 600)]);
        FillPolygon(dc, Argb(0xFF1F343A), [(0, 510), (190, 460), (350, 510), (530, 450), (700, 500), (800, 470), (800, 600), (0, 600)]);
    }

    /// <summary>1: A small white ferry on dark water in front of narrow painted waterfront houses in grey-blue mist.</summary>
    private static void DrawFerry(DrawingContext dc)
    {
        dc.FillRect(new Rect(0f, 0f, SceneW, SceneH), Vertical(0f, SceneH, (0f, 0xFF9AA8B8), (0.6f, 0xFFC4CDD6), (1f, 0xFFAEB9C4)));
        FillPolygon(dc, Argb(0xFF7D8C9C), [(0, 200), (160, 150), (330, 190), (520, 130), (800, 180), (800, 300), (0, 300)]);

        ReadOnlySpan<uint> walls = [0xFF2F6E73, 0xFFE0D7C6, 0xFFB86B3A, 0xFF5A7FA8, 0xFFE0D7C6, 0xFF8E4B5C, 0xFF2F6E73, 0xFFD9B44A];
        float x = 10f;
        for (int i = 0; i < walls.Length; i++)
        {
            float width = 88f + (i % 3) * 8f;
            float top = 220f + (i % 2) * 14f;
            dc.FillRect(new Rect(x, top - 10f, width, 10f), Argb(0xFF3D3A3A));
            dc.FillRect(new Rect(x, top, width, 330f - top), Argb(walls[i]));
            for (int col = 0; col < 3; col++)
            {
                dc.FillRect(new Rect(x + 12f + col * (width - 24f) / 3f, top + 24f, 14f, 22f), Argb(0xFF2F3A44));
            }
            x += width + 6f;
        }

        dc.FillRect(new Rect(0f, 330f, SceneW, 270f), Vertical(330f, 600f, (0f, 0xFF27394D), (1f, 0xFF152232)));
        for (int i = 0; i < 9; i++)
        {
            dc.FillRect(new Rect(40f + (i * 83 % 640), 360f + i * 21f, 90f + (i * 7 % 60), 3f), Argb(0x40FFFFFF));
        }

        FillPolygon(dc, Argb(0xFFF2F2EE), [(250, 330), (560, 330), (530, 380), (280, 380)]);
        dc.FillRect(new Rect(330f, 290f, 150f, 40f), Argb(0xFFE4E6E8));
        dc.FillRect(new Rect(360f, 262f, 70f, 28f), Argb(0xFFD8DBDE));
        dc.FillRect(new Rect(440f, 250f, 14f, 40f), Argb(0xFFB5402F));
        dc.FillRect(new Rect(345f, 300f, 120f, 10f), Argb(0xFF2F3A44));
        dc.FillRect(new Rect(280f, 372f, 250f, 8f), Argb(0xFFB5402F));
    }

    /// <summary>2: A round scored loaf on a wooden board under a warm glow, with flour dust.</summary>
    private static void DrawBread(DrawingContext dc)
    {
        dc.FillRect(new Rect(0f, 0f, SceneW, SceneH), Vertical(0f, SceneH, (0f, 0xFF4A2F22), (1f, 0xFF2A1A12)));
        var glowRect = new Rect(180f, 0f, 440f, 320f);
        dc.FillEllipse(glowRect, EllipseGlow(glowRect, 0x80FFC27A, 0x00FFC27A));

        FillPolygon(dc, Argb(0xFF9C6B43), [(60, 420), (740, 420), (780, 600), (20, 600)]);
        dc.FillRect(new Rect(20f, 470f, 760f, 4f), Argb(0x30000000));
        dc.FillRect(new Rect(20f, 530f, 760f, 4f), Argb(0x30000000));

        var loafRect = new Rect(230f, 230f, 340f, 230f);
        dc.FillEllipse(loafRect, EllipseGlow(loafRect, 0xFFE2A866, 0xFFB06E35));

        DrawScoreSlash(dc, 300f, 300f, 400f, 270f, 500f, 300f, 498f, 310f, 400f, 282f, 302f, 310f);
        DrawScoreSlash(dc, 285f, 345f, 400f, 315f, 515f, 345f, 513f, 355f, 400f, 327f, 287f, 355f);
        DrawScoreSlash(dc, 300f, 390f, 400f, 362f, 500f, 390f, 498f, 400f, 400f, 372f, 302f, 400f);

        for (int i = 0; i < 14; i++)
        {
            dc.FillEllipse(new Rect(120f + (i * 47 % 560), 440f + (i * 29 % 120), 6f, 6f), Argb(0xB3FFF8EC));
        }
    }

    private static void DrawScoreSlash(
        DrawingContext dc,
        float x0, float y0, float cx1, float cy1, float x1, float y1,
        float x2, float y2, float cx2, float cy2, float x3, float y3)
    {
        var pb = new PathBuilder();
        pb.MoveTo(x0, y0);
        pb.QuadTo(new Point(cx1, cy1), new Point(x1, y1));
        pb.LineTo(x2, y2);
        pb.QuadTo(new Point(cx2, cy2), new Point(x3, y3));
        pb.Close();
        dc.FillPath(pb.ToPath(), Argb(0xFFF3D9A8));
    }

    /// <summary>3: Grey stones with patches of bright moss and water droplets on a pale green ground.</summary>
    private static void DrawMoss(DrawingContext dc)
    {
        dc.FillRect(new Rect(0f, 0f, SceneW, SceneH), Vertical(0f, SceneH, (0f, 0xFFC9D4C2), (1f, 0xFF8FA083)));
        ReadOnlySpan<(float X, float Y, float W, float H)> stones =
        [
            (60f, 250f, 300f, 200f),
            (330f, 200f, 340f, 240f),
            (540f, 300f, 250f, 180f),
            (180f, 400f, 360f, 180f),
        ];
        for (int i = 0; i < stones.Length; i++)
        {
            var (sx, sy, w, h) = stones[i];
            var stoneRect = new Rect(sx, sy, w, h);
            dc.FillEllipse(stoneRect, EllipseGlow(stoneRect, 0xFF9A9D98, 0xFF6C706B));
            dc.FillEllipse(new Rect(sx + w * 0.15f, sy + h * 0.05f, w * 0.55f, h * 0.35f), Argb(0xFF5E9B3C));
            dc.FillEllipse(new Rect(sx + w * 0.45f, sy + h * 0.20f, w * 0.40f, h * 0.30f), Argb(0xFF79B24A));
        }
        for (int i = 0; i < 6; i++)
        {
            dc.FillEllipse(new Rect(150f + i * 97f, 230f + (i * 37 % 120), 12f, 16f), Argb(0xCCE8F4FF));
        }
    }

    /// <summary>4: Stacked pale and dark planks under a warm workshop lamp glow.</summary>
    private static void DrawWorkshop(DrawingContext dc)
    {
        dc.FillRect(new Rect(0f, 0f, SceneW, SceneH), Vertical(0f, SceneH, (0f, 0xFF3A2E26), (1f, 0xFF1E1813)));
        var lampGlow = new Rect(240f, 0f, 320f, 260f);
        dc.FillEllipse(lampGlow, EllipseGlow(lampGlow, 0x99FFD08A, 0x00FFD08A));
        FillPolygon(dc, Argb(0xFF2A221C), [(370, 0), (430, 0), (450, 60), (350, 60)]);

        ReadOnlySpan<uint> woods = [0xFFD9B98C, 0xFF6B4A33, 0xFFC9A675, 0xFF8A603F, 0xFFE3C79E, 0xFF5A3C28];
        for (int i = 0; i < woods.Length; i++)
        {
            float y = 300f + i * 40f;
            float inset = (i % 3) * 30f;
            dc.FillRect(new Rect(80f + inset, y, 640f - inset * 2f, 34f), Argb(woods[i]));
            dc.FillRect(new Rect(80f + inset, y + 30f, 640f - inset * 2f, 4f), Argb(0x40000000));
        }
    }

    /// <summary>5: Starry night sky with three meteor streaks above a dark city skyline.</summary>
    private static void DrawNightSky(DrawingContext dc)
    {
        dc.FillRect(new Rect(0f, 0f, SceneW, SceneH), Vertical(0f, SceneH, (0f, 0xFF0B1330), (0.7f, 0xFF1D2A5A), (1f, 0xFF3A3F6E)));
        for (int i = 0; i < 60; i++)
        {
            float size = 2f + (i % 3);
            dc.FillEllipse(new Rect(i * 131 % 790, i * 71 % 380, size, size), Argb(0xCCFFFFFF));
        }

        FillPolygon(dc, Argb(0xE6FFFFFF), [(520, 60), (640, 160), (636, 164), (516, 64)]);
        FillPolygon(dc, Argb(0xB3FFFFFF), [(260, 110), (350, 190), (347, 193), (257, 113)]);
        FillPolygon(dc, Argb(0x99FFFFFF), [(640, 230), (700, 280), (698, 283), (638, 233)]);

        ReadOnlySpan<float> heights = [140f, 200f, 120f, 240f, 170f, 110f, 220f, 150f, 190f, 130f];
        float x = 0f;
        for (int i = 0; i < heights.Length && x < SceneW; i++)
        {
            float width = MathF.Min(70f + (i * 13 % 30), SceneW - x);
            dc.FillRect(new Rect(x, 600f - heights[i], width, heights[i]), Argb(0xFF0A0E1C));
            int winRangeX = Math.Max(1, (int)(width - 20f));
            int winRangeY = Math.Max(1, (int)(heights[i] - 40f));
            for (int w = 0; w < 4; w++)
            {
                dc.FillRect(
                    new Rect(x + 6f + (w * 14 % winRangeX), 600f - heights[i] + 20f + (w * 31 % winRangeY), 8f, 10f),
                    Argb(0xFFF2C86B));
            }
            x += width;
        }
    }
}
