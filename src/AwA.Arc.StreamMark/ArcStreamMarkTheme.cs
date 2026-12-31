using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwAUI.UI;

namespace StreamMark.AwAUI.Themes;

/// <summary>
/// Arc 设计系统与 <see cref="StreamMarkTheme"/> / <see cref="StreamMarkThemeScope"/> 的桥接扩展。
/// 所有 StreamMark 核心类型已迁移至 <c>AwAUI.Markdown</c>；本程序集仅保留与 <see cref="ArcTheme"/> 联动的扩展方法。
/// </summary>
public static class ArcStreamMarkThemeExtensions
{
    private static readonly ConditionalWeakTable<ArcDesignTokens, ConcurrentDictionary<ArcThemeCacheKey, StreamMarkTheme>> s_arcCache = new();
    private static int s_ambientRegistered;

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void RegisterAmbientThemeResolver()
    {
        if (Interlocked.Exchange(ref s_ambientRegistered, 1) != 0)
        {
            return;
        }
        var previous = StreamMarkThemeScope.AmbientThemeResolver;
        StreamMarkThemeScope.AmbientThemeResolver = (root, fontSize, leading, blockSpacing, sans, mono) =>
        {
            if (string.Equals(AppTheme.Current, "shadcn", StringComparison.Ordinal))
            {
                return previous?.Invoke(root, fontSize, leading, blockSpacing, sans, mono);
            }
            return StreamMarkTheme.FromArcTheme(fontSize, leading, blockSpacing, sans, mono);
        };
    }

    extension(StreamMarkTheme)
    {
        /// <summary>按 <see cref="ArcAppearance"/> 返回默认主题预设。</summary>
        public static StreamMarkTheme ForAppearance(ArcAppearance appearance) =>
            appearance == ArcAppearance.Dark ? StreamMarkTheme.Dark : StreamMarkTheme.Light;

        /// <summary>
        /// 从当前全局 <see cref="ArcTheme.Tokens"/> 构造（并按令牌缓存）StreamMark 主题。
        /// 在 AwAUI 组件的 <c>Build()</c> 中调用时会自动订阅 <see cref="ArcThemeManager.Tokens"/> 响应式更新。
        /// </summary>
        public static StreamMarkTheme FromArcTheme(
            double fontSize = 14,
            double leading = 1.6,
            double blockSpacing = 12,
            IReadOnlyList<string>? fontFamilies = null,
            IReadOnlyList<string>? monospaceFontFamilies = null) =>
            StreamMarkTheme.FromArcTokens(ArcThemeManager.Tokens, fontSize, leading, blockSpacing, fontFamilies, monospaceFontFamilies);

        /// <summary>从指定 <see cref="ArcThemeState"/> 构造 StreamMark 主题。</summary>
        public static StreamMarkTheme FromArcState(
            ArcThemeState state,
            double fontSize = 14,
            double leading = 1.6,
            double blockSpacing = 12,
            IReadOnlyList<string>? fontFamilies = null,
            IReadOnlyList<string>? monospaceFontFamilies = null)
        {
            ArgumentNullException.ThrowIfNull(state);
            return StreamMarkTheme.FromArcTokens(state.ResolveTokens(), fontSize, leading, blockSpacing, fontFamilies, monospaceFontFamilies);
        }

        /// <summary>从 <see cref="ArcDesignTokens"/> 构造（并缓存）与 Arc 设计系统联动的 StreamMark 主题。</summary>
        public static StreamMarkTheme FromArcTokens(
            ArcDesignTokens tokens,
            double fontSize = 14,
            double leading = 1.6,
            double blockSpacing = 12,
            IReadOnlyList<string>? fontFamilies = null,
            IReadOnlyList<string>? monospaceFontFamilies = null)
        {
            ArgumentNullException.ThrowIfNull(tokens);
            var sans = fontFamilies ?? StreamMarkTheme.DefaultSansFontFamilies;
            var mono = monospaceFontFamilies ?? StreamMarkTheme.DefaultMonospaceFontFamilies;
            var table = s_arcCache.GetOrCreateValue(tokens);
            var key = new ArcThemeCacheKey(fontSize, leading, blockSpacing, sans, mono);
            if (table.TryGetValue(key, out var cached))
            {
                return cached;
            }

            var radius = (float)Math.Clamp(tokens.RadiusControl * 0.5, 0, 12);
            var theme = new StreamMarkTheme
            {
                IsDark = tokens.IsDark,
                Foreground = tokens.Foreground,
                SecondaryForeground = tokens.TextSecondary,
                LinkForeground = tokens.AccentStrong,
                SelectionBackground = tokens.AccentSubtle,
                CodeBackground = tokens.Surface,
                CodeBorder = tokens.Border,
                InlineCodeBackground = tokens.SurfaceMuted,
                InlineCodeForeground = tokens.Foreground,
                ListMarkerForeground = tokens.TextMuted,
                MarkBackground = tokens.WarningSubtle,
                SearchHighlightBackground = tokens.WarningSubtle,
                SearchCurrentBackground = tokens.Warning,
                QuoteBorder = tokens.BorderStrong,
                TableBorder = tokens.Border,
                TableHeaderBackground = tokens.SurfaceMuted,
                HoverBackground = tokens.SurfaceMuted,
                FontFamilies = sans,
                MonospaceFontFamilies = mono,
                FontSize = fontSize,
                Leading = leading,
                BlockSpacing = blockSpacing,
                CornerRadius = radius,
            };

            if (table.Count < 32)
            {
                table.TryAdd(key, theme);
            }
            return theme;
        }

        /// <summary>
        /// 订阅 <see cref="ArcThemeManager.Changed"/>，每当全局 <see cref="ArcTheme"/> 变更时推送最新的 <see cref="StreamMarkTheme"/>。
        /// </summary>
        public static IDisposable BindToArcTheme(
            Action<StreamMarkTheme> onThemeChanged,
            bool invokeImmediately = true,
            double fontSize = 14,
            double leading = 1.6,
            double blockSpacing = 12,
            IReadOnlyList<string>? fontFamilies = null,
            IReadOnlyList<string>? monospaceFontFamilies = null)
        {
            ArgumentNullException.ThrowIfNull(onThemeChanged);
            Action<ArcThemeState> handler = state =>
                onThemeChanged(StreamMarkTheme.FromArcState(state, fontSize, leading, blockSpacing, fontFamilies, monospaceFontFamilies));
            ArcThemeManager.Changed += handler;
            if (invokeImmediately)
            {
                handler(ArcThemeManager.Peek());
            }
            return new ArcThemeSubscription(handler);
        }
    }

    private readonly record struct ArcThemeCacheKey(
        double FontSize,
        double Leading,
        double BlockSpacing,
        IReadOnlyList<string> FontFamilies,
        IReadOnlyList<string> MonospaceFontFamilies);

    private sealed class ArcThemeSubscription(Action<ArcThemeState> handler) : IDisposable
    {
        private Action<ArcThemeState>? _handler = handler;

        public void Dispose()
        {
            var h = Interlocked.Exchange(ref _handler, null);
            if (h is not null)
            {
                ArcThemeManager.Changed -= h;
            }
        }
    }
}
