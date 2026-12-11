using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>A curated preset scene entry for <see cref="SketchToImage"/>.</summary>
public sealed record SketchToImagePreset(string Id, string Name, string Prompt, SketchToImageScene Scene);

/// <summary>
/// Built-in hand-traced 600 × 400 vector scenes for <see cref="SketchToImage"/>, led by the exact 1:1 port of official
/// <c>TKCode.Arc</c>'s Alpine golden-hour ridges scene plus three curated architectural &amp; coastal scenes.
/// Every scene is lazily constructed once and cached.
/// </summary>
public static class SketchToImageSamples
{
    public const string AlpinePrompt = "Layered alpine ridges at golden hour, warm haze";
    public const string LighthousePrompt = "Cliffside lighthouse beam over indigo twilight surf";
    public const string BotanicalPrompt = "Sunlit botanical glasshouse with arched ironwork and ferns";
    public const string PavilionPrompt = "Lakeside timber pavilion and lantern reflections at dusk";

    private static SketchToImageScene? s_alpine;
    private static SketchToImageScene? s_lighthouse;
    private static SketchToImageScene? s_botanical;
    private static SketchToImageScene? s_pavilion;
    private static IReadOnlyList<SketchToImagePreset>? s_all;

    /// <summary>Official Alpine golden-hour ridges scene (19 strokes, 7 color-blocked &amp; gradient regions, warm sun glow).</summary>
    public static SketchToImageScene Alpine => s_alpine ??= BuildAlpine();

    /// <summary>Coastal headland lighthouse at twilight with a sweeping warm beacon, ocean waves, moon, and sailboat.</summary>
    public static SketchToImageScene Lighthouse => s_lighthouse ??= BuildLighthouse();

    /// <summary>Sunlit botanical conservatory with arched ironwork, terracotta pots, and layered fern silhouettes.</summary>
    public static SketchToImageScene Botanical => s_botanical ??= BuildBotanical();

    /// <summary>Lakeside timber pavilion at dusk with mirror water reflection, floating warm lanterns, and weeping willow.</summary>
    public static SketchToImageScene Pavilion => s_pavilion ??= BuildPavilion();

    /// <summary>All built-in preset scenes in gallery showcase order.</summary>
    public static IReadOnlyList<SketchToImagePreset> All => s_all ??=
    [
        new("alpine", "Alpine ridges", AlpinePrompt, Alpine),
        new("lighthouse", "Twilight lighthouse", LighthousePrompt, Lighthouse),
        new("botanical", "Botanical glasshouse", BotanicalPrompt, Botanical),
        new("pavilion", "Dusk pavilion", PavilionPrompt, Pavilion),
    ];

    // ------------------------------------------------------------------ 1. Alpine (1:1 TKCode.Arc)

    private static readonly Point s_alpineSun = new(420f, 178f);

    private static readonly Point[] s_alpineFar =
    [
        new(0, 232), new(40, 214), new(78, 222), new(118, 196), new(150, 206), new(190, 180), new(226, 198), new(262, 188),
        new(300, 206), new(336, 192), new(372, 214), new(410, 200), new(452, 216), new(490, 196), new(530, 210),
        new(566, 198), new(600, 212),
    ];

    private static readonly Point[] s_alpineMid =
    [
        new(0, 268), new(52, 240), new(96, 252), new(140, 222), new(176, 238), new(214, 214), new(250, 234), new(292, 246),
        new(330, 226), new(372, 250), new(412, 236), new(456, 258), new(500, 232), new(548, 252), new(600, 238),
    ];

    private static readonly Point[] s_alpineNear =
    [
        new(0, 312), new(60, 286), new(104, 298), new(156, 270), new(196, 290), new(244, 278), new(290, 300), new(338, 280),
        new(384, 296), new(430, 274), new(478, 292), new(528, 280), new(600, 300),
    ];

    private const string AlpineForegroundLine = "M0 352 C80 334 150 344 220 340 C300 336 360 326 440 334 C510 341 560 336 600 330";

    private static readonly (double X, double Base, double Height)[] s_alpinePines =
    [
        (64, 350, 64), (98, 346, 44), (476, 340, 34), (520, 338, 58), (548, 336, 40),
    ];

