using System;
using AwAUI;

namespace AwA.Arc;

/// <summary>Enables the AwA.Arc design system theme on any AwAUI <see cref="AppBuilder{TSelf}"/> (Desktop, Browser, iOS, Android, HarmonyOS).</summary>
public static class ArcAppBuilderExtensions
{
    /// <summary>
    /// Registers AwA.Arc styles, declares Arc as the active <see cref="AwAUI.UI.AppTheme"/> so the default Fluent theme is not applied,
    /// and attaches <see cref="ArcTheme"/> to each created <see cref="AwAUI.UI.UIHost"/> root.
    /// <code>
    /// AwAppBuilder.Create().UseArcTheme().Run&lt;MainPage&gt;(args);
    /// </code>
    /// </summary>
    public static TSelf UseArcTheme<TSelf>(this AppBuilder<TSelf> builder) where TSelf : AppBuilder<TSelf>
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArcTheme.Register();
        return builder.ConfigureHost(static host => ArcTheme.Attach(host.Root));
    }

    /// <summary>
    /// Registers and configures <see cref="ArcTheme"/>, declares Arc as the active <see cref="AwAUI.UI.AppTheme"/>,
    /// and attaches it to each created <see cref="AwAUI.UI.UIHost"/> root.
    /// <code>
    /// AwAppBuilder.Create().UseArcTheme(t => t.Dark()).Run&lt;MainPage&gt;(args);
    /// </code>
    /// </summary>
    public static TSelf UseArcTheme<TSelf>(this AppBuilder<TSelf> builder, Action<ArcThemeBuilder> configure) where TSelf : AppBuilder<TSelf>
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(configure);
        ArcTheme.Register();
        ArcTheme.Apply(configure);
        return builder.ConfigureHost(static host => ArcTheme.Attach(host.Root));
    }
}
