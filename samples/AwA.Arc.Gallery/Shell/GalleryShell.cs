using System;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Root shell replicating ArcGallery's exact layout:
/// GalleryTopBar over either full-width Home / Components Atlas views, or the 280px GallerySidebar
/// beside GalleryPageView (with its sticky right "On this page" TOC), plus global ToastStack.
/// </summary>
public sealed partial class GalleryShell : Component
{
    private readonly State<GalleryRoute> _route = new(GalleryRoute.Home);
    private readonly State<bool> _navigationOpen = new(false);
    private readonly ToastStore _toasts = new();
    private bool _hasNavigated;
    private readonly Action<GalleryRoute> _onNavigate;
    private readonly Action<GalleryEntry> _onSelectEntry;
    private readonly Action _onFocusSearch;

    public GalleryShell()
    {
        _onNavigate = Navigate;
        _onSelectEntry = selected => Navigate(selected.IsDoc
            ? GalleryRoute.ForDoc(selected.Slug)
            : GalleryRoute.ForComponent(selected.Slug));
        _onFocusSearch = () =>
        {
            if (_route.Peek().Kind is GalleryRouteKind.Home or GalleryRouteKind.ComponentsIndex)
            {
                Navigate(GalleryRoute.ForComponent("button"));
            }
        };
    }

    public string? InitialPage { get; set; }
    public bool InitialDark { get; set; }

    protected override void OnMount()
    {
        if (Root is { } root)
        {
            ArcTheme.Attach(root);
            if (InitialDark && ArcThemeManager.Peek().Appearance != ArcAppearance.Dark)
            {
                ArcTheme.Apply(t => t.Dark(true));
            }
        }
    }

    protected override void OnUnmount()
    {
        _toasts.Clear();
    }

    protected override Node Build()
    {
        var stateRoute = _route.Value;
        var route = _hasNavigated ? stateRoute : ResolveInitialRoute();

        Node body;
        GalleryEntry? aiEntry = null;

        if (route.Kind == GalleryRouteKind.Home)
        {
            body = new GalleryHomeView
            {
                Toasts = _toasts,
                OnNavigate = _onNavigate,
            };
        }
        else if (route.Kind == GalleryRouteKind.ComponentsIndex)
        {
            body = new GalleryComponentsView
            {
                OnNavigate = _onNavigate,
            };
        }
        else
        {
            var entry = GalleryCatalog.FindBySlug(route.Slug)
                        ?? (route.Kind == GalleryRouteKind.Docs ? GalleryCatalog.Docs[0] : GalleryCatalog.AllComponents[0]);

            if (entry.CategoryCode == "Special.Ai") aiEntry = entry;
            body = new Div
            {
                Class = "flex flex-1 min-h-0 w-full overflow-hidden",
                Children =
                [
                    new GallerySidebar
                    {
                        SelectedSlug = entry.Slug,
                        OnSelect = _onSelectEntry,
                        CollapseOnMobile = aiEntry is not null,
                    },
                    new GalleryPageView
                    {
                        Key = entry.Slug,
                        Entry = entry,
                        Toasts = _toasts,
                        OnNavigate = _onNavigate,
                    },
                ],
            };
        }

        return new Div
        {
            Class = "relative flex h-screen w-screen flex-col overflow-hidden bg-background text-foreground"
                + (aiEntry is null ? "" : " gallery-ai-shell"),
            Children =
            [
                new GalleryTopBar
                {
                    CurrentRoute = route,
                    OnNavigate = _onNavigate,
                    OnFocusSearch = _onFocusSearch,
                    OnOpenNavigation = aiEntry is null ? null : () => _navigationOpen.Value = true,
                },
                body,
                new ToastStack { Store = _toasts, Position = ToastPosition.BottomRight },
                aiEntry is null ? new Fragment([]) : new Drawer
                {
                    Open = _navigationOpen.Value,
                    OpenChanged = open => _navigationOpen.Value = open,
                    Children =
                    [
                        new DrawerContent
                        {
                            Side = DrawerSide.Left,
                            ShowCloseButton = false,
                            Class = "overflow-hidden",
                            Rest = new AttributeDictionary
                            {
                                ["aria-label"] = "Browse components",
                                ["style"] = "width:282px;padding:0;gap:0",
                            },
                            RenderBody = () => new GallerySidebar { SelectedSlug = aiEntry.Slug, OnSelect = _onSelectEntry },
                        },
                    ],
                },
            ],
        };
    }

    private GalleryRoute ResolveInitialRoute()
    {
        if (!string.IsNullOrWhiteSpace(InitialPage))
        {
            if (string.Equals(InitialPage, "components", StringComparison.OrdinalIgnoreCase))
            {
                return GalleryRoute.ComponentsIndex;
            }
            if (GalleryCatalog.FindBySlug(InitialPage) is { } found)
            {
                return found.IsDoc
                    ? GalleryRoute.ForDoc(found.Slug)
                    : GalleryRoute.ForComponent(found.Slug);
            }
        }
        return GalleryRoute.Home;
    }

    private void Navigate(GalleryRoute next)
    {
        if (next.Kind == GalleryRouteKind.Component
            && !string.IsNullOrEmpty(next.Slug)
            && GalleryBundleRouter.TrySwitchForSlug(next.Slug, ArcThemeManager.Peek().Appearance == ArcAppearance.Dark))
        {
            return;
        }
        _navigationOpen.Value = false;
        _hasNavigated = true;
        _route.Value = next;
        GalleryBundleRouter.PushPathHandler?.Invoke(GalleryBundleRouter.PathForRoute(next));
    }
}