    private static SketchToImageScene BuildAlpine()
    {
        string sun = Circle(s_alpineSun, 30.0);
        var lines = new List<string>
        {
            Polyline(s_alpineFar, close: false),
            Polyline(s_alpineMid, close: false),
            Polyline(s_alpineNear, close: false),
            AlpineForegroundLine,
            sun,
            "M190 180 L204 206",
            "M214 214 L232 246 L226 268",
            "M330 226 L346 256",
            "M156 270 L170 300 L164 322",
            "M430 274 L446 304",
        };
        foreach (var pine in s_alpinePines)
        {
            lines.Add(Pine(pine.X, pine.Base, pine.Height));
        }
        lines.Add("M86 96 C116 86 146 92 172 88 C196 84 220 90 238 88");
        lines.Add("M356 70 C380 62 406 66 430 62");
        lines.Add("M250 120 Q256 114 262 120 Q268 114 274 120");
        lines.Add("M284 104 Q288 100 292 104 Q296 100 300 104");

        var pineShapes = new SketchToImageShape[s_alpinePines.Length];
        for (int i = 0; i < s_alpinePines.Length; i++)
        {
            var p = s_alpinePines[i];
            pineShapes[i] = new SketchToImageShape(
                Pine(p.X, p.Base, p.Height),
                SketchToImageBrushes.FromRgb(0x1D2B2A),
                SketchToImageBrushes.Vertical((0f, 0xFF263836), (1f, 0xFF172221)));
        }

        var regions = new List<SketchToImageRegion>
        {
            new()
            {
                Brush = new Rect(0, 0, 600, 250),
                Shapes =
                [
                    new("M0 0H600V400H0Z", SketchToImageBrushes.FromRgb(0xEDCBAE),
                        SketchToImageBrushes.Vertical((0f, 0xFFA7B6D3), (0.5f, 0xFFE9C3AA), (0.8f, 0xFFF7D9B2), (1f, 0xFFFBE3BC))),
                    new(Circle(s_alpineSun, 120.0), null, SketchToImageBrushes.Radial(0xC8FFEBC0, 0x00FFE6B0)),
                ],
            },
            new()
            {
                Brush = new Rect(384, 142, 72, 72),
                Shapes = [new(sun, SketchToImageBrushes.FromRgb(0xFBE3B0), SketchToImageBrushes.Radial(0xFFFFF8E4, 0xFFFCD596))],
            },
            new()
            {
                Brush = new Rect(0, 172, 600, 100),
                Shapes = [new(Polyline(s_alpineFar, close: true), SketchToImageBrushes.FromRgb(0xD3B1B6),
                    SketchToImageBrushes.Vertical((0f, 0xFFE2BFBF), (1f, 0xFFC7A3B1)))],
            },
            new()
            {
                Brush = new Rect(0, 208, 600, 108),
                Shapes =
                [
                    new("M0 200H600V300H0Z", null, SketchToImageBrushes.Vertical((0f, 0x00FFF1E0), (0.6f, 0x8CFFF1E0), (1f, 0x00FFF1E0))),
                    new(Polyline(s_alpineMid, close: true), SketchToImageBrushes.FromRgb(0xA08AA6),
                        SketchToImageBrushes.Vertical((0f, 0xFFB69AB2), (1f, 0xFF85718F))),
                    new(Snow(140, 222, 30.0 / 44.0, 16.0 / 36.0), null, SketchToImageBrushes.Solid(0xD9E6D6E0)),
                    new(Snow(214, 214, 24.0 / 38.0, 20.0 / 36.0), null, SketchToImageBrushes.Solid(0xD9E6D6E0)),
                    new(Snow(330, 226, 20.0 / 38.0, 24.0 / 42.0), null, SketchToImageBrushes.Solid(0xD9E6D6E0)),
                    new(Snow(500, 232, 26.0 / 44.0, 20.0 / 48.0), null, SketchToImageBrushes.Solid(0xD9E6D6E0)),
                ],
            },
            new()
            {
                Brush = new Rect(0, 264, 600, 96),
                Shapes =
                [
                    new("M0 250H600V330H0Z", null, SketchToImageBrushes.Vertical((0f, 0x00FFF1E0), (0.55f, 0x60FFF1E0), (1f, 0x00FFF1E0))),
                    new(Polyline(s_alpineNear, close: true), SketchToImageBrushes.FromRgb(0x675C7A),
                        SketchToImageBrushes.Vertical((0f, 0xFF776A8C), (1f, 0xFF4F4562))),
                ],
            },
            new()
            {
                Brush = new Rect(0, 322, 600, 78),
                Shapes = [new(AlpineForegroundLine + " V400 H0 Z", SketchToImageBrushes.FromRgb(0x33464A),
                    SketchToImageBrushes.Vertical((0f, 0xFF3E5557), (1f, 0xFF22302F)))],
            },
            new()
            {
                Brush = new Rect(36, 276, 532, 76),
                Shapes = pineShapes,
            },
        };

        return new SketchToImageScene
        {
            Alt = "Layered mountain ridges under a warm evening sky",
            Lines = lines,
            Regions = regions,
            Light = s_alpineSun,
        };
    }

