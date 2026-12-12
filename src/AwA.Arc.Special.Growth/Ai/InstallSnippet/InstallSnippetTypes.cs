using System;
using System.Collections.Generic;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>JavaScript package manager selector for step 1 of <see cref="InstallSnippet"/>.</summary>
public enum InstallSnippetPackageManager
{
    /// <summary><c>npm install</c>.</summary>
    Npm = 0,

    /// <summary><c>pnpm add</c>.</summary>
    Pnpm = 1,

    /// <summary><c>yarn add</c>.</summary>
    Yarn = 2,

    /// <summary><c>bun add</c>.</summary>
    Bun = 3,
}

/// <summary>One of the three numbered steps of an <see cref="InstallSnippet"/>.</summary>
public enum InstallSnippetStep
{
    /// <summary>Step 1: install the SDK.</summary>
    Install = 0,

    /// <summary>Step 2: add the API key.</summary>
    Key = 1,

    /// <summary>Step 3: send the first request / event.</summary>
    Code = 2,
}

/// <summary>Key provisioning state in <see cref="InstallSnippet"/>.</summary>
public enum InstallSnippetKeyState
{
    /// <summary>No key has been provisioned yet (alias for <see cref="Idle"/>).</summary>
    Placeholder = 0,

    /// <summary>No key has been asked for yet (or the app passes its own key).</summary>
    Idle = 0,

    /// <summary>The key generator is running.</summary>
    Generating = 1,

    /// <summary>A key was generated and is in the snippets.</summary>
    Ready = 2,

    /// <summary>The key generator failed; the button reads Try again.</summary>
    Failed = 3,
}

/// <summary>
/// One snippet of an <see cref="InstallSnippetFramework"/>: the file it goes in, its code, and one line saying
/// what to do with it. Write <c>{{key}}</c> (or <c>{{KEY}}</c>) where the API key goes.
/// </summary>
public sealed record InstallSnippetFile(
    string? FileName,
    string? Code,
    string? Description = null,
    string? Language = null);

/// <summary>
/// One SDK framework tab inside <see cref="InstallSnippet"/>.
/// Backward-compatible with the 7-argument constructor while also supporting full 3-step
/// <see cref="InstallSnippetFile"/> definitions (<see cref="Install"/>, <see cref="Key"/>, <see cref="Code"/>)
/// matching official <c>TKCode.Arc.InstallSnippetFramework</c>.
/// </summary>
public sealed record InstallSnippetFramework(
    string Id,
    string Name,
    bool UsesJsPackageManager,
    string PackageName,
    string InstallCommand,
    string FileName,
    string CodeTemplate)
{
    /// <summary>Optional custom 24×24 stroked SVG mark; null uses the built-in mark for known ids.</summary>
    public SvgDocument? Mark { get; init; }

    /// <summary>Optional explicit step 1 snippet when <see cref="UsesJsPackageManager"/> is false.</summary>
    public InstallSnippetFile? Install { get; init; }

    /// <summary>Optional explicit step 2 snippet (where the API key goes, with <c>{{key}}</c>).</summary>
    public InstallSnippetFile? Key { get; init; }

    /// <summary>Optional explicit step 3 snippet (the code that sends the first request/event).</summary>
    public InstallSnippetFile? Code { get; init; }

    /// <summary>Optional step 1 description when installing packages via npm/pnpm/yarn/bun.</summary>
    public string? PackagesDescription { get; init; }

    /// <summary>Optional explicit highlighting language for step 3 (inferred from <see cref="FileName"/> when null).</summary>
    public string? Language { get; init; }

    /// <summary>Stable tab id (falls back to <see cref="Name"/> if <see cref="Id"/> is empty).</summary>
    internal string TabId => string.IsNullOrEmpty(Id) ? Name ?? string.Empty : Id;

    /// <summary>Whether step 1 uses the JS package manager switcher.</summary>
    internal bool UsesPackages => UsesJsPackageManager && !string.IsNullOrWhiteSpace(PackageName);

    /// <summary>Creates a framework tab using official 3-step <see cref="InstallSnippetFile"/> definitions.</summary>
    public static InstallSnippetFramework FromSteps(
        string id,
        string label,
        string? packages = null,
        InstallSnippetFile? install = null,
        InstallSnippetFile? key = null,
        InstallSnippetFile? code = null,
        string? packagesDescription = null,
        SvgDocument? mark = null)
    {
        bool usesPm = !string.IsNullOrWhiteSpace(packages);
        return new InstallSnippetFramework(
            id,
            label,
            usesPm,
            packages ?? string.Empty,
            install?.Code ?? (usesPm ? "npm install " + packages : string.Empty),
            code?.FileName ?? string.Empty,
            code?.Code ?? string.Empty)
        {
            Mark = mark,
            Install = install,
            Key = key,
            Code = code,
            PackagesDescription = packagesDescription,
            Language = code?.Language,
        };
    }
}

