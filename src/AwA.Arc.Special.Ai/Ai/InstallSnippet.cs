using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>JavaScript package manager selector for <see cref="InstallSnippet"/>.</summary>
public enum InstallSnippetPackageManager
{
    Npm = 0,
    Pnpm = 1,
    Yarn = 2,
    Bun = 3,
}

/// <summary>Key provisioning state in <see cref="InstallSnippet"/>.</summary>
public enum InstallSnippetKeyState
{
    Placeholder = 0,
    Generating = 1,
    Ready = 2,
}

/// <summary>One SDK framework tab inside <see cref="InstallSnippet"/>.</summary>
public sealed record InstallSnippetFramework(
    string Id,
    string Name,
    bool UsesJsPackageManager,
    string PackageName,
    string InstallCommand,
    string FileName,
    string CodeTemplate);

/// <summary>
/// Interactive SDK quickstart card with framework tabs, package manager switcher, live API key generation
/// injected into the snippet, and one-click copy buttons.
/// </summary>
public sealed partial class InstallSnippet : Component
{
    private const string KeyAlphabet = "abcdefghijklmnopqrstuvwxyz0123456789";

    private static readonly IReadOnlyList<InstallSnippetFramework> s_defaultFrameworks =
    [
        new(
            "node",
            "Node.js",
            true,
            "@arc-ai/sdk",
            "npm install @arc-ai/sdk",
            "index.ts",
            "import { ArcClient } from '@arc-ai/sdk';\n\nconst client = new ArcClient({ apiKey: '{{KEY}}' });\nconst res = await client.responses.create({\n  model: 'arc-sonnet-4',\n  input: 'Summarize the Q3 release metrics.'\n});\nconsole.log(res.output_text);"),
        new(
            "python",
            "Python",
            false,
            "arc-ai",
            "pip install arc-ai",
            "main.py",
            "from arc_ai import ArcClient\n\nclient = ArcClient(api_key=\"{{KEY}}\")\nres = client.responses.create(\n    model=\"arc-sonnet-4\",\n    input=\"Summarize the Q3 release metrics.\",\n)\nprint(res.output_text)"),
        new(
            "go",
            "Go",
            false,
            "github.com/arc-ai/arc-go",
            "go get github.com/arc-ai/arc-go",
            "main.go",
            "client := arc.NewClient(arc.WithAPIKey(\"{{KEY}}\"))\nres, err := client.Responses.Create(ctx, arc.Request{\n    Model: \"arc-sonnet-4\",\n    Input: \"Summarize the Q3 release metrics.\",\n})\nfmt.Println(res.OutputText)"),
    ];

    private static readonly InstallSnippetPackageManager[] s_managers =
    [
        InstallSnippetPackageManager.Npm,
        InstallSnippetPackageManager.Pnpm,
        InstallSnippetPackageManager.Yarn,
        InstallSnippetPackageManager.Bun,
    ];

    private readonly State<string> _frameworkId = new("node");
    private readonly State<InstallSnippetPackageManager> _pm = new(InstallSnippetPackageManager.Npm);
    private readonly State<string?> _currentKey = new((string?)null);
    private readonly State<InstallSnippetKeyState> _keyState = new(InstallSnippetKeyState.Placeholder);
    private readonly State<string?> _copiedTarget = new((string?)null);

    private IDisposable? _keyTimer;
    private IDisposable? _copyTimer;
    private bool _synced;
    private int _keyCounter;

    /// <summary>Card heading.</summary>
    public string Title { get; set; } = "Quickstart SDK";

    /// <summary>Short subtitle under the title.</summary>
    public string Description { get; set; } = "Install the client, provision a scoped key, and run your first request.";

    /// <summary>SDK version pill text.</summary>
    public string Version { get; set; } = "v2.4.0";

    /// <summary>Framework tabs; defaults to Node.js, Python, and Go.</summary>
    public IReadOnlyList<InstallSnippetFramework>? Frameworks { get; set; }