    // ------------------------------------------------------------------ 2. Twilight Lighthouse

    private static SketchToImageScene BuildLighthouse()
    {
        var lantern = new Point(442f, 118f);
        var moon = new Point(126f, 88f);
        string moonCircle = Circle(moon, 22.0);
        const string seaHorizon = "M0 264 L600 264";
        const string cliffOutline = "M318 400 L356 296 L392 268 L442 252 L500 258 L548 278 L600 296 L600 400 Z";
        const string towerBody = "M424 256 L432 132 L452 132 L460 256 Z";
        const string lanternRoom = "M428 132 L428 106 L456 106 L456 132 Z";
        const string dome = "M425 106 Q442 84 459 106 Z";
        const string keeperHouse = "M466 254 L466 218 L516 218 L516 258 Z";
        const string keeperRoof = "M460 218 L491 196 L522 218 Z";
        const string beam = "M432 114 L0 44 L0 182 L432 126 Z";

        var lines = new List<string>
        {
            seaHorizon,
            "M318 400 L356 296 L392 268 L442 252 L500 258 L548 278 L600 296",
            "M424 256 L432 132 L452 132 L460 256",
            "M428 132 L428 106 L456 106 L456 132",
            "M425 106 Q442 84 459 106",
            "M428 172 L455 172",
            "M426 210 L458 210",
            "M466 254 L466 218 L516 218 L516 258",
            "M460 218 L491 196 L522 218",
            moonCircle,
            "M432 114 L70 68",
            "M432 126 L70 162",
            "M28 294 Q100 284 176 294 Q248 304 324 294",
            "M14 334 Q96 322 184 334 Q256 344 336 332",
            "M44 368 Q128 358 214 370 Q278 378 332 368",
            "M172 256 L220 256 L210 266 L180 266 Z",
            "M196 256 L196 210 L216 248 Z",
        };

        var regions = new List<SketchToImageRegion>
        {
            new()
            {
                Brush = new Rect(0, 0, 600, 268),
                Shapes =
                [
                    new("M0 0H600V268H0Z", SketchToImageBrushes.FromRgb(0x28365A),
                        SketchToImageBrushes.Vertical((0f, 0xFF141E3A), (0.55f, 0xFF283A63), (0.85f, 0xFF4D547A), (1f, 0xFF8C6B7C))),
                    new(moonCircle, SketchToImageBrushes.FromRgb(0xF6ECCB),
                        SketchToImageBrushes.Radial(0xFFFFF8DF, 0xFFE5D29A)),
                    new(beam, null, SketchToImageBrushes.Horizontal((0f, 0x00FFE8A8), (0.65f, 0x4CFFE49C), (1f, 0xCCFFF2C8))),
                ],
            },
            new()
            {
                Brush = new Rect(0, 264, 600, 136),
                Shapes =
                [
                    new("M0 264H600V400H0Z", SketchToImageBrushes.FromRgb(0x1E3354),
                        SketchToImageBrushes.Vertical((0f, 0xFF334B72), (0.45f, 0xFF1D3252), (1f, 0xFF0E1B30))),
                    new("M110 268 H164 L176 392 H96 Z", null,
                        SketchToImageBrushes.Vertical((0f, 0x64FFF0BD), (0.5f, 0x26FFE8AA), (1f, 0x00FFE8AA))),
                ],
            },
            new()
            {
                Brush = new Rect(318, 250, 282, 150),
                Shapes =
                [
                    new(cliffOutline, SketchToImageBrushes.FromRgb(0x2B303C),
                        SketchToImageBrushes.Vertical((0f, 0xFF3E4554), (1f, 0xFF1B1F28))),
                ],
            },
            new()
            {
                Brush = new Rect(418, 86, 108, 174),
                Shapes =
                [
                    new(towerBody, SketchToImageBrushes.FromRgb(0xEAE5DC),
                        SketchToImageBrushes.Horizontal((0f, 0xFFF7F2E8), (0.65f, 0xFFDAD3C7), (1f, 0xFFACA69D))),
                    new("M428 172 L455 172 L458 210 L426 210 Z", SketchToImageBrushes.FromRgb(0xC64B44),
                        SketchToImageBrushes.Horizontal((0f, 0xFFDE5B52), (1f, 0xFF9C342E))),
                    new(lanternRoom, SketchToImageBrushes.FromRgb(0xFFE6A3),
                        SketchToImageBrushes.Radial(0xFFFFFCE6, 0xFFF9C862)),
                    new(dome, SketchToImageBrushes.FromRgb(0x262D3B),
                        SketchToImageBrushes.Vertical((0f, 0xFF3D475B), (1f, 0xFF1A1F29))),
                    new(keeperHouse, SketchToImageBrushes.FromRgb(0xDED7CB),
                        SketchToImageBrushes.Vertical((0f, 0xFFEAE3D7), (1f, 0xFFB8B0A4))),
                    new(keeperRoof, SketchToImageBrushes.FromRgb(0x8C3D39),
                        SketchToImageBrushes.Vertical((0f, 0xFFA64B45), (1f, 0xFF6B2A27))),
                ],
            },
            new()
            {
                Brush = new Rect(168, 206, 56, 62),
                Shapes =
                [
                    new("M172 256 L220 256 L210 266 L180 266 Z", SketchToImageBrushes.FromRgb(0x232B3A),
                        SketchToImageBrushes.Solid(0xFF1D2432)),
                    new("M196 256 L196 210 L216 248 Z", SketchToImageBrushes.FromRgb(0xE8E1D5),
                        SketchToImageBrushes.Vertical((0f, 0xFFF4EFE4), (1f, 0xFFC4BDB2))),
                ],
            },
        };

        return new SketchToImageScene
        {
            Alt = "Cliffside lighthouse shining a warm beam over twilight sea",
            Lines = lines,
            Regions = regions,
            Light = lantern,
        };
    }

