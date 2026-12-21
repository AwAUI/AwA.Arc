using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Blocks;

public sealed partial class DocsSite
{
    // ----------------------------------------------------------------- Isolated Leaf 3: Center Reading Column

    private sealed partial class ArticleLeaf : Component
    {
        public DocsSite Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            var page = owner.ActivePage;

            if (page is null)
            {
                return new Div
                {
                    Class = "flex flex-1 items-center justify-center p-10 text-sm text-muted",
                    Children = [new UIText("No documentation pages available for this version.")],
                };
            }

            owner._pageMap.TryGetValue(page.Id, out var entry);
            var product = owner.EffectiveProduct;
            var versions = owner.EffectiveVersions;
            string latestVersionId = versions[0].Id;

            var articleNodes = new NodeList();

            // Older version banner with one-click "Switch to latest"
            if (!owner.IsLatestVersion)
            {
                var switchBtn = new UIButton
                {
                    Class = "inline-flex shrink-0 items-center gap-1 rounded-[6px] border border-warning/30 bg-surface px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    OnClick = _ => owner.SelectVersion(latestVersionId),
                    Children = [new UIText("Switch to latest")],
                };
                switchBtn.Attributes["type"] = "button";
                switchBtn.Attributes["data-slot"] = "arc-docs-switch-latest";

                var banner = new Div
                {
                    Class = "mb-6 flex flex-wrap items-center justify-between gap-3 rounded-[10px] border border-warning/30 bg-warning-subtle px-3.5 py-2.5 text-xs text-foreground",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 min-w-0",
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Clock, "size-3.5 shrink-0 text-warning"),
                                new Span
                                {
                                    Class = "text-secondary",
                                    Children = [new UIText($"You are viewing API version {owner._activeVersionId}. Latest is {latestVersionId}.")],
                                },
                            ],
                        },
                        switchBtn,
                    ],
                };
                banner.Attributes["role"] = "note";
                banner.Attributes["data-slot"] = "arc-docs-version-banner";
                articleNodes.Add(banner);
            }

            // Breadcrumbs (<nav aria-label="Breadcrumb"><ol>)
            articleNodes.Add(BuildBreadcrumbs(owner, entry));

            // Title row + optional "New in {AddedIn}" badge
            var titleRowChildren = new NodeList
            {
                new Div
                {
                    Role = Role.Heading,
                    Class = "text-2xl @[620px]:text-[30px]! font-semibold tracking-tight text-foreground leading-tight",
                    Children = [new UIText(page.Title)],
                },
            };
            titleRowChildren[0].AsElement().Attributes["aria-level"] = "1";

            if (owner.IsLatestVersion && !string.IsNullOrWhiteSpace(page.AddedIn) &&
                string.Equals(page.AddedIn, latestVersionId, StringComparison.Ordinal))
            {
                var newBadge = new Span
                {
                    Class = "inline-flex items-center rounded-pill border border-accent/25 bg-accent-subtle px-2 py-0.5 font-mono text-[11px] font-medium text-accent",
                    Children = [new UIText("New in " + page.AddedIn)],
                };
                newBadge.Attributes["data-slot"] = "arc-docs-added-badge";
                titleRowChildren.Add(newBadge);
            }

            articleNodes.Add(new Div
            {
                Class = "mt-3 flex flex-wrap items-center gap-2.5",
                Children = titleRowChildren,
            });

            // Description lede
            if (!string.IsNullOrWhiteSpace(page.Description))
            {
                articleNodes.Add(new Div
                {
                    Class = "mt-2.5 text-[15px] leading-relaxed text-secondary",
                    Children = [new UIText(page.Description)],
                });
            }

            // Updated metadata
            string updatedLabel = DocsSiteHelpers.FormatUpdatedDate(page.Updated);
            if (!string.IsNullOrEmpty(updatedLabel))
            {
                string metaText = !string.IsNullOrWhiteSpace(page.UpdatedBy)
                    ? $"{updatedLabel} · {page.UpdatedBy}"
                    : updatedLabel;
                articleNodes.Add(new Div
                {
                    Class = "mt-3 text-xs text-muted",
                    Children = [new UIText(metaText)],
                });
            }

            // Endpoint bar (API reference pages)
            if (page.Endpoint is { } ep)
            {
                articleNodes.Add(BuildEndpointBar(owner, page, product, ep));
            }

            // Content blocks (exhaustive C# 15 closed record switch)
            var blocksContainer = new NodeList();
            for (int i = 0; i < page.Blocks.Count; i++)
            {
                blocksContainer.Add(BuildBlock(owner, page, page.Blocks[i], i));
            }
            articleNodes.Add(new Div
            {
                Class = "mt-7 flex flex-col gap-5 min-w-0",
                Children = blocksContainer,
            });

            // Feedback card ("Was this page helpful?")
            articleNodes.Add(BuildFeedbackSection(owner, page));

            // Previous / Next depth-first navigation
            var (prev, next) = owner.GetPrevNext();
            if (prev is not null || next is not null)
            {
                articleNodes.Add(BuildPrevNext(owner, prev, next));
            }

            // Crossfade wrapper keyed on page transition sequence
            var article = new Div
            {
                Key = $"page-{page.Id}-{owner._pageTransitionSeq}",
                Class = "arc-docs-page-enter mx-auto w-full max-w-[720px] min-w-0",
                Children = articleNodes,
            };
            article.Attributes["data-slot"] = "arc-docs-article";
            article.Attributes["data-page-id"] = page.Id;

            var viewport = new Div
            {
                Ref = owner._articleViewportRef,
                ScrollController = owner._articleScroller,
                Class = "@container flex-1 min-w-0 min-h-0 overflow-y-auto px-5 py-6 @[620px]:px-10! @[620px]:py-9!",
                Children = [article],
            };
            viewport.Attributes["data-slot"] = "arc-docs-reading-column";
            return viewport;
        }

        private static Node BuildBreadcrumbs(DocsSite owner, DocsPageEntry entry)
        {
            var crumbs = new NodeList();
            if (entry.Section is not null)
            {
                var secBtn = new UIButton
                {
                    Class = "text-xs font-medium text-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[4px] cursor-pointer",
                    OnClick = _ =>
                    {
                        if (entry.Section.Pages.Count > 0)
                        {
                            owner.NavigateToPage(entry.Section.Pages[0].Id, viaPointer: true);
                        }
                    },
                    Children = [new UIText(entry.Section.Label)],
                };
                secBtn.Attributes["type"] = "button";
                crumbs.Add(new Div { Role = Role.ListItem, Class = "inline-flex items-center", Children = [secBtn] });
            }

            if (entry.Ancestors is { Count: > 0 })
            {
                for (int i = 0; i < entry.Ancestors.Count; i++)
                {
                    var anc = entry.Ancestors[i];
                    string ancId = anc.Id;
                    crumbs.Add(BlockParts.Glyph(ArcIcons.ChevronRight, "size-3 text-muted shrink-0"));
                    var ancBtn = new UIButton
                    {
                        Class = "text-xs font-medium text-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[4px] cursor-pointer",
                        OnClick = _ => owner.NavigateToPage(ancId, viaPointer: true),
                        Children = [new UIText(anc.Title)],
                    };
                    ancBtn.Attributes["type"] = "button";
                    ancBtn.Attributes["data-slot"] = "arc-docs-crumb-" + ancId;
                    crumbs.Add(new Div { Role = Role.ListItem, Class = "inline-flex items-center", Children = [ancBtn] });
                }
            }

            if (entry.Page is not null)
            {
                if (crumbs.Count > 0)
                {
                    crumbs.Add(BlockParts.Glyph(ArcIcons.ChevronRight, "size-3 text-muted shrink-0"));
                }
                var cur = new Span
                {
                    Class = "text-xs font-medium text-foreground",
                    Children = [new UIText(entry.Page.Title)],
                };
                cur.Attributes["aria-current"] = "page";
                crumbs.Add(new Div { Role = Role.ListItem, Class = "inline-flex items-center", Children = [cur] });
            }

            var list = new Div
            {
                Role = Role.List,
                Class = "flex flex-wrap items-center gap-1.5",
                Children = crumbs,
            };

            var nav = new Div
            {
                Role = Role.Navigation,
                Class = "flex items-center",
                Children = [list],
            };
            nav.Attributes["aria-label"] = "Breadcrumb";
            nav.Attributes["data-slot"] = "arc-docs-breadcrumbs";
            return nav;
        }

        private static Node BuildEndpointBar(DocsSite owner, DocsPage page, DocsProduct product, DocsEndpoint ep)
        {
            string method = ep.Method.ToUpperInvariant();
            bool copied = owner._endpointCopied;

            var copyBtn = new UIButton
            {
                Class = "inline-flex h-7 shrink-0 items-center gap-1.5 rounded-[7px] border border-border bg-surface px-2 text-[11px] font-medium text-secondary hover:border-border-strong hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = _ => owner.CopyActiveEndpoint(),
                Children =
                [
                    BlockParts.Glyph(copied ? ArcIcons.Check : ArcIcons.Copy, BlockParts.Cn("size-3.5", copied ? "text-success" : "text-muted")),
                    BuildFixedLabelCell("Copy", "Copied", copied),
                ],
            };
            copyBtn.Attributes["type"] = "button";
            copyBtn.Attributes["aria-label"] = copied ? "Copied endpoint URL" : "Copy endpoint URL";
            copyBtn.Attributes["data-slot"] = "arc-docs-copy-endpoint";

            var pathSegments = BuildEndpointPathSpans(ep.Path);
            var urlLineChildren = new NodeList
            {
                new Span
                {
                    Class = BlockParts.Cn(
                        "inline-flex shrink-0 items-center rounded-[6px] border px-2 py-0.5 font-mono text-[11px] font-semibold tracking-tight",
                        DocsSiteHelpers.FormatMethodBadgeClass(method)),
                    Children = [new UIText(method)],
                },
                new Div
                {
                    Class = "flex flex-1 min-w-0 items-center overflow-x-auto font-mono text-xs whitespace-nowrap",
                    Children =
                    [
                        new Span { Class = "text-muted", Children = [new UIText(product.BaseUrl.TrimEnd('/'))] },
                        .. pathSegments,
                    ],
                },
                copyBtn,
            };

            var facts = new NodeList();
            if (!string.IsNullOrWhiteSpace(ep.Auth))
            {
                facts.Add(BuildEndpointFact(ArcIcons.Lock, ep.Auth));
            }
            if (!string.IsNullOrWhiteSpace(ep.RateLimit))
            {
                facts.Add(BuildEndpointFact(ArcIcons.Gauge, ep.RateLimit));
            }
            if (ep.Idempotent)
            {
                facts.Add(BuildEndpointFact(ArcIcons.RefreshCw, "Idempotent · safe to retry"));
            }

            var barChildren = new NodeList
            {
                new Div
                {
                    Class = "flex items-center gap-2.5 px-3.5 py-2.5 min-w-0",
                    Children = urlLineChildren,
                },
            };

            if (facts.Count > 0)
            {
                barChildren.Add(new Div
                {
                    Class = "flex flex-wrap items-center gap-x-4 gap-y-1.5 border-t border-border-subtle bg-surface-muted/35 px-3.5 py-2 text-[11px] text-secondary",
                    Children = facts,
                });
            }

            var bar = new Div
            {
                Class = "mt-5 flex flex-col overflow-hidden rounded-[11px] border border-border bg-surface-raised/60",
                Children = barChildren,
            };
            bar.Attributes["data-slot"] = "arc-docs-endpoint-bar";
            return bar;
        }

        private static Node[] BuildEndpointPathSpans(string path)
        {
            if (string.IsNullOrEmpty(path)) return [];
            var parts = path.Split('/');
            var result = new List<Node>(parts.Length * 2);
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0)
                {
                    result.Add(new Span { Class = "text-muted", Children = [new UIText("/")] });
                }
                string seg = parts[i];
                if (string.IsNullOrEmpty(seg)) continue;
                bool isParam = seg.StartsWith(':') || (seg.StartsWith('{') && seg.EndsWith('}'));
                result.Add(new Span
                {
                    Class = isParam ? "font-semibold text-accent" : "font-medium text-foreground",
                    Children = [new UIText(seg)],
                });
            }
            return result.ToArray();
        }

        private static Div BuildEndpointFact(AwAUI.Svg.SvgDocument icon, string text) => new()
        {
            Class = "inline-flex items-center gap-1.5",
            Children =
            [
                BlockParts.Glyph(icon, "size-3 text-muted shrink-0"),
                new Span { Children = [new UIText(text)] },
            ],
        };

        private static Node BuildBlock(DocsSite owner, DocsPage page, DocsBlock block, int index) => block switch
        {
            DocsBlock.Heading h => BuildHeadingBlock(owner, h),
            DocsBlock.Paragraph p => BuildParagraphBlock(owner, p),
            DocsBlock.List l => BuildListBlock(owner, l),
            DocsBlock.Callout c => BuildCalloutBlock(owner, c),
            DocsBlock.Code code => new CodeBlockView
            {
                Key = $"code-{page.Id}-{index}",
                Owner = owner,
                BlockKey = $"{page.Id}:{index}",
                Block = code,
                ActiveLanguage = owner._activeLanguage,
                ActiveVersionId = owner._activeVersionId,
                IsCopied = string.Equals(owner._copiedCodeBlockKey, $"{page.Id}:{index}", StringComparison.Ordinal),
                UseGlide = owner._codeGliderUseGlide,
            },
            DocsBlock.Params prms => BuildParamsBlock(owner, prms),
        };

        private static Node BuildHeadingBlock(DocsSite owner, DocsBlock.Heading h)
        {
            bool isH2 = h.Level <= 2;
            var heading = new Div
            {
                Id = h.Id,
                Ref = owner.GetHeadingRef(h.Id),
                Role = Role.Heading,
                TabIndex = -1,
                Class = BlockParts.Cn(
                    "group flex items-center gap-2 scroll-mt-6 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[6px]",
                    isH2
                        ? "mt-4 border-t border-border-subtle pt-6 text-lg font-semibold tracking-tight text-foreground"
                        : "mt-2 text-[15px] font-semibold tracking-tight text-foreground"),
                Children =
                [
                    new Span { Children = [new UIText(h.Text)] },
                    new Span
                    {
                        Class = "text-xs font-normal text-muted opacity-0 group-hover:opacity-100 transition-opacity select-none",
                        Children = [new UIText("#")],
                    },
                ],
            };
            heading.Attributes["aria-level"] = isH2 ? "2" : "3";
            heading.Attributes["data-slot"] = "arc-docs-heading-" + h.Id;
            return heading;
        }

        private static Node BuildParagraphBlock(DocsSite owner, DocsBlock.Paragraph p) => new Div
        {
            Class = "text-[14px] leading-7 text-secondary",
            Children = BuildInlineNodes(owner, p.Text),
        };

        private static Node BuildListBlock(DocsSite owner, DocsBlock.List list)
        {
            var items = new NodeList();
            for (int i = 0; i < list.Items.Count; i++)
            {
                var marker = list.Ordered
                    ? new Span
                    {
                        Class = "mt-0.5 inline-flex size-5 shrink-0 items-center justify-center rounded-full bg-surface-muted font-mono text-[11px] font-medium text-secondary",
                        Children = [new UIText((i + 1).ToString(CultureInfo.InvariantCulture))],
                    }
                    : new Span
                    {
                        Class = "mt-2.5 size-1.5 shrink-0 rounded-full bg-muted",
                    };

                items.Add(new Div
                {
                    Role = Role.ListItem,
                    Class = "flex items-start gap-2.5 text-[14px] leading-7 text-secondary",
                    Children =
                    [
                        marker,
                        new Div { Class = "flex-1 min-w-0", Children = BuildInlineNodes(owner, list.Items[i]) },
                    ],
                });
            }

            return new Div
            {
                Role = Role.List,
                Class = "flex flex-col gap-2 pl-0.5",
                Children = items,
            };
        }

        private static Node BuildCalloutBlock(DocsSite owner, DocsBlock.Callout c)
        {
            string tone = (c.Tone ?? "note").ToLowerInvariant();
            (AwAUI.Svg.SvgDocument icon, string borderBg, string iconColor) = tone switch
            {
                "warning" => (ArcIcons.TriangleAlert, "border-warning/30 bg-warning-subtle/70", "text-warning"),
                "tip" => (ArcIcons.Lightbulb, "border-success/30 bg-success-subtle/70", "text-success"),
                _ => (ArcIcons.Info, "border-accent/25 bg-accent-subtle/60", "text-accent"),
            };

            var callout = new Div
            {
                Class = BlockParts.Cn("flex items-start gap-3 rounded-[11px] border px-4 py-3.5", borderBg),
                Children =
                [
                    BlockParts.Glyph(icon, BlockParts.Cn("mt-0.5 size-4 shrink-0", iconColor)),
                    new Div
                    {
                        Class = "flex flex-1 flex-col gap-1 min-w-0",
                        Children =
                        [
                            new Div
                            {
                                Class = "text-[13px] font-semibold text-foreground",
                                Children = [new UIText(c.Title)],
                            },
                            new Div
                            {
                                Class = "text-[13px] leading-relaxed text-secondary",
                                Children = BuildInlineNodes(owner, c.Body),
                            },
                        ],
                    },
                ],
            };
            callout.Attributes["role"] = "note";
            callout.Attributes["aria-label"] = c.Title;
            callout.Attributes["data-slot"] = "arc-docs-callout";
            callout.Attributes["data-tone"] = tone;
            return callout;
        }

        private static Node BuildParamsBlock(DocsSite owner, DocsBlock.Params prms)
        {
            var containerChildren = new NodeList();
            if (!string.IsNullOrWhiteSpace(prms.Title))
            {
                containerChildren.Add(new Div
                {
                    Class = "pb-2 text-xs font-semibold uppercase tracking-wide text-muted",
                    Children = [new UIText(prms.Title)],
                });
            }

            // Visually-hidden header for screen readers
            var srHeader = new Span
            {
                Class = "sr-only",
                Children = [new UIText("Parameter name, type, requirement, and description")],
            };
            containerChildren.Add(srHeader);

            var listItems = new NodeList();
            for (int i = 0; i < prms.Items.Count; i++)
            {
                var p = prms.Items[i];
                var metaRow = new NodeList
                {
                    new Span
                    {
                        Class = "font-mono text-[13px] font-semibold text-foreground",
                        Children = [new UIText(p.Name)],
                    },
                    new Span
                    {
                        Class = "font-mono text-xs text-muted",
                        Children = [new UIText(p.Type)],
                    },
                };

                if (p.Required)
                {
                    var reqBadge = new Span
                    {
                        Class = "inline-flex items-center rounded-[5px] border border-danger/25 bg-danger-subtle px-1.5 py-0.5 text-[10px] font-semibold text-danger",
                        Children = [new UIText("Required")],
                    };
                    reqBadge.Attributes["data-slot"] = "arc-docs-param-required";
                    metaRow.Add(reqBadge);
                }

                if (!string.IsNullOrWhiteSpace(p.DefaultValue))
                {
                    metaRow.Add(new Span
                    {
                        Class = "inline-flex items-center rounded-[5px] bg-surface-muted px-1.5 py-0.5 font-mono text-[10px] text-secondary",
                        Children = [new UIText("Default: " + p.DefaultValue)],
                    });
                }

                var row = new Div
                {
                    Role = Role.ListItem,
                    Class = "flex flex-col gap-1.5 border-t border-border-subtle py-3.5 min-w-0",
                    Children =
                    [
                        new Div { Class = "flex flex-wrap items-center gap-2", Children = metaRow },
                        new Div { Class = "text-[13px] leading-relaxed text-secondary", Children = BuildInlineNodes(owner, p.Description) },
                    ],
                };
                row.Attributes["data-slot"] = "arc-docs-param-" + p.Name;
                listItems.Add(row);
            }

            containerChildren.Add(new Div
            {
                Role = Role.List,
                Class = "flex flex-col border-b border-border-subtle",
                Children = listItems,
            });

            var wrapper = new Div
            {
                Class = "flex flex-col min-w-0",
                Children = containerChildren,
            };
            wrapper.Attributes["data-slot"] = "arc-docs-params";
            return wrapper;
        }

        private static Node BuildFeedbackSection(DocsSite owner, DocsPage page)
        {
            string stage = owner._feedbackStage.TryGetValue(page.Id, out var s) ? s : "ask";
            Node inner;

            if (stage == "thanks")
            {
                inner = new Div
                {
                    Class = "flex items-center gap-2 text-xs font-medium text-foreground",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Check, "size-4 text-success shrink-0"),
                        new UIText("Thanks for your feedback — we read every note."),
                    ],
                };
            }
            else if (stage == "comment")
            {
                string draft = owner._feedbackDraft.TryGetValue(page.Id, out var d) ? d : "";
                var area = new UITextArea
                {
                    Ref = owner._feedbackCommentRef,
                    Value = draft,
                    Placeholder = "What was missing or unclear? (⌘Enter to send, Esc to cancel)",
                    Class = "w-full min-h-[76px] rounded-[9px] border border-border bg-surface p-2.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-border-strong",
                    OnInput = e => owner.SetFeedbackDraft(e.Value),
                    OnKeyDown = e =>
                    {
                        bool isMod = (e.Modifiers & (KeyModifiers.Meta | KeyModifiers.Control)) != 0;
                        if (isMod && e.Key == "Enter")
                        {
                            e.PreventDefault();
                            owner.SubmitFeedback(false, owner._feedbackDraft.TryGetValue(page.Id, out var cur) ? cur : "");
                        }
                        else if (e.Key == "Escape")
                        {
                            e.PreventDefault();
                            owner.CancelNegativeFeedback();
                        }
                    },
                };
                area.Attributes["data-slot"] = "arc-docs-feedback-comment";
                area.Attributes["aria-label"] = "Feedback note";

                var cancelBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center rounded-[7px] px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    OnClick = _ => owner.CancelNegativeFeedback(),
                    Children = [new UIText("Cancel")],
                };
                cancelBtn.Attributes["type"] = "button";
                cancelBtn.Attributes["data-slot"] = "arc-docs-feedback-cancel";

                var sendBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1.5 rounded-[7px] bg-foreground px-3 text-xs font-medium text-background hover:opacity-90 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    OnClick = _ => owner.SubmitFeedback(false, owner._feedbackDraft.TryGetValue(page.Id, out var cur) ? cur : ""),
                    Children = [new UIText("Send feedback")],
                };
                sendBtn.Attributes["type"] = "button";
                sendBtn.Attributes["data-slot"] = "arc-docs-feedback-submit";

                inner = new Div
                {
                    Class = "flex flex-col gap-2.5 w-full",
                    Children =
                    [
                        new Div { Class = "text-xs font-medium text-foreground", Children = [new UIText("How can we improve this page?")] },
                        area,
                        new Div { Class = "flex items-center justify-end gap-2", Children = [cancelBtn, sendBtn] },
                    ],
                };
            }
            else
            {
                var yesBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-secondary hover:border-border-strong hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    OnClick = _ => owner.SubmitFeedback(true),
                    Children = [BlockParts.Glyph(ArcIcons.ThumbsUp, "size-3.5"), new UIText("Yes")],
                };
                yesBtn.Attributes["type"] = "button";
                yesBtn.Attributes["data-slot"] = "arc-docs-feedback-yes";

                var noBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-secondary hover:border-border-strong hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    OnClick = _ => owner.BeginNegativeFeedback(),
                    Children = [BlockParts.Glyph(ArcIcons.ThumbsDown, "size-3.5"), new UIText("No")],
                };
                noBtn.Attributes["type"] = "button";
                noBtn.Attributes["data-slot"] = "arc-docs-feedback-no";

                inner = new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-3 w-full",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Was this page helpful?")] },
                        new Div { Class = "flex items-center gap-2", Children = [yesBtn, noBtn] },
                    ],
                };
            }

            var box = new Div
            {
                Class = "mt-10 flex items-center rounded-[12px] border border-border-subtle bg-surface-raised/45 px-4 py-3.5",
                Children = [inner],
            };
            box.Attributes["data-slot"] = "arc-docs-feedback";
            return box;
        }

        private static Node BuildPrevNext(DocsSite owner, DocsPageEntry? prev, DocsPageEntry? next)
        {
            var cards = new NodeList();

            if (prev is { } p)
            {
                string prevId = p.Page.Id;
                var prevBtn = new UIButton
                {
                    Class = "flex flex-1 min-w-0 flex-col items-start gap-1 rounded-[11px] border border-border-subtle bg-surface p-3.5 text-left hover:border-border-strong hover:bg-surface-raised/60 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer transition-colors",
                    OnClick = _ => owner.NavigateToPage(prevId, viaPointer: true),
                    Children =
                    [
                        new Span
                        {
                            Class = "inline-flex items-center gap-1 text-[11px] font-medium text-muted",
                            Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3"), new UIText("Previous")],
                        },
                        new Span
                        {
                            Class = "truncate max-w-full text-[13px] font-semibold text-foreground",
                            Children = [new UIText(p.Page.Title)],
                        },
                    ],
                };
                prevBtn.Attributes["type"] = "button";
                prevBtn.Attributes["data-slot"] = "arc-docs-prev";
                cards.Add(prevBtn);
            }
            else
            {
                cards.Add(new Div { Class = "hidden @[620px]:block! flex-1" });
            }

            if (next is { } n)
            {
                string nextId = n.Page.Id;
                var nextBtn = new UIButton
                {
                    Class = "flex flex-1 min-w-0 flex-col items-end gap-1 rounded-[11px] border border-border-subtle bg-surface p-3.5 text-right hover:border-border-strong hover:bg-surface-raised/60 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer transition-colors",
                    OnClick = _ => owner.NavigateToPage(nextId, viaPointer: true),
                    Children =
                    [
                        new Span
                        {
                            Class = "inline-flex items-center gap-1 text-[11px] font-medium text-muted",
                            Children = [new UIText("Next"), BlockParts.Glyph(ArcIcons.ArrowRight, "size-3")],
                        },
                        new Span
                        {
                            Class = "truncate max-w-full text-[13px] font-semibold text-foreground",
                            Children = [new UIText(n.Page.Title)],
                        },
                    ],
                };
                nextBtn.Attributes["type"] = "button";
                nextBtn.Attributes["data-slot"] = "arc-docs-next";
                cards.Add(nextBtn);
            }
            else
            {
                cards.Add(new Div { Class = "hidden @[620px]:block! flex-1" });
            }

            var nav = new Div
            {
                Role = Role.Navigation,
                Class = "mt-6 flex flex-col @[620px]:flex-row! gap-3 pb-4",
                Children = cards,
            };
            nav.Attributes["aria-label"] = "Page navigation";
            nav.Attributes["data-slot"] = "arc-docs-prev-next";
            return nav;
        }

        internal static NodeList BuildInlineNodes(DocsSite owner, string text)
        {
            var segments = DocsSiteHelpers.ParseInline(text);
            var nodes = new NodeList();
            for (int i = 0; i < segments.Count; i++)
            {
                var seg = segments[i];
                switch (seg.Kind)
                {
                    case DocsInlineKind.Text:
                        nodes.Add(new UIText(seg.Text));
                        break;

                    case DocsInlineKind.Code:
                        nodes.Add(new Span
                        {
                            Class = "inline-block rounded-[5px] border border-border-subtle bg-surface-muted px-1.5 py-0.5 font-mono text-[12px] text-foreground leading-none",
                            Children = [new UIText(seg.Text)],
                        });
                        break;

                    case DocsInlineKind.Bold:
                        nodes.Add(new Span
                        {
                            Class = "font-semibold text-foreground",
                            Children = [new UIText(seg.Text)],
                        });
                        break;

                    case DocsInlineKind.Link:
                    {
                        string targetPage = string.IsNullOrEmpty(seg.TargetPageId) ? owner._activePageId : seg.TargetPageId;
                        string? targetHeading = seg.TargetHeadingId;
                        var linkBtn = new UIButton
                        {
                            Role = Role.Link,
                            Class = "inline-flex items-baseline align-baseline font-medium text-accent underline decoration-accent/40 underline-offset-2 hover:decoration-accent outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[3px] cursor-pointer",
                            OnClick = _ => owner.NavigateToPage(targetPage, targetHeading, viaPointer: true),
                            Children = [new UIText(seg.Text)],
                        };
                        linkBtn.Attributes["type"] = "button";
                        linkBtn.Attributes["data-slot"] = "arc-docs-inline-link";
                        linkBtn.Attributes["data-target"] = string.IsNullOrEmpty(targetHeading) ? targetPage : $"{targetPage}#{targetHeading}";
                        nodes.Add(linkBtn);
                        break;
                    }
                }
            }
            return nodes;
        }

        internal static Span BuildFixedLabelCell(string idleLabel, string activeLabel, bool isActive)
        {
            var idleSizer = new Span(idleLabel)
            {
                Class = "col-start-1 row-start-1 invisible select-none pointer-events-none whitespace-nowrap",
            };
            idleSizer.Attributes["aria-hidden"] = "true";

            var activeSizer = new Span(activeLabel)
            {
                Class = "col-start-1 row-start-1 invisible select-none pointer-events-none whitespace-nowrap",
            };
            activeSizer.Attributes["aria-hidden"] = "true";

            var visible = new Span(isActive ? activeLabel : idleLabel)
            {
                Class = "col-start-1 row-start-1 inline-flex items-center whitespace-nowrap",
            };

            return new Span
            {
                Class = "inline-grid items-center text-left",
                Children = [idleSizer, activeSizer, visible],
            };
        }
    }

    // ----------------------------------------------------------------- Tabbed Code Block Component (with Gliding Tab Pill & Syntax Highlighting)

    private sealed partial class CodeBlockView : Component
    {
        private readonly Ref<Element> _tabListRef = new();
        private readonly Ref<Element> _gliderRef = new();
        private readonly Dictionary<string, Ref<Element>> _tabRefs = new(StringComparer.Ordinal);
        private readonly KeyValuePair<string, string>[] _styleBuf = new KeyValuePair<string, string>[4];
        private bool _gliderReady;
        private float _gliderLeft;
        private float _gliderWidth;
        private float _gliderHeight;

        public DocsSite Owner { get; set; } = null!;
        public string BlockKey { get; set; } = "";
        public DocsBlock.Code Block { get; set; } = null!;
        public string ActiveLanguage { get; set; } = "curl";
        public string ActiveVersionId { get; set; } = "";
        public bool IsCopied { get; set; }
        public bool UseGlide { get; set; }

        private Ref<Element> GetTabRef(string lang)
        {
            if (!_tabRefs.TryGetValue(lang, out var r))
            {
                r = new Ref<Element>();
                _tabRefs[lang] = r;
            }
            return r;
        }

        protected override Node Build()
        {
            var owner = Owner;
            var samples = Block.Samples;
            if (samples.Count == 0) return new Fragment();

            var activeSample = DocsSiteHelpers.SelectCodeSample(samples, ActiveLanguage);
            string activeLang = activeSample.Language;
            bool useGlide = UseGlide;
            string tabListId = "arc-docs-code-tabs-" + BlockKey.Replace(':', '-');
            string panelId = "arc-docs-code-panel-" + BlockKey.Replace(':', '-');

            UseEffect(() =>
            {
                void Measure()
                {
                    if (!IsMounted) return;
                    if (_tabListRef.Current is not { IsAttached: true } listEl) return;
                    if (!_tabRefs.TryGetValue(activeLang, out var tRef) || tRef.Current is not { IsAttached: true } tabEl) return;

                    var lRect = listEl.BoundingRect;
                    var tRect = tabEl.BoundingRect;
                    if (!lRect.IsFinite || !tRect.IsFinite || tRect.Width <= 0f) return;

                    float left = tRect.Left - lRect.Left;
                    float width = tRect.Width;
                    float height = tRect.Height;
                    bool shouldGlide = _gliderReady && useGlide;

                    _gliderLeft = left;
                    _gliderWidth = width;
                    _gliderHeight = height;
                    _gliderReady = true;

                    if (_gliderRef.Current is { IsAttached: true } gliderEl)
                    {
                        gliderEl.SetAttributeOverride("data-glide", shouldGlide ? "true" : null);
                        _styleBuf[0] = new("transform", FormattableString.Invariant($"translateX({left:0.##}px)"));
                        _styleBuf[1] = new("width", FormattableString.Invariant($"{width:0.##}px"));
                        _styleBuf[2] = new("height", FormattableString.Invariant($"{height:0.##}px"));
                        _styleBuf[3] = new("opacity", "1");
                        gliderEl.SetStyleOverrides(_styleBuf);
                    }
                }

                Root?.RequestAfterLayout(Measure);
                return null;
            }, activeLang, samples.Count);

            // Header bar with tablist (roving tabindex + arrow/Home/End) + filename + Copy button
            var tabButtons = new NodeList();
            var glider = new Span
            {
                Key = "__arc-docs-code-glider",
                Ref = _gliderRef,
                Class = "arc-docs-glider pointer-events-none absolute top-0.5 bottom-0.5 left-0 z-0 rounded-[6px] border border-border bg-surface shadow-resting",
                Style = FormattableString.Invariant(
                    $"transform: translateX({_gliderLeft:0.##}px); width: {_gliderWidth:0.##}px; height: {(_gliderHeight > 0 ? _gliderHeight : 24f):0.##}px; opacity: {(_gliderReady ? "1" : "0")};"),
            };
            glider.Attributes["aria-hidden"] = "true";
            glider.Attributes["data-slot"] = "arc-docs-code-glider";
            tabButtons.Add(glider);

            for (int i = 0; i < samples.Count; i++)
            {
                var sample = samples[i];
                bool isSelected = string.Equals(sample.Language, activeLang, StringComparison.OrdinalIgnoreCase);
                int capturedIndex = i;
                string capturedLang = sample.Language;

                var tabBtn = new UIButton
                {
                    Id = tabListId + "-" + sample.Language,
                    Ref = GetTabRef(sample.Language),
                    Role = Role.Tab,
                    TabIndex = isSelected ? 0 : -1,
                    Class = BlockParts.Cn(
                        "relative z-10 inline-flex h-6 items-center rounded-[6px] px-2.5 text-[11px] font-medium outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer transition-colors",
                        isSelected ? "text-foreground" : "text-muted hover:text-foreground"),
                    OnClick = _ => owner.SelectLanguage(capturedLang, viaPointer: true),
                    OnKeyDown = e =>
                    {
                        int nextIdx = e.Key switch
                        {
                            "ArrowRight" => (capturedIndex + 1) % samples.Count,
                            "ArrowLeft" => (capturedIndex - 1 + samples.Count) % samples.Count,
                            "Home" => 0,
                            "End" => samples.Count - 1,
                            _ => -1,
                        };
                        if (nextIdx >= 0)
                        {
                            e.PreventDefault();
                            string nextLang = samples[nextIdx].Language;
                            owner.SelectLanguage(nextLang, viaPointer: false);
                            Root?.RequestAfterLayout(() => GetTabRef(nextLang).Current?.Focus());
                        }
                    },
                    Children = [new UIText(sample.Label)],
                };
                tabBtn.Attributes["type"] = "button";
                tabBtn.Attributes["aria-selected"] = isSelected ? "true" : "false";
                tabBtn.Attributes["aria-controls"] = panelId;
                tabBtn.Attributes["data-slot"] = "arc-docs-code-tab-" + sample.Language;
                tabButtons.Add(tabBtn);
            }

            var tabList = new Div
            {
                Ref = _tabListRef,
                Role = Role.TabList,
                Class = "relative isolate inline-flex items-center gap-0.5 rounded-[8px] bg-surface-muted/70 p-0.5",
                Children = tabButtons,
            };
            tabList.Attributes["aria-label"] = "Code sample languages";

            var headerLeft = new NodeList { tabList };
            if (!string.IsNullOrWhiteSpace(Block.Filename))
            {
                headerLeft.Add(new Span
                {
                    Class = "hidden @[520px]:inline! font-mono text-[11px] text-muted truncate",
                    Children = [new UIText(Block.Filename)],
                });
            }

            bool isCopied = IsCopied;
            var copyBtn = new UIButton
            {
                Class = "inline-flex h-7 shrink-0 items-center gap-1.5 rounded-[7px] px-2 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = _ => owner.CopyCodeSample(BlockKey, activeSample),
                Children =
                [
                    BlockParts.Glyph(isCopied ? ArcIcons.Check : ArcIcons.Copy, BlockParts.Cn("size-3.5", isCopied ? "text-success" : "text-muted")),
                    ArticleLeaf.BuildFixedLabelCell("Copy", "Copied", isCopied),
                ],
            };
            copyBtn.Attributes["type"] = "button";
            copyBtn.Attributes["aria-label"] = isCopied ? "Copied code sample" : "Copy code sample";
            copyBtn.Attributes["data-slot"] = "arc-docs-copy-code";

            var header = new Div
            {
                Class = "flex items-center justify-between gap-2 border-b border-border-subtle bg-surface-muted/35 px-3 py-2",
                Children =
                [
                    new Div { Class = "flex items-center gap-2.5 min-w-0", Children = headerLeft },
                    copyBtn,
                ],
            };

            // Code body with {{version}} substitution, single-regex syntax highlighting, and edge-to-edge highlighted lines
            string resolvedCode = DocsSiteHelpers.SubstituteVersion(activeSample.Code, ActiveVersionId).TrimEnd('\r', '\n');
            string[] lines = resolvedCode.Split('\n');
            HashSet<int>? highlightSet = activeSample.HighlightLines is { Count: > 0 } hl ? new HashSet<int>(hl) : null;

            var lineNodes = new NodeList();
            if (highlightSet is { Count: > 0 })
            {
                var srHl = new Span
                {
                    Class = "sr-only",
                    Children = [new UIText("Highlighted lines: " + string.Join(", ", activeSample.HighlightLines!))],
                };
                lineNodes.Add(srHl);
            }

            for (int i = 0; i < lines.Length; i++)
            {
                int lineNo = i + 1;
                string rawLine = lines[i].TrimEnd('\r');
                bool isHighlighted = highlightSet?.Contains(lineNo) == true;

                var tokens = DocsSiteHelpers.HighlightLine(rawLine);
                var tokenSpans = new NodeList();
                for (int t = 0; t < tokens.Count; t++)
                {
                    var tok = tokens[t];
                    tokenSpans.Add(new Span
                    {
                        Class = SyntaxTokenClass(tok.Kind),
                        Children = [new UIText(tok.Text)],
                    });
                }

                var lineRow = new Div
                {
                    Class = BlockParts.Cn(
                        "flex items-start px-3.5 py-0.5 font-mono text-[12px] leading-[1.65] whitespace-pre min-w-max",
                        isHighlighted ? "bg-accent-subtle/60 border-l-2 border-accent pl-[12px]" : null),
                    Children =
                    [
                        new Span
                        {
                            Class = "w-7 shrink-0 pr-3 text-right text-[11px] text-muted select-none",
                            Children = [new UIText(lineNo.ToString(CultureInfo.InvariantCulture))],
                        },
                        new Span { Class = "flex-1", Children = tokenSpans },
                    ],
                };
                if (isHighlighted)
                {
                    lineRow.Attributes["data-highlighted"] = "true";
                }
                lineNodes.Add(lineRow);
            }

            var panel = new Div
            {
                Id = panelId,
                Key = $"panel-{activeLang}-{ActiveVersionId}",
                Role = Role.TabPanel,
                TabIndex = 0,
                Class = "arc-docs-code-panel overflow-x-auto py-3 outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                Children = lineNodes,
            };
            panel.Attributes["aria-labelledby"] = tabListId + "-" + activeLang;
            panel.Attributes["aria-label"] = $"{activeSample.Label} code sample";
            panel.Attributes["data-slot"] = "arc-docs-code-panel";
            panel.Attributes["data-language"] = activeLang;

            var card = new Div
            {
                Class = "flex flex-col overflow-hidden rounded-[11px] border border-border bg-surface-raised/55",
                Children = [header, panel],
            };
            card.Attributes["data-slot"] = "arc-docs-code-block";
            return card;
        }

        private static string SyntaxTokenClass(DocsSyntaxKind kind) => kind switch
        {
            DocsSyntaxKind.Comment => "text-muted italic",
            DocsSyntaxKind.String => "text-success",
            DocsSyntaxKind.Keyword => "text-accent font-medium",
            DocsSyntaxKind.Number => "text-warning",
            DocsSyntaxKind.Flag => "text-accent",
            DocsSyntaxKind.Property => "text-foreground font-medium",
            _ => "text-secondary",
        };
    }
}

internal static class DocsNodeExtensions
{
    public static ElementNode AsElement(this Node node) => (ElementNode)node;
}
