using System;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Fast, deterministic, NativeAOT-safe procedural OKLCH artwork painter for <see cref="ImageGenerationSimulation"/>.
/// Renders rich editorial scenes directly into opaque BGRA pixel buffers (mountain lake at golden hour, neon rain
/// cityscape, sunlit ceramic studio, architectural concrete courtyard, botanical conservatory / reading nook, and
/// atmospheric coastal horizon) so every prompt and seed produces distinct, visually compelling artwork in ~1–2 ms.
/// </summary>
public static class ImageGenerationArtwork
{
    private enum SceneKind
    {
        MountainLake,
        NeonCity,
        CeramicStudio,
        ConcreteCourtyard,
        BotanicalNook,
        AtmosphericHorizon,
    }

    /// <summary>Paints a deterministic opaque BGRA image (<paramref name="width"/> × <paramref name="height"/> × 4).</summary>
    public static byte[] Paint(string prompt, uint seed, int width, int height)
    {
        width = Math.Max(1, width);
        height = Math.Max(1, height);
        var bgra = new byte[width * height * 4];
        SceneKind scene = ClassifyScene(prompt, seed);

        // Derive harmonious OKLCH palette per scene + seed variation
        float hueShift = (HashFloat(seed, 1) - 0.5f) * 34f;
        float lightShift = (HashFloat(seed, 2) - 0.5f) * 0.06f;

        Color skyTop, skyMid, horizon, sunColor, midTone, darkTone, accentTone;
        switch (scene)
        {
            case SceneKind.MountainLake:
                skyTop = Oklch.ToColor(0.32 + lightShift, 0.085, 255 + hueShift);
                skyMid = Oklch.ToColor(0.62 + lightShift, 0.115, 45 + hueShift * 0.7);
                horizon = Oklch.ToColor(0.86 + lightShift * 0.5, 0.115, 68 + hueShift * 0.5);
                sunColor = Oklch.ToColor(0.96, 0.065, 82 + hueShift * 0.3);
                midTone = Oklch.ToColor(0.36 + lightShift, 0.055, 225 + hueShift * 0.6);
                darkTone = Oklch.ToColor(0.20, 0.042, 165 + hueShift * 0.4);
                accentTone = Oklch.ToColor(0.76, 0.12, 52 + hueShift * 0.5);
                break;

            case SceneKind.NeonCity:
                skyTop = Oklch.ToColor(0.14 + lightShift * 0.4, 0.055, 278 + hueShift);
                skyMid = Oklch.ToColor(0.22 + lightShift * 0.5, 0.085, 295 + hueShift);
                horizon = Oklch.ToColor(0.34, 0.13, 330 + hueShift * 0.8);
                sunColor = Oklch.ToColor(0.82, 0.19, 198 + hueShift);
                midTone = Oklch.ToColor(0.19, 0.045, 260 + hueShift * 0.5);
                darkTone = Oklch.ToColor(0.12, 0.032, 265);
                accentTone = Oklch.ToColor(0.74, 0.22, 350 + hueShift);
                break;

            case SceneKind.CeramicStudio:
                skyTop = Oklch.ToColor(0.87 + lightShift, 0.025, 72 + hueShift * 0.6);
                skyMid = Oklch.ToColor(0.92 + lightShift * 0.5, 0.032, 78 + hueShift * 0.5);
                horizon = Oklch.ToColor(0.76, 0.045, 62 + hueShift * 0.5);
                sunColor = Oklch.ToColor(0.98, 0.035, 85);
                midTone = Oklch.ToColor(0.58 + lightShift, 0.095, 42 + hueShift);
                darkTone = Oklch.ToColor(0.34, 0.065, 38 + hueShift);
                accentTone = Oklch.ToColor(0.72, 0.075, 58 + hueShift);
                break;

            case SceneKind.ConcreteCourtyard:
                skyTop = Oklch.ToColor(0.68 + lightShift, 0.078, 232 + hueShift * 0.6);
                skyMid = Oklch.ToColor(0.82 + lightShift * 0.5, 0.048, 224 + hueShift * 0.5);
                horizon = Oklch.ToColor(0.86, 0.028, 82 + hueShift * 0.4);
                sunColor = Oklch.ToColor(0.97, 0.035, 88);
                midTone = Oklch.ToColor(0.66, 0.015, 78);
                darkTone = Oklch.ToColor(0.36, 0.018, 245 + hueShift * 0.3);
                accentTone = Oklch.ToColor(0.88, 0.042, 76);
                break;

            case SceneKind.BotanicalNook:
                skyTop = Oklch.ToColor(0.86 + lightShift, 0.042, 348 + hueShift * 0.6);
                skyMid = Oklch.ToColor(0.91 + lightShift * 0.5, 0.038, 65 + hueShift * 0.5);
                horizon = Oklch.ToColor(0.82, 0.048, 88 + hueShift * 0.4);
                sunColor = Oklch.ToColor(0.97, 0.045, 92);
                midTone = Oklch.ToColor(0.54 + lightShift, 0.105, 148 + hueShift * 0.6);
                darkTone = Oklch.ToColor(0.32, 0.075, 152 + hueShift * 0.5);
                accentTone = Oklch.ToColor(0.78, 0.085, 25 + hueShift * 0.5);
                break;

            default:
                skyTop = Oklch.ToColor(0.28 + lightShift, 0.095, 258 + hueShift);
                skyMid = Oklch.ToColor(0.56 + lightShift, 0.135, 312 + hueShift);
                horizon = Oklch.ToColor(0.82, 0.125, 36 + hueShift);
                sunColor = Oklch.ToColor(0.96, 0.075, 74);
                midTone = Oklch.ToColor(0.34, 0.072, 268 + hueShift);
                darkTone = Oklch.ToColor(0.18, 0.052, 252 + hueShift);
                accentTone = Oklch.ToColor(0.74, 0.145, 20 + hueShift);
                break;
        }

        // Seeded focal geometry parameters
        float sunX = 0.24f + HashFloat(seed, 3) * 0.52f;
        float sunY = scene == SceneKind.CeramicStudio ? 0.22f + HashFloat(seed, 4) * 0.14f : 0.26f + HashFloat(seed, 4) * 0.24f;
        float sunR = 0.14f + HashFloat(seed, 5) * 0.12f;
        float horizonY = scene switch
        {
            SceneKind.MountainLake => 0.58f + (HashFloat(seed, 6) - 0.5f) * 0.08f,
            SceneKind.NeonCity => 0.62f + (HashFloat(seed, 6) - 0.5f) * 0.06f,
            SceneKind.CeramicStudio => 0.70f + (HashFloat(seed, 6) - 0.5f) * 0.05f,
            SceneKind.ConcreteCourtyard => 0.66f + (HashFloat(seed, 6) - 0.5f) * 0.06f,
            SceneKind.BotanicalNook => 0.72f + (HashFloat(seed, 6) - 0.5f) * 0.05f,
            _ => 0.60f + (HashFloat(seed, 6) - 0.5f) * 0.08f,
        };
        float phase1 = HashFloat(seed, 7) * MathF.Tau;
        float phase2 = HashFloat(seed, 8) * MathF.Tau;
        float phase3 = HashFloat(seed, 9) * MathF.Tau;
        float aspect = (float)width / height;

        // Precompute per-column ridge / skyline / silhouette curves (fast O(width) instead of O(width*height))
        var ridge1 = new float[width];
        var ridge2 = new float[width];
        var ridge3 = new float[width];
        var windowGlow = scene == SceneKind.NeonCity ? new float[width] : null;

        for (int x = 0; x < width; x++)
        {
            float u = (x + 0.5f) / width;
            if (scene == SceneKind.NeonCity)
            {
                // Stepped skyline silhouettes
                int b1 = (int)(u * 11f + phase1 * 0.5f);
                int b2 = (int)(u * 17f + phase2 * 0.5f);
                ridge1[x] = horizonY - 0.14f - HashFloat(seed ^ 0xA1u, b1) * 0.28f;
                ridge2[x] = horizonY - 0.06f - HashFloat(seed ^ 0xB2u, b2) * 0.20f;
                ridge3[x] = horizonY + 0.01f;
                windowGlow![x] = HashFloat(seed ^ 0xC3u, b2);
            }
            else if (scene == SceneKind.ConcreteCourtyard)
            {
                // Sharp architectural geometric planes & diagonal light beam
                float wallLeft = 0.28f + HashFloat(seed, 10) * 0.12f;
                float wallRight = 0.68f + HashFloat(seed, 11) * 0.10f;
                ridge1[x] = u < wallLeft ? 0.18f + u * 0.22f : (u > wallRight ? 0.24f + (1f - u) * 0.3f : horizonY - 0.06f);
                ridge2[x] = horizonY - 0.02f - 0.18f * MathF.Max(0f, 1f - MathF.Abs(u - 0.5f) * 3.2f);
                ridge3[x] = horizonY + (u - 0.5f) * 0.10f;
            }
            else
            {
                // Smooth layered organic ridgelines (mountains, mist, pines, foliage)
                float m1 = MathF.Sin(u * 4.4f + phase1) * 0.095f
                    + MathF.Sin(u * 9.6f + phase2) * 0.038f
                    + MathF.Sin(u * 21.0f + phase3) * 0.012f;
                float m2 = MathF.Sin(u * 5.8f + phase2 + 1.1f) * 0.068f
                    + MathF.Sin(u * 13.5f + phase3) * 0.024f;
                float m3 = MathF.Sin(u * 7.2f + phase3 + 2.4f) * 0.036f
                    + MathF.Sin(u * 38.0f + phase1) * 0.009f; // pine / botanical micro-crest
                ridge1[x] = horizonY - 0.14f - m1;
                ridge2[x] = horizonY - 0.065f - m2;
                ridge3[x] = horizonY - 0.012f - m3;
            }
        }

        float invW = 1f / width;
        float invH = 1f / height;
        float grainAmp = width > 400 ? 0.014f : 0.020f; // Finer grain when upscaled 2x!

        for (int y = 0; y < height; y++)
        {
            float v = (y + 0.5f) * invH;
            float skyT = Math.Clamp(v / MathF.Max(0.25f, horizonY), 0f, 1f);
            Color rowSky = skyT < 0.52f
                ? LerpColor(skyTop, skyMid, skyT / 0.52f)
                : LerpColor(skyMid, horizon, (skyT - 0.52f) / 0.48f);

            int rowOffset = y * width * 4;
            uint rowHash = (uint)y * 374761393u ^ seed;

            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) * invW;
                float r = rowSky.R;
                float g = rowSky.G;
                float b = rowSky.B;

                // Sun / studio key-light radial glow
                float dx = (u - sunX) * aspect;
                float dy = v - sunY;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                float halo = MathF.Exp(-dist / (sunR * 1.45f));
                float core = MathF.Exp(-(dist * dist) / (sunR * sunR * 0.18f));
                float glowMix = Math.Clamp(halo * 0.46f + core * 0.78f, 0f, 0.95f);
                r = Lerp(r, sunColor.R, glowMix);
                g = Lerp(g, sunColor.G, glowMix);
                b = Lerp(b, sunColor.B, glowMix);

                if (scene == SceneKind.CeramicStudio)
                {
                    PaintCeramicStillLife(u, v, aspect, horizonY, seed, sunX, sunColor, midTone, darkTone, accentTone, ref r, ref g, ref b);
                }
                else if (scene == SceneKind.BotanicalNook)
                {
                    PaintBotanicalNook(u, v, aspect, horizonY, seed, sunX, sunColor, midTone, darkTone, accentTone, ref r, ref g, ref b);
                }
                else if (scene == SceneKind.ConcreteCourtyard)
                {
                    PaintArchitecturalCourtyard(u, v, horizonY, ridge1[x], ridge2[x], sunX, sunColor, midTone, darkTone, accentTone, ref r, ref g, ref b);
                }
                else if (scene == SceneKind.NeonCity)
                {
                    PaintNeonCityPixel(u, v, horizonY, ridge1[x], ridge2[x], windowGlow![x], seed, sunColor, midTone, darkTone, accentTone, ref r, ref g, ref b);
                }
                else
                {
                    // Mountain lake / Atmospheric horizon with mist & water reflection
                    if (v < horizonY)
                    {
                        if (v >= ridge1[x])
                        {
                            float depth = Math.Clamp((v - ridge1[x]) / 0.16f, 0f, 1f);
                            Color m1Col = LerpColor(midTone, horizon, 0.42f - depth * 0.16f);
                            r = Lerp(r, m1Col.R, 0.88f);
                            g = Lerp(g, m1Col.G, 0.88f);
                            b = Lerp(b, m1Col.B, 0.88f);
                        }
                        if (v >= ridge2[x])
                        {
                            float mist = Math.Clamp(1f - (horizonY - v) * 8f, 0f, 0.55f);
                            Color m2Col = LerpColor(darkTone, midTone, 0.35f + mist * 0.45f);
                            r = m2Col.R;
                            g = m2Col.G;
                            b = m2Col.B;
                        }
                        if (v >= ridge3[x])
                        {
                            r = Lerp(r, darkTone.R, 0.92f);
                            g = Lerp(g, darkTone.G, 0.92f);
                            b = Lerp(b, darkTone.B, 0.92f);
                        }
                        // Soft horizon mist veil
                        float mistBand = MathF.Exp(-MathF.Pow((horizonY - v) / 0.055f, 2f));
                        r = Lerp(r, horizon.R, mistBand * 0.36f);
                        g = Lerp(g, horizon.G, mistBand * 0.36f);
                        b = Lerp(b, horizon.B, mistBand * 0.36f);
                    }
                    else
                    {
                        // Calm lake reflection with shimmer ripples
                        float wy = (v - horizonY) / MathF.Max(0.08f, 1f - horizonY);
                        float ripple = MathF.Sin(wy * 58f + u * 14f + phase1) * 0.015f;
                        Color waterBase = LerpColor(horizon, skyTop, Math.Clamp(wy * 0.75f + 0.12f, 0f, 1f));
                        r = waterBase.R * 0.86f;
                        g = waterBase.G * 0.86f;
                        b = waterBase.B * 0.89f;

                        // Reflected mountain shadow near far shore
                        float reflEdge = horizonY + (horizonY - ridge2[x]) * 0.65f;
                        if (v < reflEdge)
                        {
                            r = Lerp(r, darkTone.R, 0.45f * (1f - wy));
                            g = Lerp(g, darkTone.G, 0.45f * (1f - wy));
                            b = Lerp(b, darkTone.B, 0.45f * (1f - wy));
                        }

                        // Golden sun reflection column across water ripples
                        float colSpread = 0.045f + wy * 0.14f;
                        float colGlow = MathF.Exp(-MathF.Pow((u - sunX + ripple) / colSpread, 2f));
                        float sparkle = 0.72f + 0.28f * MathF.Sin(wy * 95f + phase2);
                        float reflMix = Math.Clamp(colGlow * sparkle * (0.78f - wy * 0.32f), 0f, 0.9f);
                        r = Lerp(r, sunColor.R, reflMix);
                        g = Lerp(g, sunColor.G, reflMix);
                        b = Lerp(b, sunColor.B, reflMix);
                    }
                }

                // Subtle soft vignette + deterministic photographic film grain
                float vx = (u - 0.5f) * 2f;
                float vy = (v - 0.5f) * 2f;
                float vig = 1f - (vx * vx + vy * vy) * 0.12f;
                float grain = (FastNoise(rowHash ^ (uint)x * 668265263u) - 0.5f) * grainAmp;

                int idx = rowOffset + x * 4;
                bgra[idx] = ToByte(b * vig + grain);
                bgra[idx + 1] = ToByte(g * vig + grain);
                bgra[idx + 2] = ToByte(r * vig + grain);
                bgra[idx + 3] = 255;
            }
        }

        return bgra;
    }

    private static void PaintCeramicStillLife(
        float u,
        float v,
        float aspect,
        float tableY,
        uint seed,
        float lightX,
        Color lightColor,
        Color ceramicMain,
        Color ceramicShadow,
        Color warmSurface,
        ref float r,
        ref float g,
        ref float b)
    {
        // Soft sunlit window shafts on studio wall
        float shaft = MathF.Sin((u * 1.6f + v * 0.7f - lightX) * 6.5f);
        if (shaft > 0.2f && v < tableY)
        {
            float m = (shaft - 0.2f) * 0.14f;
            r = Lerp(r, lightColor.R, m);
            g = Lerp(g, lightColor.G, m);
            b = Lerp(b, lightColor.B, m);
        }

        // Table / windowsill plane
        if (v >= tableY)
        {
            float dt = (v - tableY) / MathF.Max(0.05f, 1f - tableY);
            Color surf = LerpColor(warmSurface, ceramicShadow, dt * 0.28f);
            r = surf.R;
            g = surf.G;
            b = surf.B;
        }

        // Ceramic vessel / cup silhouette centered near (cx, tableY)
        float cx = 0.46f + (HashFloat(seed, 12) - 0.5f) * 0.14f;
        float topY = tableY - 0.42f;
        float botY = tableY + 0.04f;

        // Cast shadow across table
        if (v >= tableY - 0.01f)
        {
            float sx = (u - (cx + (cx - lightX) * 0.42f)) * aspect;
            float sy = (v - (tableY + 0.03f)) * 4.5f;
            float sh = MathF.Exp(-(sx * sx * 12f + sy * sy * 8f));
            r = Lerp(r, ceramicShadow.R, sh * 0.42f);
            g = Lerp(g, ceramicShadow.G, sh * 0.42f);
            b = Lerp(b, ceramicShadow.B, sh * 0.42f);
        }

        if (v >= topY && v <= botY)
        {
            float t = (v - topY) / (botY - topY); // 0 top neck -> 1 base
            // Sculpted minimalist vase profile
            float halfW = (0.075f + MathF.Sin(t * MathF.PI * 0.92f) * 0.115f - (t < 0.2f ? (0.2f - t) * 0.12f : 0f)) / MathF.Max(0.65f, aspect);
            float dx = u - cx;
            if (MathF.Abs(dx) <= halfW)
            {
                float nx = dx / MathF.Max(0.001f, halfW); // -1..1 normal across cylinder
                float lightDir = lightX < cx ? -0.68f : 0.68f;
                float lambert = Math.Clamp(0.54f + nx * lightDir * 0.55f + (1f - t) * 0.12f, 0f, 1f);
                float spec = MathF.Pow(Math.Clamp(1f - MathF.Abs(nx - lightDir * 0.55f) * 2.4f, 0f, 1f), 6f) * 0.45f;
                Color body = LerpColor(ceramicShadow, ceramicMain, lambert);
                r = Lerp(body.R, lightColor.R, spec);
                g = Lerp(body.G, lightColor.G, spec);
                b = Lerp(body.B, lightColor.B, spec);
            }
        }
    }

    private static void PaintBotanicalNook(
        float u,
        float v,
        float aspect,
        float floorY,
        uint seed,
        float sunX,
        Color lightColor,
        Color leafMid,
        Color leafDark,
        Color archWall,
        ref float r,
        ref float g,
        ref float b)
    {
        // Arched window cutout in center
        float archCx = 0.5f + (HashFloat(seed, 14) - 0.5f) * 0.08f;
        float archHalfW = 0.25f / MathF.Max(0.8f, aspect * 0.85f);
        float archSpringY = 0.34f;
        bool inArch = MathF.Abs(u - archCx) < archHalfW && v < floorY && (v >= archSpringY ||
            MathF.Pow((u - archCx) / archHalfW, 2f) + MathF.Pow((v - archSpringY) / (archHalfW * aspect), 2f) <= 1f);

        if (!inArch)
        {
            float wallGrad = Math.Clamp(v * 0.6f + MathF.Abs(u - sunX) * 0.3f, 0f, 1f);
            Color wall = LerpColor(archWall, leafDark, wallGrad * 0.22f);
            r = wall.R;
            g = wall.G;
            b = wall.B;
        }
        else
        {
            // Soft sunlit glow inside the arched window
            float glow = 1f - MathF.Abs(u - archCx) / archHalfW;
            r = Lerp(r, lightColor.R, glow * 0.32f);
            g = Lerp(g, lightColor.G, glow * 0.32f);
            b = Lerp(b, lightColor.B, glow * 0.32f);
        }

        // Botanical fronds curving up from bottom-right / bottom-left
        float px = archCx + archHalfW * 0.72f;
        float dx = (u - px) * aspect;
        float dy = v - floorY;
        float angle = MathF.Atan2(dy, dx);
        float rad = MathF.Sqrt(dx * dx + dy * dy);
        float frond = MathF.Sin(angle * 7f + seed * 0.1f) * 0.08f + 0.22f;
        if (dy < 0.06f && rad < frond && MathF.Sin(angle * 14f + rad * 18f) > -0.15f)
        {
            float shade = Math.Clamp(rad / frond, 0f, 1f);
            Color leaf = LerpColor(leafDark, leafMid, shade);
            r = leaf.R;
            g = leaf.G;
            b = leaf.B;
        }
    }

    private static void PaintArchitecturalCourtyard(
        float u,
        float v,
        float floorY,
        float wallA,
        float wallB,
        float sunX,
        Color lightColor,
        Color concreteMid,
        Color concreteShadow,
        Color concreteLit,
        ref float r,
        ref float g,
        ref float b)
    {
        if (v >= wallA)
        {
            bool lit = u < 0.52f + (v - 0.3f) * 0.45f;
            Color plane = lit ? concreteLit : concreteMid;
            r = plane.R;
            g = plane.G;
            b = plane.B;
        }
        if (v >= wallB && u > 0.24f && u < 0.78f)
        {
            float shadowCut = u * 0.85f + v * 0.55f;
            Color plane = shadowCut > (0.68f + (sunX - 0.5f) * 0.25f) ? concreteShadow : concreteMid;
            r = Lerp(r, plane.R, 0.9f);
            g = Lerp(g, plane.G, 0.9f);
            b = Lerp(b, plane.B, 0.9f);
        }
        if (v >= floorY)
        {
            float t = (v - floorY) / MathF.Max(0.05f, 1f - floorY);
            bool sunPatch = MathF.Abs((u - 0.48f) - t * 0.22f) < 0.18f;
            Color ground = sunPatch ? LerpColor(concreteLit, lightColor, 0.35f) : LerpColor(concreteMid, concreteShadow, 0.55f);
            r = ground.R;
            g = ground.G;
            b = ground.B;
        }
    }

    private static void PaintNeonCityPixel(
        float u,
        float v,
        float streetY,
        float bldgFar,
        float bldgNear,
        float bldgGlow,
        uint seed,
        Color cyanNeon,
        Color bldgMid,
        Color bldgDark,
        Color magentaNeon,
        ref float r,
        ref float g,
        ref float b)
    {
        if (v < streetY)
        {
            if (v >= bldgFar)
            {
                r = Lerp(r, bldgMid.R, 0.88f);
                g = Lerp(g, bldgMid.G, 0.88f);
                b = Lerp(b, bldgMid.B, 0.88f);
            }
            if (v >= bldgNear)
            {
                r = bldgDark.R;
                g = bldgDark.G;
                b = bldgDark.B;

                // Illuminated neon signage / window grid
                float gx = (u * 54f) % 1f;
                float gy = (v * 38f) % 1f;
                if (gx > 0.22f && gx < 0.74f && gy > 0.28f && gy < 0.68f)
                {
                    uint cellHash = ((uint)(u * 54f) * 2654435761u) ^ ((uint)(v * 38f) * 2246822519u) ^ seed;
                    if ((cellHash & 7u) == 0u)
                    {
                        Color neon = (cellHash & 8u) == 0u ? cyanNeon : magentaNeon;
                        r = Lerp(r, neon.R, 0.88f);
                        g = Lerp(g, neon.G, 0.88f);
                        b = Lerp(b, neon.B, 0.88f);
                    }
                }
            }
        }
        else
        {
            // Wet asphalt street with vertical blurred neon streaks
            float dy = (v - streetY) / MathF.Max(0.05f, 1f - streetY);
            float streak = 0.5f + 0.5f * MathF.Sin(u * 26f + bldgGlow * 12f);
            Color neonRefl = bldgGlow > 0.5f ? cyanNeon : magentaNeon;
            float wetMix = Math.Clamp(streak * (0.48f - dy * 0.22f), 0f, 0.65f);
            r = Lerp(bldgDark.R * 0.85f, neonRefl.R, wetMix);
            g = Lerp(bldgDark.G * 0.85f, neonRefl.G, wetMix);
            b = Lerp(bldgDark.B * 0.95f, neonRefl.B, wetMix);
        }
    }

    private static SceneKind ClassifyScene(string prompt, uint seed)
    {
        if (!string.IsNullOrWhiteSpace(prompt))
        {
            if (ContainsAny(prompt, "neon", "cyber", "night", "rain", "street", "city", "tokyo"))
                return SceneKind.NeonCity;
            if (ContainsAny(prompt, "ceramic", "vase", "coffee", "cup", "studio", "pottery", "still"))
                return SceneKind.CeramicStudio;
            if (ContainsAny(prompt, "concrete", "courtyard", "architect", "geometric", "brutalist", "minimal"))
                return SceneKind.ConcreteCourtyard;
            if (ContainsAny(prompt, "conservatory", "botanical", "plant", "nook", "pastel", "arched", "window", "garden"))
                return SceneKind.BotanicalNook;
            if (ContainsAny(prompt, "lake", "mountain", "pine", "golden", "mist", "forest", "valley", "sunset"))
                return SceneKind.MountainLake;
        }
        return (SceneKind)(seed % 6u);
    }

    private static bool ContainsAny(string text, params ReadOnlySpan<string> keywords)
    {
        foreach (string kw in keywords)
        {
            if (text.Contains(kw, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static float HashFloat(uint seed, int salt)
    {
        unchecked
        {
            uint h = seed ^ ((uint)salt * 2654435761u);
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return (h & 0xFFFFu) / 65535f;
        }
    }

    private static float FastNoise(uint h)
    {
        unchecked
        {
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return (h & 0xFFu) / 255f;
        }
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;

    private static Color LerpColor(Color a, Color b, float t)
        => new(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, 1f);

    private static byte ToByte(float v) => (byte)Math.Clamp((int)(v * 255f + 0.5f), 0, 255);
}
