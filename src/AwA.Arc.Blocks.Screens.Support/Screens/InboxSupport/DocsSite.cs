using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Full-page developer API documentation screen matching official <c>uiarc.dev/components/screens/docs-site</c>:
/// <para>
/// Features a quiet navigation tree with nested folding groups under a fine guide line and monospace HTTP method tags,
/// a top bar with Docs / API reference tabs and version switcher pill, <c>⌘K</c> / <c>/</c> search modal over all pages
/// and section headings, a centered <c>720px</c> reading column with breadcrumbs, endpoint bar, language-synced tabbed
/// code samples with <c>{{version}}</c> substitution, syntax highlighting, line highlights and copy, stacked parameter lists,
/// semantic callouts, "Was this page helpful?" feedback with No-comment composer, depth-first previous/next navigation,
/// and a scroll-synced right "On this page" outline with "Copy page as Markdown" and "Edit on GitHub".
/// </para>
/// </summary>
public sealed partial class DocsSite : Component
{
    // Brand mark for the default Ferry Payments API demo (crisp geometric ferry wave mark)
    private static readonly SvgDocument s_ferryMark = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M3 16c2.5-1.5 5.5-1.5 8 0s5.5 1.5 8 0\"/>" +
        "<path d=\"M5 12l2.5-6h9L19 12\"/>" +
        "<path d=\"M9 6V3.5h6V6\"/>" +
        "<path d=\"M3 19.5c2.5-1.2 5.5-1.2 8 0s5.5 1.2 8 0\"/></svg>");

    // ---- Isolated leaf states (NONE are read inside DocsSite.Build() -> zero root rebuilds & zero AW1005!) ----
    private readonly State<int> _topBarVersion = new(0);
    private readonly State<int> _sidebarVersion = new(0);
    private readonly State<int> _articleVersion = new(0);
    private readonly State<int> _outlineVersion = new(0);
    private readonly State<int> _overlayVersion = new(0);
    private readonly State<string> _announcement = new("");

    // ---- Scroll & Element Refs ----
    private readonly ScrollController _articleScroller = new();
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _articleViewportRef = new();
    private readonly Ref<Element> _searchTriggerRef = new();
    private readonly Ref<Element> _searchInputRef = new();
    private readonly Ref<Element> _feedbackCommentRef = new();
    private readonly Dictionary<string, Ref<Element>> _headingRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ref<Element>> _sidebarRowRefs = new(StringComparer.Ordinal);

    // ---- Cached Delegates ----
    private readonly Action<KeyEvent> _rootKeyDownDelegate;
    private readonly Action<ScrollEvent> _articleScrolledDelegate;

    // ---- Mutable Screen State (never mutates State<T> inside Build()) ----
    private bool _initialized;
    private bool _readyFired;
    private bool _scrollerSubscribed;

    private string _activeVersionId = "";
    private string _activePageId = "";
    private string _activeArea = "api"; // "docs" | "api"
    private string _lastDocsPageId = "";
    private string _lastApiPageId = "";
    private string _activeLanguage = "curl";
    private string? _activeOutlineHeadingId;
    private int _pageTransitionSeq;

    private bool _areaGliderUseGlide;
    private bool _codeGliderUseGlide;
    private bool _outlineGliderUseGlide;

    private readonly HashSet<string> _expandedGroups = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _pageScrollOffsets = new(StringComparer.Ordinal);

    // Feedback state per page
    private readonly Dictionary<string, string> _feedbackStage = new(StringComparer.Ordinal); // "ask" | "comment" | "thanks"
    private readonly Dictionary<string, bool> _feedbackChoice = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _feedbackDraft = new(StringComparer.Ordinal);

    // Copy feedback transient states
    private bool _pageCopied;
    private bool _endpointCopied;
    private string? _copiedCodeBlockKey;
    private IDisposable? _pageCopyTimer;
    private IDisposable? _endpointCopyTimer;
    private IDisposable? _codeCopyTimer;
    private IDisposable? _scrollPauseTimer;
    private bool _suppressScrollSpy;

    // Search modal & responsive sheets
    private bool _searchOpen;
    private string _searchQuery = "";
    private int _searchActiveIndex;
    private bool _mobileNavOpen;
    private bool _outlineSheetOpen;

    // Cached filtered navigation derived from active version
    private List<DocsSection> _visibleSections = [];
    private List<DocsPageEntry> _flatPages = [];
    private readonly Dictionary<string, DocsPageEntry> _pageMap = new(StringComparer.Ordinal);

    // Diagnostics for fidelity & performance tests
    internal int BuildCount { get; private set; }

    public DocsSite()
    {
        _rootKeyDownDelegate = HandleRootKeyDown;
        _articleScrolledDelegate = HandleArticleScrolled;
    }

    // ----------------------------------------------------------------- Public Props (100% Spec Fidelity)

    public IReadOnlyList<DocsSection>? Sections { get; set; }
    public IReadOnlyList<DocsVersion>? Versions { get; set; }
    public DocsProduct? Product { get; set; }

    public string? DefaultPage { get; set; }
    public Action<string, DocsPage>? OnPageChange { get; set; }

    public string? DefaultVersion { get; set; }
    public Action<string>? OnVersionChange { get; set; }

    public string DefaultLanguage { get; set; } = "curl";
    public Action<string>? OnLanguageChange { get; set; }

    public Action<DocsFeedback>? OnFeedback { get; set; }
    public Action<string>? OnSearch { get; set; }
    public Action<string, string>? OnCopy { get; set; }

    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<DocsSite>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ----------------------------------------------------------------- Public Read-Only Inspection Properties

    public DocsProduct EffectiveProduct => Product ?? DocsSiteDemoData.DefaultProduct;
    public IReadOnlyList<DocsVersion> EffectiveVersions => Versions is { Count: > 0 } ? Versions : DocsSiteDemoData.DefaultVersions;
    public IReadOnlyList<DocsSection> EffectiveSourceSections => Sections is { Count: > 0 } ? Sections : DocsSiteDemoData.DefaultSections;
    public IReadOnlyList<DocsSection> VisibleSections => _visibleSections;
    public string ActiveVersionId => _activeVersionId;
    public int ActiveVersionIndex => Math.Max(0, DocsSiteHelpers.FindVersionIndex(EffectiveVersions, _activeVersionId));
    public bool IsLatestVersion => ActiveVersionIndex == 0;
    public string ActivePageId => _activePageId;
    public DocsPage? ActivePage => _pageMap.TryGetValue(_activePageId, out var entry) ? entry.Page : (_flatPages.Count > 0 ? _flatPages[0].Page : null);
    public string ActiveArea => _activeArea;
    public string ActiveLanguage => _activeLanguage;
    public string? ActiveOutlineHeadingId => _activeOutlineHeadingId;
    public bool IsSearchOpen => _searchOpen;
    public string SearchQuery => _searchQuery;
    public bool IsMobileNavOpen => _mobileNavOpen;
    public bool IsOutlineSheetOpen => _outlineSheetOpen;
    public bool IsPageCopied => _pageCopied;
    public string LastAnnouncement => _announcement.Peek();
    public bool HasApiReferenceArea => HasArea("api");
    public bool HasDocsArea => HasArea("docs");

    internal ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    // ----------------------------------------------------------------- Lifecycle

    protected override void OnMount()
    {
        if (!_scrollerSubscribed)
        {
            _scrollerSubscribed = true;
            _articleScroller.Scrolled += _articleScrolledDelegate;
        }
        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        if (_scrollerSubscribed)
        {
            _scrollerSubscribed = false;
            _articleScroller.Scrolled -= _articleScrolledDelegate;
        }
        DisposeTimers();
    }

    private void DisposeTimers()
    {
        _pageCopyTimer?.Dispose();
        _pageCopyTimer = null;
        _endpointCopyTimer?.Dispose();
        _endpointCopyTimer = null;
        _codeCopyTimer?.Dispose();
        _codeCopyTimer = null;
        _scrollPauseTimer?.Dispose();
        _scrollPauseTimer = null;
    }

    protected override Node Build()
    {
        BuildCount++;
        EnsureInitialized();

        var topBarLeaf = new TopBarLeaf { Owner = this, Version = _topBarVersion };
        var sidebarLeaf = new SidebarLeaf { Owner = this, Version = _sidebarVersion };
        var articleLeaf = new ArticleLeaf { Owner = this, Version = _articleVersion };
        var outlineLeaf = new OutlineLeaf { Owner = this, Version = _outlineVersion };
        var overlayLeaf = new OverlayLeaf { Owner = this, Version = _overlayVersion };

        var bodyRow = new Div
        {
            Class = "relative flex flex-1 flex-row min-w-0 min-h-0 overflow-hidden",
            Children = [sidebarLeaf, articleLeaf, outlineLeaf],
        };

        var announcer = new Div
        {
            Class = "sr-only",
            Children = [UIText.Bind(() => _announcement.Value)],
        };
        announcer.Attributes["data-slot"] = "arc-docs-announcer";
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";

        var root = new Div
        {
            Ref = _rootRef,
            TabIndex = 0,
            OnKeyDown = _rootKeyDownDelegate,
            Children = [topBarLeaf, bodyRow, overlayLeaf, announcer],
        };

        if (MotionLevel.HasValue)
        {
            root.Attributes["data-arc-motion"] = MotionLevel.Value switch
            {
                ArcMotionLevel.Off => "off",
                ArcMotionLevel.Reduced => "reduced",
                _ => "full",
            };
        }

        return BlockParts.Style(
            root,
            "arc-screen-docs-site",
            "@container relative flex flex-col w-full h-[760px] min-w-0 overflow-hidden rounded-[16px] border border-border bg-surface text-foreground shadow-resting outline-none",
            Class,
            Rest);
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        var versions = EffectiveVersions;
        _activeVersionId = !string.IsNullOrWhiteSpace(DefaultVersion) && DocsSiteHelpers.FindVersionIndex(versions, DefaultVersion) >= 0
            ? DefaultVersion!
            : versions[0].Id;

        _activeLanguage = string.IsNullOrWhiteSpace(DefaultLanguage) ? "curl" : DefaultLanguage.Trim().ToLowerInvariant();

        RebuildVisibleTree();

        bool usingDemo = Sections is null || Sections.Count == 0;
        string? initialId = !string.IsNullOrWhiteSpace(DefaultPage)
            ? DefaultPage
            : (usingDemo ? DocsSiteDemoData.DefaultDemoPageId : null);

        if (!string.IsNullOrEmpty(initialId) && _pageMap.TryGetValue(initialId, out var initialEntry))
        {
            ApplyActiveEntry(initialEntry, notify: false, headingId: null, restoreScroll: false);
        }
        else if (_flatPages.Count > 0)
        {
            ApplyActiveEntry(_flatPages[0], notify: false, headingId: null, restoreScroll: false);
        }
    }

    private void RebuildVisibleTree()
    {
        _visibleSections = DocsSiteHelpers.FilterSectionsForVersion(
            EffectiveSourceSections,
            _activeVersionId,
            EffectiveVersions);
        _flatPages = DocsSiteHelpers.FlattenDepthFirst(_visibleSections);
        _pageMap.Clear();
        for (int i = 0; i < _flatPages.Count; i++)
        {
            _pageMap[_flatPages[i].Page.Id] = _flatPages[i];
        }
    }

    private bool HasArea(string area)
    {
        bool wantApi = string.Equals(area, "api", StringComparison.Ordinal);
        for (int i = 0; i < _visibleSections.Count; i++)
        {
            if (DocsSiteHelpers.SectionHasEndpoints(_visibleSections[i]) == wantApi) return true;
        }
        return false;
    }

    private List<DocsSection> GetSectionsForActiveArea()
    {
        bool wantApi = string.Equals(_activeArea, "api", StringComparison.Ordinal);
        var list = new List<DocsSection>(_visibleSections.Count);
        for (int i = 0; i < _visibleSections.Count; i++)
        {
            if (DocsSiteHelpers.SectionHasEndpoints(_visibleSections[i]) == wantApi)
            {
                list.Add(_visibleSections[i]);
            }
        }
        return list.Count > 0 ? list : _visibleSections;
    }

    // ----------------------------------------------------------------- Public Interactive Actions

    /// <summary>Navigates to <paramref name="pageId"/> (and optionally scrolls to <paramref name="headingId"/>).</summary>
    public void NavigateToPage(string pageId, string? headingId = null, bool viaPointer = true)
    {
        if (string.IsNullOrWhiteSpace(pageId)) return;
        EnsureInitialized();

        if (!_pageMap.TryGetValue(pageId, out var entry))
        {
            return;
        }

        // Save current page scroll offset before switching
        if (!string.IsNullOrEmpty(_activePageId) && _activePageId != pageId)
        {
            _pageScrollOffsets[_activePageId] = _articleScroller.OffsetY;
        }

        bool pageChanged = !string.Equals(_activePageId, pageId, StringComparison.Ordinal);
        _areaGliderUseGlide = viaPointer && EffectiveMotionLevel == ArcMotionLevel.Full;
        _outlineGliderUseGlide = false; // New page or jump lands outline instantly
        _mobileNavOpen = false;
        _outlineSheetOpen = false;

        ApplyActiveEntry(entry, notify: pageChanged, headingId: headingId, restoreScroll: pageChanged && string.IsNullOrEmpty(headingId));

        if (!string.IsNullOrEmpty(headingId))
        {
            JumpToHeading(headingId, glideOutline: false, focusHeading: true);
        }

        BumpAllContent();
        if (pageChanged)
        {
            Announce("Opened " + entry.Page.Title);
        }
    }

    /// <summary>Switches between top-bar areas (<c>"docs"</c> or <c>"api"</c>).</summary>
    public void SelectArea(string area, bool viaPointer = true)
    {
        EnsureInitialized();
        string normalized = string.Equals(area, "api", StringComparison.OrdinalIgnoreCase) ? "api" : "docs";
        if (string.Equals(_activeArea, normalized, StringComparison.Ordinal)) return;

        _areaGliderUseGlide = viaPointer && EffectiveMotionLevel == ArcMotionLevel.Full;

        string preferredId = normalized == "api" ? _lastApiPageId : _lastDocsPageId;
        DocsPageEntry? target = null;
        if (!string.IsNullOrEmpty(preferredId) && _pageMap.TryGetValue(preferredId, out var remembered))
        {
            target = remembered;
        }
        else
        {
            bool wantApi = normalized == "api";
            for (int i = 0; i < _flatPages.Count; i++)
            {
                if (_flatPages[i].IsApiReference == wantApi)
                {
                    target = _flatPages[i];
                    break;
                }
            }
        }

        if (target is { } t)
        {
            NavigateToPage(t.Page.Id, headingId: null, viaPointer: viaPointer);
        }
    }

    /// <summary>Switches the active API version, filtering newer <see cref="DocsPage.AddedIn"/> pages and updating <c>{{version}}</c>.</summary>
    public void SelectVersion(string versionId)
    {
        EnsureInitialized();
        if (string.IsNullOrWhiteSpace(versionId)) return;
        if (DocsSiteHelpers.FindVersionIndex(EffectiveVersions, versionId) < 0) return;
        if (string.Equals(_activeVersionId, versionId, StringComparison.Ordinal)) return;

        _activeVersionId = versionId;
        RebuildVisibleTree();

        bool pageChanged = false;
        if (!_pageMap.ContainsKey(_activePageId) && _flatPages.Count > 0)
        {
            // Current page was hidden by AddedIn on this older version -> fall back cleanly
            bool wantApi = _activeArea == "api";
            DocsPageEntry fallback = _flatPages[0];
            for (int i = 0; i < _flatPages.Count; i++)
            {
                if (_flatPages[i].IsApiReference == wantApi)
                {
                    fallback = _flatPages[i];
                    break;
                }
            }
            ApplyActiveEntry(fallback, notify: true, headingId: null, restoreScroll: false);
            pageChanged = true;
        }

        OnVersionChange?.Invoke(versionId);
        BumpAllContent();
        Announce(pageChanged
            ? $"Switched API version to {versionId} and opened {ActivePage?.Title}"
            : $"Switched API version to {versionId}");
    }

    /// <summary>Switches the active code sample language across every tabbed code block on the site.</summary>
    public void SelectLanguage(string language, bool viaPointer = true)
    {
        EnsureInitialized();
        if (string.IsNullOrWhiteSpace(language)) return;
        string normalized = language.Trim().ToLowerInvariant();
        if (string.Equals(_activeLanguage, normalized, StringComparison.Ordinal)) return;

        _activeLanguage = normalized;
        _codeGliderUseGlide = viaPointer && EffectiveMotionLevel == ArcMotionLevel.Full;
        OnLanguageChange?.Invoke(normalized);
        BumpArticle();
        Announce("Code language switched to " + normalized);
    }

    /// <summary>Toggles expansion of a nested navigation group in the sidebar.</summary>
    public void ToggleNavGroup(string pageId)
    {
        EnsureInitialized();
        if (!_expandedGroups.Add(pageId))
        {
            _expandedGroups.Remove(pageId);
        }
        BumpSidebar();
        BumpOverlay();
    }

    /// <summary>Sets expansion state of a nested navigation group.</summary>
    public void SetNavGroupExpanded(string pageId, bool expanded)
    {
        EnsureInitialized();
        bool changed = expanded ? _expandedGroups.Add(pageId) : _expandedGroups.Remove(pageId);
        if (changed)
        {
            BumpSidebar();
            BumpOverlay();
        }
    }

    public bool IsNavGroupExpanded(string pageId) => _expandedGroups.Contains(pageId);

    /// <summary>Jumps to a heading in the current article, focusing it and syncing the right outline rail.</summary>
    public void JumpToHeading(string headingId, bool glideOutline = false, bool focusHeading = true)
    {
        if (string.IsNullOrWhiteSpace(headingId)) return;
        _activeOutlineHeadingId = headingId;
        _outlineGliderUseGlide = glideOutline && EffectiveMotionLevel == ArcMotionLevel.Full;
        _outlineSheetOpen = false;

        _suppressScrollSpy = true;
        _scrollPauseTimer?.Dispose();
        if (Root?.Clock is { } clock)
        {
            _scrollPauseTimer = clock.Schedule(TimeSpan.FromMilliseconds(320), () => _suppressScrollSpy = false);
        }
        else
        {
            _suppressScrollSpy = false;
        }

        if (_headingRefs.TryGetValue(headingId, out var hRef))
        {
            bool TryScrollThenFocus()
            {
                if (hRef.Current is not { IsAttached: true } hEl) return false;
                if (_articleViewportRef.Current is { IsAttached: true } vpEl)
                {
                    var vpRect = vpEl.GetBoundingClientRect();
                    var hRect = hEl.GetBoundingClientRect();
                    if (vpRect.IsFinite && hRect.IsFinite)
                    {
                        double targetY = Math.Max(0, _articleScroller.OffsetY + (hRect.Top - vpRect.Top) - 24.0);
                        _articleScroller.JumpTo(_articleScroller.OffsetX, targetY);
                    }
                }
                if (focusHeading)
                {
                    if (Root is not null)
                    {
                        // Focus after the scrolled layout commits so focus-scroll-into-view sees hEl already at top
                        Root.RequestAfterLayout(() =>
                        {
                            if (hEl.IsAttached) hEl.Focus();
                        });
                    }
                    else
                    {
                        hEl.Focus();
                    }
                }
                return true;
            }

            if (!TryScrollThenFocus() && Root is not null)
            {
                Root.RequestAfterLayout(() => TryScrollThenFocus());
            }
        }

        BumpOutline();
        BumpOverlay();
    }

    /// <summary>Opens the ⌘K search modal.</summary>
    public void OpenSearch()
    {
        EnsureInitialized();
        if (_searchOpen) return;
        _searchOpen = true;
        _searchActiveIndex = 0;
        _mobileNavOpen = false;
        _outlineSheetOpen = false;
        BumpOverlay();
        Root?.RequestAfterLayout(() => _searchInputRef.Current?.Focus());
    }

    /// <summary>Closes the ⌘K search modal and returns focus to its trigger.</summary>
    public void CloseSearch(bool restoreFocus = true)
    {
        if (!_searchOpen) return;
        _searchOpen = false;
        _searchQuery = "";
        _searchActiveIndex = 0;
        BumpOverlay();
        if (restoreFocus)
        {
            Root?.RequestAfterLayout(() => _searchTriggerRef.Current?.Focus());
        }
    }

    /// <summary>Updates the search modal query and invokes <see cref="OnSearch"/>.</summary>
    public void SetSearchQuery(string query)
    {
        string next = query ?? "";
        _searchQuery = next;
        _searchActiveIndex = 0;
        OnSearch?.Invoke(next);
        BumpOverlay();

        if (!string.IsNullOrWhiteSpace(next))
        {
            int count = DocsSiteHelpers.Search(_flatPages, next).Count;
            Announce(count == 1 ? "1 search result" : $"{count} search results");
        }
    }

    public void MoveSearchSelection(int delta)
    {
        var results = DocsSiteHelpers.Search(_flatPages, _searchQuery);
        if (results.Count == 0) return;
        _searchActiveIndex = (_searchActiveIndex + delta + results.Count) % results.Count;
        BumpOverlay();
    }

    public void CommitSearchSelection()
    {
        var results = DocsSiteHelpers.Search(_flatPages, _searchQuery);
        if (results.Count == 0) return;
        int idx = Math.Clamp(_searchActiveIndex, 0, results.Count - 1);
        var item = results[idx];
        CloseSearch(restoreFocus: false);
        NavigateToPage(item.PageId, item.HeadingId, viaPointer: false);
    }

    public void SetMobileNavOpen(bool open)
    {
        if (_mobileNavOpen == open) return;
        _mobileNavOpen = open;
        if (open) _outlineSheetOpen = false;
        BumpTopBar();
        BumpOverlay();
    }

    public void SetOutlineSheetOpen(bool open)
    {
        if (_outlineSheetOpen == open) return;
        _outlineSheetOpen = open;
        if (open) _mobileNavOpen = false;
        BumpTopBar();
        BumpOverlay();
    }

    /// <summary>Copies the active page as Markdown, updates fixed-cell button feedback, and fires <see cref="OnCopy"/>.</summary>
    public string CopyActivePageAsMarkdown()
    {
        EnsureInitialized();
        var page = ActivePage;
        if (page is null) return "";
        string md = DocsSiteHelpers.ExportPageAsMarkdown(page, EffectiveProduct, _activeVersionId, _activeLanguage);
        CopyToClipboard(md);

        _pageCopied = true;
        _pageCopyTimer?.Dispose();
        if (Root?.Clock is { } clock)
        {
            _pageCopyTimer = clock.Schedule(TimeSpan.FromMilliseconds(1800), () =>
            {
                _pageCopied = false;
                BumpOutline();
                BumpOverlay();
            });
        }

        OnCopy?.Invoke("page", page.Id);
        BumpOutline();
        BumpOverlay();
        Announce("Copied page as Markdown");
        return md;
    }

    /// <summary>Copies the active endpoint full URL and fires <see cref="OnCopy"/>.</summary>
    public void CopyActiveEndpoint()
    {
        EnsureInitialized();
        var page = ActivePage;
        if (page?.Endpoint is null) return;
        string fullUrl = EffectiveProduct.BaseUrl.TrimEnd('/') + page.Endpoint.Path;
        CopyToClipboard(fullUrl);

        _endpointCopied = true;
        _endpointCopyTimer?.Dispose();
        if (Root?.Clock is { } clock)
        {
            _endpointCopyTimer = clock.Schedule(TimeSpan.FromMilliseconds(1800), () =>
            {
                _endpointCopied = false;
                BumpArticle();
            });
        }

        OnCopy?.Invoke("endpoint", page.Id);
        BumpArticle();
        Announce("Copied endpoint URL");
    }

    /// <summary>Copies a code block sample (with <c>{{version}}</c> substituted) and fires <see cref="OnCopy"/>.</summary>
    public void CopyCodeSample(string blockKey, DocsCodeSample sample)
    {
        EnsureInitialized();
        var page = ActivePage;
        if (page is null) return;
        string resolved = DocsSiteHelpers.SubstituteVersion(sample.Code, _activeVersionId);
        CopyToClipboard(resolved);

        _copiedCodeBlockKey = blockKey;
        _codeCopyTimer?.Dispose();
        if (Root?.Clock is { } clock)
        {
            _codeCopyTimer = clock.Schedule(TimeSpan.FromMilliseconds(1800), () =>
            {
                _copiedCodeBlockKey = null;
                BumpArticle();
            });
        }

        OnCopy?.Invoke("code", page.Id);
        BumpArticle();
        Announce($"Copied {sample.Label} code sample");
    }

    /// <summary>Submits helpfulness feedback for the active page.</summary>
    public void SubmitFeedback(bool helpful, string? comment = null)
    {
        EnsureInitialized();
        var page = ActivePage;
        if (page is null) return;
        string? cleanComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        _feedbackChoice[page.Id] = helpful;
        _feedbackStage[page.Id] = "thanks";
        _feedbackDraft.Remove(page.Id);

        OnFeedback?.Invoke(new DocsFeedback(page.Id, helpful, cleanComment));
        BumpArticle();
        Announce("Feedback sent. Thank you.");
    }

    public void BeginNegativeFeedback()
    {
        EnsureInitialized();
        var page = ActivePage;
        if (page is null) return;
        _feedbackChoice[page.Id] = false;
        _feedbackStage[page.Id] = "comment";
        BumpArticle();
        Root?.RequestAfterLayout(() => _feedbackCommentRef.Current?.Focus());
    }

    public void CancelNegativeFeedback()
    {
        var page = ActivePage;
        if (page is null) return;
        _feedbackStage[page.Id] = "ask";
        _feedbackDraft.Remove(page.Id);
        BumpArticle();
    }

    public void SetFeedbackDraft(string text)
    {
        var page = ActivePage;
        if (page is null) return;
        _feedbackDraft[page.Id] = text ?? "";
        BumpArticle();
    }

    // ----------------------------------------------------------------- Internal Helpers

    private void ApplyActiveEntry(DocsPageEntry entry, bool notify, string? headingId, bool restoreScroll)
    {
        _activePageId = entry.Page.Id;
        _activeArea = entry.IsApiReference ? "api" : "docs";
        if (entry.IsApiReference) _lastApiPageId = entry.Page.Id;
        else _lastDocsPageId = entry.Page.Id;

        // Keep all ancestor groups expanded while reading inside them
        for (int i = 0; i < entry.Ancestors.Count; i++)
        {
            _expandedGroups.Add(entry.Ancestors[i].Id);
        }
        if (entry.Page.Children is { Count: > 0 })
        {
            _expandedGroups.Add(entry.Page.Id);
        }

        var headings = DocsSiteHelpers.ExtractHeadings(entry.Page);
        _activeOutlineHeadingId = !string.IsNullOrEmpty(headingId)
            ? headingId
            : (headings.Count > 0 ? headings[0].Id : null);

        _pageTransitionSeq++;
        _headingRefs.Clear();

        if (restoreScroll)
        {
            double savedY = _pageScrollOffsets.TryGetValue(entry.Page.Id, out double y) ? y : 0.0;
            if (Root is not null)
            {
                Root.RequestAfterLayout(() => _articleScroller.JumpTo(0, savedY));
            }
            else
            {
                _articleScroller.JumpTo(0, savedY);
            }
        }

        if (notify)
        {
            OnPageChange?.Invoke(entry.Page.Id, entry.Page);
        }
    }

    private void CopyToClipboard(string text)
    {
        if (Root?.Input.Clipboard is { } clipboard)
        {
            _ = clipboard.SetTextAsync(text);
        }
    }

    private void Announce(string message)
    {
        _announcement.Value = message;
    }

    private void BumpTopBar() => _topBarVersion.Value = _topBarVersion.Peek() + 1;
    private void BumpSidebar() => _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
    private void BumpArticle() => _articleVersion.Value = _articleVersion.Peek() + 1;
    private void BumpOutline() => _outlineVersion.Value = _outlineVersion.Peek() + 1;
    private void BumpOverlay() => _overlayVersion.Value = _overlayVersion.Peek() + 1;

    private void BumpAllContent()
    {
        BumpTopBar();
        BumpSidebar();
        BumpArticle();
        BumpOutline();
        BumpOverlay();
    }

    private Ref<Element> GetHeadingRef(string headingId)
    {
        if (!_headingRefs.TryGetValue(headingId, out var r))
        {
            r = new Ref<Element>();
            _headingRefs[headingId] = r;
        }
        return r;
    }

    private Ref<Element> GetSidebarRowRef(string pageId)
    {
        if (!_sidebarRowRefs.TryGetValue(pageId, out var r))
        {
            r = new Ref<Element>();
            _sidebarRowRefs[pageId] = r;
        }
        return r;
    }

    private (DocsPageEntry? Prev, DocsPageEntry? Next) GetPrevNext()
    {
        for (int i = 0; i < _flatPages.Count; i++)
        {
            if (string.Equals(_flatPages[i].Page.Id, _activePageId, StringComparison.Ordinal))
            {
                DocsPageEntry? prev = i > 0 ? _flatPages[i - 1] : null;
                DocsPageEntry? next = i + 1 < _flatPages.Count ? _flatPages[i + 1] : null;
                return (prev, next);
            }
        }
        return (null, null);
    }

    private void HandleArticleScrolled(ScrollEvent _)
    {
        if (_suppressScrollSpy) return;
        var page = ActivePage;
        if (page is null) return;
        if (_articleViewportRef.Current is not { IsAttached: true } vpEl) return;

        var vpRect = vpEl.GetBoundingClientRect();
        if (!vpRect.IsFinite) return;

        var headings = DocsSiteHelpers.ExtractHeadings(page);
        if (headings.Count == 0) return;

        string? bestId = headings[0].Id;
        float threshold = vpRect.Top + 96f;
        for (int i = 0; i < headings.Count; i++)
        {
            if (_headingRefs.TryGetValue(headings[i].Id, out var r) && r.Current is { IsAttached: true } el)
            {
                var rect = el.GetBoundingClientRect();
                if (rect.IsFinite && rect.Top <= threshold)
                {
                    bestId = headings[i].Id;
                }
            }
        }

        if (!string.Equals(_activeOutlineHeadingId, bestId, StringComparison.Ordinal))
        {
            _activeOutlineHeadingId = bestId;
            _outlineGliderUseGlide = EffectiveMotionLevel == ArcMotionLevel.Full;
            BumpOutline();
        }
    }

    private void HandleRootKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented) return;

        bool isMod = (e.Modifiers & (KeyModifiers.Meta | KeyModifiers.Control)) != 0;
        if (isMod && string.Equals(e.Key, "k", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            if (_searchOpen) CloseSearch();
            else OpenSearch();
            return;
        }

        if (!_searchOpen && !isMod && string.Equals(e.Key, "/", StringComparison.Ordinal))
        {
            if (!IsTextInputTarget(e.Target))
            {
                e.PreventDefault();
                OpenSearch();
                return;
            }
        }

        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            if (_searchOpen)
            {
                e.PreventDefault();
                if (!string.IsNullOrEmpty(_searchQuery))
                {
                    SetSearchQuery("");
                }
                else
                {
                    CloseSearch();
                }
                return;
            }

            if (_mobileNavOpen)
            {
                e.PreventDefault();
                SetMobileNavOpen(false);
                return;
            }

            if (_outlineSheetOpen)
            {
                e.PreventDefault();
                SetOutlineSheetOpen(false);
                return;
            }
        }
    }

    private static bool IsTextInputTarget(Element? target)
    {
        if (target is null) return false;
        string tag = target.Tag;
        return string.Equals(tag, "input", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(tag, "textarea", StringComparison.OrdinalIgnoreCase);
    }
}