    // ------------------------------------------------------------------ 3. Botanical Glasshouse

    private static SketchToImageScene BuildBotanical()
    {
        var skylight = new Point(300f, 108f);
        var lines = new List<string>
        {
            "M60 340 L60 176 Q60 66 300 66 Q540 66 540 176 L540 340",
            "M140 340 L140 184 Q140 96 300 96 Q460 96 460 184 L460 340",
            "M220 340 L220 190 Q220 124 300 124 Q380 124 380 190 L380 340",
            "M300 66 L300 340",
            "M60 192 L540 192",
            "M60 274 L540 274",
            "M0 340 L600 340",
            "M112 340 L122 288 L178 288 L188 340 Z",
            "M150 288 Q124 236 104 206",
            "M150 288 Q152 224 148 186",
            "M150 288 Q182 238 206 214",
            "M264 340 L274 274 L326 274 L336 340 Z",
            "M300 274 Q266 210 240 174",
            "M300 274 Q300 198 302 152",
            "M300 274 Q334 212 362 178",
            "M420 340 L430 292 L482 292 L492 340 Z",
            "M456 292 Q434 246 416 220",
            "M456 292 Q478 242 500 218",
        };

        var regions = new List<SketchToImageRegion>
        {
            new()
            {
                Brush = new Rect(0, 0, 600, 344),
                Shapes =
                [
                    new("M0 0H600V344H0Z", SketchToImageBrushes.FromRgb(0xD8E8E2),
                        SketchToImageBrushes.Vertical((0f, 0xFFC5DFDA), (0.48f, 0xFFE8F1E3), (1f, 0xFFF4ECD4))),
                    new(Circle(skylight, 140.0), null, SketchToImageBrushes.Radial(0xAAFFF5D2, 0x00FFF5D2)),
                ],
            },
            new()
            {
                Brush = new Rect(56, 62, 488, 282),
                Shapes =
                [
                    new("M60 340 L60 176 Q60 66 300 66 Q540 66 540 176 L540 340 H526 L526 178 Q526 82 300 82 Q74 82 74 178 L74 340 Z",
                        SketchToImageBrushes.FromRgb(0x45605B),
                        SketchToImageBrushes.Vertical((0f, 0xFF53736D), (1f, 0xFF334A46))),
                ],
            },
            new()
            {
                Brush = new Rect(96, 150, 412, 160),
                Shapes =
                [
                    new("M150 288 C100 250 96 206 146 186 C198 202 198 250 150 288 Z", SketchToImageBrushes.FromRgb(0x3D7A5C),
                        SketchToImageBrushes.Vertical((0f, 0xFF59A279), (1f, 0xFF2B5B44))),
                    new("M300 276 C236 232 232 172 300 148 C368 172 364 232 300 276 Z", SketchToImageBrushes.FromRgb(0x2D6B52),
                        SketchToImageBrushes.Vertical((0f, 0xFF479470), (1f, 0xFF204E3B))),
                    new("M456 292 C408 256 410 218 456 204 C504 218 506 256 456 292 Z", SketchToImageBrushes.FromRgb(0x4B8863),
                        SketchToImageBrushes.Vertical((0f, 0xFF6BB082), (1f, 0xFF326448))),
                ],
            },
            new()
            {
                Brush = new Rect(108, 272, 390, 72),
                Shapes =
                [
                    new("M112 340 L122 288 L178 288 L188 340 Z", SketchToImageBrushes.FromRgb(0xC96F4B),
                        SketchToImageBrushes.Horizontal((0f, 0xFFDF845D), (1f, 0xFFA25234))),
                    new("M264 340 L274 274 L326 274 L336 340 Z", SketchToImageBrushes.FromRgb(0xBA603F),
                        SketchToImageBrushes.Horizontal((0f, 0xFFD57550), (1f, 0xFF93462B))),
                    new("M420 340 L430 292 L482 292 L492 340 Z", SketchToImageBrushes.FromRgb(0xC96F4B),
                        SketchToImageBrushes.Horizontal((0f, 0xFFDF845D), (1f, 0xFFA25234))),
                ],
            },
            new()
            {
                Brush = new Rect(0, 340, 600, 60),
                Shapes =
                [
                    new("M0 340H600V400H0Z", SketchToImageBrushes.FromRgb(0xB9A58D),
                        SketchToImageBrushes.Vertical((0f, 0xFFCDB9A0), (1f, 0xFF937F69))),
                ],
            },
        };

        return new SketchToImageScene
        {
            Alt = "Sunlit botanical glasshouse with arched ironwork and potted ferns",
            Lines = lines,
            Regions = regions,
            Light = skylight,
        };
    }