/// <summary>
/// A simulated SDK for an <see cref="InstallSnippet"/> that has no explicit <see cref="InstallSnippet.Frameworks"/>,
/// for demos and prototypes: the framework tabs it shows and the prefix of the keys its simulated Generate key invents
/// (nothing is created or sent, and step 2 says so).
/// </summary>
public sealed class InstallSnippetSimulation
{
    /// <summary>The framework tabs, in order (write <c>{{key}}</c> where the key goes).</summary>
    public IReadOnlyList<InstallSnippetFramework> Frameworks { get; set; } = [];

    /// <summary>The prefix of an invented key, such as <c>"demo_"</c>: make it obvious that the key is not real.</summary>
    public string KeyPrefix { get; set; } = InstallSnippetBuiltIns.DefaultKeyPrefix;
}

/// <summary>
/// Built-in framework presets, framework glyphs, and simulated key generation for <see cref="InstallSnippet"/>.
/// </summary>
public static class InstallSnippetBuiltIns
{
    /// <summary>Default simulated key generation delay (550 ms so quick interactions and tests settle promptly).</summary>
    public static readonly TimeSpan DefaultGenerateDelay = TimeSpan.FromMilliseconds(550);

    /// <summary>The prefix of a simulated key when no simulation specifies one.</summary>
    public const string DefaultKeyPrefix = "demo_";

    private const string KeyAlphabet = "abcdefghijklmnopqrstuvwxyz0123456789";

    /// <summary>Built-in default quickstart frameworks (Node.js, Python, Go, cURL, .NET).</summary>
    public static IReadOnlyList<InstallSnippetFramework> DefaultFrameworks { get; } =
    [
        InstallSnippetFramework.FromSteps(
            id: "node",
            label: "Node.js",
            packages: "@arc-ai/sdk",
            packagesDescription: "Install the TypeScript & Node.js SDK.",
            key: new InstallSnippetFile(
                ".env.local",
                "ARC_API_KEY={{key}}",
                "Export your scoped key so the client picks it up automatically.",
                "bash"),
            code: new InstallSnippetFile(
                "index.ts",
                "import { ArcClient } from '@arc-ai/sdk';\n\nconst client = new ArcClient({ apiKey: '{{key}}' });\nconst res = await client.responses.create({\n  model: 'arc-sonnet-4',\n  input: 'Summarize the Q3 release metrics.'\n});\nconsole.log(res.output_text);",
                "Send your first structured response request.",
                "ts")),
        InstallSnippetFramework.FromSteps(
            id: "python",
            label: "Python",
            install: new InstallSnippetFile(
                "Terminal",
                "pip install arc-ai",
                "Install the Python client from PyPI.",
                "bash"),
            key: new InstallSnippetFile(
                ".env",
                "ARC_API_KEY={{key}}",
                "Store your API key in your environment file.",
                "bash"),
            code: new InstallSnippetFile(
                "main.py",
                "from arc_ai import ArcClient\n\nclient = ArcClient(api_key=\"{{key}}\")\nres = client.responses.create(\n    model=\"arc-sonnet-4\",\n    input=\"Summarize the Q3 release metrics.\",\n)\nprint(res.output_text)",
                "Run your first completion in Python.",
                "python")),
        InstallSnippetFramework.FromSteps(
            id: "go",
            label: "Go",
            install: new InstallSnippetFile(
                "Terminal",
                "go get github.com/arc-ai/arc-go",
                "Add the Go module to your workspace.",
                "bash"),
            key: new InstallSnippetFile(
                ".env",
                "export ARC_API_KEY=\"{{key}}\"",
                "Export your API key in your shell environment.",
                "bash"),
            code: new InstallSnippetFile(
                "main.go",
                "client := arc.NewClient(arc.WithAPIKey(\"{{key}}\"))\nres, err := client.Responses.Create(ctx, arc.Request{\n    Model: \"arc-sonnet-4\",\n    Input: \"Summarize the Q3 release metrics.\",\n})\nfmt.Println(res.OutputText)",
                "Send your first typed request in Go.",
                "go")),
        InstallSnippetFramework.FromSteps(
            id: "curl",
            label: "cURL",
            install: new InstallSnippetFile(
                "Terminal",
                "curl --version",
                "Verify curl is available in your terminal.",
                "bash"),
            key: new InstallSnippetFile(
                "Terminal",
                "export ARC_API_KEY=\"{{key}}\"",
                "Export your API key for the Authorization header.",
                "bash"),
            code: new InstallSnippetFile(
                "Terminal",
                "curl https://api.arc-ai.dev/v1/responses \\\n  -H \"Authorization: Bearer {{key}}\" \\\n  -H \"Content-Type: application/json\" \\\n  -d '{\"model\":\"arc-sonnet-4\",\"input\":\"Summarize Q3 metrics.\"}'",
                "Call the REST endpoint directly from your shell.",
                "bash")),
        InstallSnippetFramework.FromSteps(
            id: "dotnet",
            label: ".NET",
            install: new InstallSnippetFile(
                "Terminal",
                "dotnet add package Arc.AI.Sdk",
                "Add the NuGet package to your .NET project.",
                "bash"),
            key: new InstallSnippetFile(
                "Terminal",
                "dotnet user-secrets set \"Arc:ApiKey\" \"{{key}}\"",
                "Store your API key safely with .NET user secrets.",
                "bash"),
            code: new InstallSnippetFile(
                "Program.cs",
                "using Arc.AI;\n\nvar client = new ArcClient(apiKey: \"{{key}}\");\nvar res = await client.Responses.CreateAsync(new(\n    Model: \"arc-sonnet-4\",\n    Input: \"Summarize the Q3 release metrics.\"));\nConsole.WriteLine(res.OutputText);",
                "Invoke the AOT-ready .NET client.",
                "csharp")),
    ];