    /// <summary>Initially selected framework id.</summary>
    public string? SelectedFramework { get; set; }

    /// <summary>Initial JavaScript package manager.</summary>
    public InstallSnippetPackageManager PackageManager { get; set; } = InstallSnippetPackageManager.Npm;

    /// <summary>Optional pre-supplied API key.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Placeholder token shown before generating a key.</summary>
    public string KeyPlaceholder { get; set; } = "ARC_API_KEY";

    /// <summary>Optional synchronous custom key factory.</summary>
    public Func<string>? KeyGenerator { get; set; }

    /// <summary>Invoked when the user switches frameworks.</summary>
    public Action<string>? OnFrameworkChanged { get; set; }

    /// <summary>Invoked when the user switches JS package managers.</summary>
    public Action<InstallSnippetPackageManager>? OnPackageManagerChanged { get; set; }

    /// <summary>Invoked when a new API key is generated.</summary>
    public Action<string>? OnKeyGenerated { get; set; }

    /// <summary>Invoked when the user copies a command or snippet (target, text).</summary>
    public Action<string, string>? OnCopied { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _keyTimer?.Dispose();
        _keyTimer = null;
        _copyTimer?.Dispose();
        _copyTimer = null;
    }

    private IReadOnlyList<InstallSnippetFramework> EffectiveFrameworks => Frameworks is { Count: > 0 } ? Frameworks : s_defaultFrameworks;