    // ------------------------------------------------------------------ 4. Dusk Pavilion

    private static SketchToImageScene BuildPavilion()
    {
        var lanternLight = new Point(300f, 224f);
        var lines = new List<string>
        {
            "M0 264 L600 264",
            "M0 248 Q120 226 236 244 Q380 220 600 244",
            "M184 188 Q300 132 416 188 L394 198 L206 198 Z",
            "M208 164 Q300 116 392 164",
            "M228 198 L228 260",
            "M372 198 L372 260",
            "M264 198 L264 260",
            "M336 198 L336 260",
            "M204 260 L396 260 L404 268 L196 268 Z",
            Circle(new Point(300f, 222f), 10.0),
            Circle(new Point(156f, 294f), 8.0),
            Circle(new Point(436f, 304f), 7.0),
            "M44 0 Q72 86 58 176",
            "M78 0 Q104 92 86 190",
            "M112 0 Q130 78 118 156",
            "M192 292 L408 292",
            "M218 320 L382 320",
            "M246 348 L354 348",
        };

        var regions = new List<SketchToImageRegion>
        {
            new()
            {
                Brush = new Rect(0, 0, 600, 266),
                Shapes =
                [
                    new("M0 0H600V266H0Z", SketchToImageBrushes.FromRgb(0x52486C),
                        SketchToImageBrushes.Vertical((0f, 0xFF282644), (0.5f, 0xFF5C4B72), (0.85f, 0xFFBB7C78), (1f, 0xFFE6A984))),
                    new("M0 248 Q120 226 236 244 Q380 220 600 244 V266 H0 Z", SketchToImageBrushes.FromRgb(0x3B3452),
                        SketchToImageBrushes.Vertical((0f, 0xFF473E5F), (1f, 0xFF2B263C))),
                ],
            },
            new()
            {
                Brush = new Rect(0, 264, 600, 136),
                Shapes =
                [
                    new("M0 264H600V400H0Z", SketchToImageBrushes.FromRgb(0x33304A),
                        SketchToImageBrushes.Vertical((0f, 0xFF6B5066), (0.4f, 0xFF3A3554), (1f, 0xFF1A1B2E))),
                    new("M264 268 H336 L348 394 H252 Z", null,
                        SketchToImageBrushes.Vertical((0f, 0x90FFD592), (0.55f, 0x34FFB870), (1f, 0x00FFB870))),
                ],
            },
            new()
            {
                Brush = new Rect(180, 126, 242, 146),
                Shapes =
                [
                    new("M184 188 Q300 132 416 188 L394 198 L206 198 Z", SketchToImageBrushes.FromRgb(0x2C2634),
                        SketchToImageBrushes.Vertical((0f, 0xFF3E3548), (1f, 0xFF1E1924))),
                    new("M224 198 H376 V260 H224 Z", SketchToImageBrushes.FromRgb(0x523B38),
                        SketchToImageBrushes.Vertical((0f, 0xFF7B4D42), (1f, 0xFF3A292A))),
                    new("M204 260 L396 260 L404 268 L196 268 Z", SketchToImageBrushes.FromRgb(0x2A2330),
                        SketchToImageBrushes.Solid(0xFF231D28)),
                ],
            },
            new()
            {
                Brush = new Rect(140, 206, 314, 114),
                Shapes =
                [
                    new(Circle(new Point(300f, 222f), 11.0), SketchToImageBrushes.FromRgb(0xFFD58A),
                        SketchToImageBrushes.Radial(0xFFFFFCE0, 0xFFF5A94C)),
                    new(Circle(new Point(156f, 294f), 8.0), SketchToImageBrushes.FromRgb(0xFFCB7E),
                        SketchToImageBrushes.Radial(0xFFFFF8D6, 0xFFE89844)),
                    new(Circle(new Point(436f, 304f), 7.0), SketchToImageBrushes.FromRgb(0xFFCB7E),
                        SketchToImageBrushes.Radial(0xFFFFF8D6, 0xFFE89844)),
                ],
            },
        };

        return new SketchToImageScene
        {
            Alt = "Lakeside timber pavilion with warm floating lanterns at dusk",
            Lines = lines,
            Regions = regions,
            Light = lanternLight,
        };
    }