    /// <summary>Creates a fresh <see cref="InstallSnippetSimulation"/> populated with the built-in SDKs.</summary>
    public static InstallSnippetSimulation CreateDefaultSimulation(string keyPrefix = DefaultKeyPrefix) => new()
    {
        Frameworks = DefaultFrameworks,
        KeyPrefix = string.IsNullOrEmpty(keyPrefix) ? DefaultKeyPrefix : keyPrefix,
    };

    /// <summary>Returns the built-in 24×24 stroked SVG mark for a known framework id, or null.</summary>
    public static SvgDocument? MarkOf(string? id) => id?.ToLowerInvariant() switch
    {
        "node" or "nodejs" or "js" or "ts" => ArcIcons.Server,
        "python" or "py" => ArcIcons.Code,
        "go" or "golang" => ArcIcons.Zap,
        "html" or "web" => ArcIcons.Globe,
        "curl" or "shell" or "bash" or "cli" => ArcIcons.Terminal,
        "dotnet" or "csharp" or "cs" => ArcIcons.Cpu,
        _ => null,
    };

    /// <summary>Generates a deterministic simulated key for the given sequence counter and prefix.</summary>
    internal static string CreateDeterministicKey(int counter, string prefix)
    {
        string p = string.IsNullOrEmpty(prefix) ? DefaultKeyPrefix : prefix;
        int seed = 7331 + counter * 97;
        Span<char> buf = stackalloc char[20];
        for (int i = 0; i < buf.Length; i++)
        {
            seed = unchecked(seed * 1103515245 + 12345);
            int idx = (seed >> 16) & 0x7FFF;
            buf[i] = KeyAlphabet[idx % KeyAlphabet.Length];
        }
        return p + new string(buf);
    }

    /// <summary>Generates a random simulated key using <paramref name="random"/> and <paramref name="prefix"/>.</summary>
    internal static string NewKey(Random random, string prefix)
    {
        string p = string.IsNullOrEmpty(prefix) ? DefaultKeyPrefix : prefix;
        Span<char> chars = stackalloc char[20];
        for (int i = 0; i < chars.Length; i++)
        {
            chars[i] = KeyAlphabet[random.Next(KeyAlphabet.Length)];
        }
        return p + new string(chars);
    }
}