    private InstallSnippetFramework ResolveFramework(string id)
    {
        var list = EffectiveFrameworks;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.OrdinalIgnoreCase)) return list[i];
        }
        return list[0];
    }

    private static string FormatInstallCommand(InstallSnippetFramework fw, InstallSnippetPackageManager pm)
    {
        if (!fw.UsesJsPackageManager) return fw.InstallCommand;
        return pm switch
        {
            InstallSnippetPackageManager.Pnpm => "pnpm add " + fw.PackageName,
            InstallSnippetPackageManager.Yarn => "yarn add " + fw.PackageName,
            InstallSnippetPackageManager.Bun => "bun add " + fw.PackageName,
            _ => "npm install " + fw.PackageName,
        };
    }

    private static string ManagerLabel(InstallSnippetPackageManager pm) => pm switch
    {
        InstallSnippetPackageManager.Pnpm => "pnpm",
        InstallSnippetPackageManager.Yarn => "yarn",
        InstallSnippetPackageManager.Bun => "bun",
        _ => "npm",
    };

    private string CreateDemoKey()
    {
        if (KeyGenerator is not null) return KeyGenerator();
        _keyCounter++;
        int seed = 7331 + _keyCounter * 97;
        char[] buf = new char[20];
        for (int i = 0; i < buf.Length; i++)
        {
            seed = unchecked(seed * 1103515245 + 12345);
            int idx = (seed >> 16) & 0x7FFF;
            buf[i] = KeyAlphabet[idx % KeyAlphabet.Length];
        }
        return "demo_" + new string(buf);
    }

    private void GenerateKey()
    {
        _keyTimer?.Dispose();
        _keyTimer = null;
        _keyState.Value = InstallSnippetKeyState.Generating;

        var clock = Root?.Clock;
        if (clock is null)
        {
            CommitKey();
            return;
        }

        _keyTimer = clock.Schedule(TimeSpan.FromMilliseconds(550), () =>
        {
            _keyTimer = null;
            if (!IsMounted) return;
            CommitKey();
        });
    }

    private void CommitKey()
    {
        string key = CreateDemoKey();
        _currentKey.Value = key;
        _keyState.Value = InstallSnippetKeyState.Ready;
        OnKeyGenerated?.Invoke(key);
    }

    private void CopyText(string target, string value)
    {
        if (Root?.Input.Clipboard is { } clipboard)
        {
            _ = clipboard.SetTextAsync(value);
        }
        _copiedTarget.Value = target;
        OnCopied?.Invoke(target, value);

        _copyTimer?.Dispose();
        _copyTimer = null;
        if (Root?.Clock is { } clock)
        {
            _copyTimer = clock.Schedule(TimeSpan.FromMilliseconds(1600), () =>
            {
                _copyTimer = null;
                if (IsMounted && string.Equals(_copiedTarget.Peek(), target, StringComparison.Ordinal))
                {
                    _copiedTarget.Value = null;
                }
            });
        }
    }

    protected override Node Build()
    {
        if (!_synced)
        {
            _synced = true;
            _frameworkId.Value = SelectedFramework ?? EffectiveFrameworks[0].Id;
            _pm.Value = PackageManager;
            if (!string.IsNullOrWhiteSpace(ApiKey))
            {
                _currentKey.Value = ApiKey;
                _keyState.Value = InstallSnippetKeyState.Ready;
            }
        }

        var fw = ResolveFramework(_frameworkId.Value);
        var pm = _pm.Value;
        var keyState = _keyState.Value;
        string displayKey = _currentKey.Value ?? KeyPlaceholder;
        string? copied = _copiedTarget.Value;

        string installCmd = FormatInstallCommand(fw, pm);
        string codeText = fw.CodeTemplate.Replace("{{KEY}}", displayKey, StringComparison.Ordinal);

        // Framework tabs
        var fwTabs = new NodeList();
        foreach (var item in EffectiveFrameworks)
        {
            bool active = string.Equals(item.Id, fw.Id, StringComparison.Ordinal);
            var tab = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex h-8 items-center gap-1.5 rounded-pill px-3 text-xs font-medium transition-colors cursor-pointer",
                    active
                        ? "bg-accent text-accent-foreground"
                        : "border border-border-subtle bg-surface-muted text-secondary hover:text-foreground"),
                OnClick = _ =>
                {
                    _frameworkId.Value = item.Id;
                    OnFrameworkChanged?.Invoke(item.Id);
                },
                Children =
                [
                    ArcSpecialAiParts.Glyph(item.Id switch
                    {
                        "node" => ArcIcons.Server,
                        "go" => ArcIcons.Zap,
                        _ => ArcIcons.Terminal,
                    }, "size-3.5 shrink-0"),
                    new UIText(item.Name),
                ],
            };
            tab.Attributes["data-slot"] = "arc-install-snippet-framework";
            fwTabs.Add(tab);
        }

        // Package manager pills
        var pmPills = new NodeList();
        if (fw.UsesJsPackageManager)
        {
            foreach (var m in s_managers)
            {
                bool active = m == pm;
                var btn = new UIButton
                {
                    Class = ArcSpecialAiParts.Cn(
                        "rounded-pill px-2 py-0.5 text-[11px] font-medium cursor-pointer",
                        active ? "bg-surface text-foreground shadow-resting" : "text-muted hover:text-foreground"),
                    OnClick = _ =>
                    {
                        _pm.Value = m;
                        OnPackageManagerChanged?.Invoke(m);
                    },
                    Children = [new UIText(ManagerLabel(m))],
                };
                btn.Attributes["data-slot"] = "arc-install-snippet-pm";
                pmPills.Add(btn);
            }
        }

        bool copiedInstall = string.Equals(copied, "install", StringComparison.Ordinal);
        var copyInstallBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface px-2.5 text-[11px] text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => CopyText("install", installCmd),
            Children =
            [
                ArcSpecialAiParts.Glyph(copiedInstall ? ArcIcons.CopyCheck : ArcIcons.Copy, "size-3 shrink-0"),
                new UIText(copiedInstall ? "Copied" : "Copy"),
            ],
        };
        copyInstallBtn.Attributes["data-slot"] = "arc-install-snippet-copy-install";

        var keyBtn = new UIButton
        {
            Disabled = keyState == InstallSnippetKeyState.Generating,
            Class = "inline-flex h-7 items-center gap-1.5 rounded-pill bg-accent px-3 text-[11px] font-medium text-accent-foreground disabled:opacity-60 cursor-pointer",
            OnClick = _ => GenerateKey(),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Key, "size-3 shrink-0"),
                new UIText(keyState switch
                {
                    InstallSnippetKeyState.Generating => "Generating...",
                    InstallSnippetKeyState.Ready => "Regenerate key",
                    _ => "Generate demo key",
                }),
            ],
        };
        keyBtn.Attributes["data-slot"] = "arc-install-snippet-generate-key";

        bool copiedCode = string.Equals(copied, "code", StringComparison.Ordinal);
        var copyCodeBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface px-2.5 text-[11px] text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => CopyText("code", codeText),
            Children =
            [
                ArcSpecialAiParts.Glyph(copiedCode ? ArcIcons.CopyCheck : ArcIcons.Copy, "size-3 shrink-0"),
                new UIText(copiedCode ? "Copied" : "Copy snippet"),
            ],
        };
        copyCodeBtn.Attributes["data-slot"] = "arc-install-snippet-copy-code";

        var root = new Div
        {
            Children =
            [
                new Div
                {
                    Class = "flex items-start justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                                new UIText(Description) { Class = "text-xs text-muted" },
                            ],
                        },
                        new Span
                        {
                            Class = "rounded-pill border border-border-subtle bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-secondary tabular-nums",
                            Children = [new UIText(Version)],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new Div { Class = "flex flex-wrap items-center gap-1.5", Children = fwTabs },
                        fw.UsesJsPackageManager
                            ? new Div { Class = "inline-flex items-center gap-0.5 rounded-pill bg-surface-muted p-0.5", Children = pmPills }
                            : new Span(),
                    ],
                },
                // Step 1: Install
                new Div
                {
                    Class = "flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-background px-3 py-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex min-w-0 items-center gap-2 font-mono text-xs text-foreground",
                            Children =
                            [
                                new Span { Class = "text-muted select-none", Children = [new UIText("$")] },
                                new UIText(installCmd) { Class = "truncate" },
                            ],
                        },
                        copyInstallBtn,
                    ],
                },
                // Step 2: Key strip
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface-muted/60 px-3 py-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 text-xs",
                            Children =
                            [
                                new Span
                                {
                                    Class = ArcSpecialAiParts.Cn(
                                        "size-2 rounded-pill",
                                        keyState == InstallSnippetKeyState.Ready ? "bg-success" :
                                        keyState == InstallSnippetKeyState.Generating ? "bg-accent arc-ai-pulse" : "bg-muted"),
                                },
                                new UIText(keyState == InstallSnippetKeyState.Ready ? displayKey : "No key provisioned yet")
                                {
                                    Class = keyState == InstallSnippetKeyState.Ready ? "font-mono text-xs text-foreground" : "text-xs text-muted",
                                },
                            ],
                        },
                        keyBtn,
                    ],
                },
                // Step 3: Code
                new Div
                {
                    Class = "flex flex-col overflow-hidden rounded-panel border border-border-subtle bg-background",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between border-b border-border-subtle bg-surface-muted/50 px-3 py-1.5",
                            Children =
                            [
                                new UIText(fw.FileName) { Class = "font-mono text-[11px] text-secondary" },
                                copyCodeBtn,
                            ],
                        },
                        new Div
                        {
                            Class = "overflow-x-auto p-3 font-mono text-xs leading-relaxed text-foreground whitespace-pre",
                            Children = [new UIText(codeText)],
                        },
                    ],
                },
            ],
        };

        return ArcSpecialAiParts.Style(
            root,
            "arc-install-snippet",
            "flex w-full max-w-2xl flex-col gap-3 rounded-surface border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }
}