    // ------------------------------------------------------------------ Geometry Helpers

    private static string Polyline(Point[] points, bool close)
    {
        var builder = new StringBuilder();
        for (int i = 0; i < points.Length; i++)
        {
            builder.Append(i == 0 ? "M" : " L").Append(Num(points[i].X)).Append(' ').Append(Num(points[i].Y));
        }
        if (close)
        {
            builder.Append(" V400 H0 Z");
        }
        return builder.ToString();
    }

    private static string Circle(Point center, double radius)
        => $"M{Num(center.X - radius)} {Num(center.Y)} A{Num(radius)} {Num(radius)} 0 1 0 {Num(center.X + radius)} {Num(center.Y)} "
         + $"A{Num(radius)} {Num(radius)} 0 1 0 {Num(center.X - radius)} {Num(center.Y)} Z";

    /// <summary>A three-tier pine on a short trunk, symmetric about <paramref name="x"/>.</summary>
    private static string Pine(double x, double baseY, double height)
    {
        double top = baseY - height;
        double w = height * 0.38;
        (double Dx, double Y)[] right =
        [
            (w * 0.45, top + height * 0.33), (w * 0.22, top + height * 0.33), (w * 0.72, top + height * 0.64),
            (w * 0.45, top + height * 0.64), (w, baseY - height * 0.1), (w * 0.12, baseY - height * 0.1), (w * 0.12, baseY),
        ];
        var builder = new StringBuilder();
        builder.Append('M').Append(Num(x)).Append(' ').Append(Num(top));
        foreach (var (dx, y) in right)
        {
            builder.Append(" L").Append(Num(x + dx)).Append(' ').Append(Num(y));
        }
        for (int i = right.Length - 1; i >= 0; i--)
        {
            builder.Append(" L").Append(Num(x - right[i].Dx)).Append(' ').Append(Num(right[i].Y));
        }
        return builder.Append(" Z").ToString();
    }

    /// <summary>A snow cap hugging a peak whose slopes fall by <paramref name="left"/> and <paramref name="right"/> per unit.</summary>
    private static string Snow(double x, double y, double left, double right)
        => $"M{Num(x)} {Num(y)} L{Num(x + 13)} {Num(y + 13 * right)} L{Num(x + 7)} {Num(y + 13 * right + 4)} "
         + $"L{Num(x + 1)} {Num(y + 6)} L{Num(x - 6)} {Num(y + 12 * left + 3)} L{Num(x - 12)} {Num(y + 12 * left)} Z";

    private static string Num(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
