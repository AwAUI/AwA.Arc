using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Custom domain setup: add domain, copyable DNS records (TXT/CNAME/A) with live check states (Valid/Missing/Misconfigured + fix) and SSL Issued.</summary>
public sealed partial class DomainVerify : Component
{
    public enum DnsRecordStatus { Pending, Valid, Missing, Misconfigured }

    public sealed record DnsRecord(
        string Id,
        string Type,
        string Host,
        string ExpectedValue,
        DnsRecordStatus Status,
        string? FixHint = null);

    private readonly State<string> _domain = new("docs.northstar.dev");
    private readonly State<string> _domainDraft = new("docs.northstar.dev");
    private readonly State<int> _checkPass = new(0); // 0=initial, 1=partial issues, 2=all verified + SSL
    private readonly State<int> _recheckCount = new(0);
    private readonly State<string?> _domainError = new((string?)null);
    private readonly State<List<DnsRecord>> _records = new(BuildRecords("docs.northstar.dev", 0));

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<DnsRecord> BuildRecords(string domain, int pass)
    {
        string sub = domain.Contains('.', StringComparison.Ordinal) ? domain.Split('.')[0] : "docs";
        return pass switch
        {
            1 =>
            [
                new("r1", "TXT", "_arc-verify." + domain, "arc-site-verification=9f2d8a4c1e", DnsRecordStatus.Valid),
                new("r2", "CNAME", sub, "edge.arc-dns.net", DnsRecordStatus.Misconfigured, "Found CNAME pointing to legacy.northstar.dev — update target to edge.arc-dns.net."),
                new("r3", "A", "@", "76.76.21.21", DnsRecordStatus.Missing, "Add an A record at apex (@) pointing to 76.76.21.21."),
            ],
            2 =>
            [
                new("r1", "TXT", "_arc-verify." + domain, "arc-site-verification=9f2d8a4c1e", DnsRecordStatus.Valid),
                new("r2", "CNAME", sub, "edge.arc-dns.net", DnsRecordStatus.Valid),
                new("r3", "A", "@", "76.76.21.21", DnsRecordStatus.Valid),
            ],
            _ =>
            [
                new("r1", "TXT", "_arc-verify." + domain, "arc-site-verification=9f2d8a4c1e", DnsRecordStatus.Pending),
                new("r2", "CNAME", sub, "edge.arc-dns.net", DnsRecordStatus.Pending),
                new("r3", "A", "@", "76.76.21.21", DnsRecordStatus.Pending),
            ],
        };
    }

    protected override Node Build()
    {
        string domain = _domain.Value;
        var records = _records.Value;
        bool allVerified = records.All(r => r.Status == DnsRecordStatus.Valid);

        var header = BlockParts.HeaderBar(
            "Custom domain verification",
            "Configure DNS records at your registrar to enable HTTPS on " + domain,
            allVerified
                ? new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("Verified · SSL Issued")] }
                : new Badge { Variant = BadgeVariant.Warning, ShowDot = true, Children = [new UIText("DNS Pending")] },
            ArcIcons.Globe);

        var domainForm = new Div
        {
            Class = "flex items-end gap-2.5 border-b border-border-subtle bg-surface-muted/30 px-5 py-4 flex-wrap",
            Children =
            [
                new Div
                {
                    Class = "flex-1 min-w-[220px]",
                    Children =
                    [
                        AppBlockHelpers.FieldLabel("Domain name", new ArcInput
                        {
                            Value = _domainDraft.Value,
                            ValueChanged = v => { _domainDraft.Value = v; _domainError.Value = null; },
                            OnSubmit = _ => UpdateDomain(),
                            Invalid = !string.IsNullOrEmpty(_domainError.Value),
                            Placeholder = "docs.yourdomain.com",
                            Size = ControlSize.Small,
                        }, error: _domainError.Value),
                    ],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => UpdateDomain(),
                    Children = [new UIText("Update domain")],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ =>
                    {
                        if (_checkPass.Value >= 2)
                        {
                            _recheckCount.Value++;
                            _records.Value = BuildRecords(domain, 2);
                        }
                        else
                        {
                            int nextPass = Math.Min(2, _checkPass.Value + 1);
                            _checkPass.Value = nextPass;
                            _recheckCount.Value = 0;
                            _records.Value = BuildRecords(domain, nextPass);
                        }
                    },
                    Children = [BlockParts.Glyph(ArcIcons.RefreshCw, "size-3.5"), new UIText(allVerified ? "Re-check DNS" : "Verify DNS records")],
                },
            ],
        };

        var recordRows = new NodeList();
        foreach (var rec in records)
        {
            string rid = rec.Id;
            var (badgeText, variant) = rec.Status switch
            {
                DnsRecordStatus.Valid => ("Valid", BadgeVariant.Success),
                DnsRecordStatus.Missing => ("Missing", BadgeVariant.Danger),
                DnsRecordStatus.Misconfigured => ("Misconfigured", BadgeVariant.Warning),
                _ => ("Pending", BadgeVariant.Default),
            };

            var stack = new NodeList
            {
                new Div
                {
                    Class = "flex items-center justify-between gap-3 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2.5 min-w-0 flex-wrap",
                            Children =
                            [
                                new Badge { Key = "type-" + rid, Variant = BadgeVariant.Outline, Children = [new UIText(rec.Type)] },
                                new Span { Class = "font-mono text-xs font-semibold text-foreground", Children = [new UIText(rec.Host)] },
                                BlockParts.Glyph(ArcIcons.ArrowRight, "size-3 text-muted"),
                                new Span { Class = "font-mono text-xs text-secondary break-all", Children = [new UIText(rec.ExpectedValue)] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2 shrink-0",
                            Children =
                            [
                                new Badge { Key = "st-" + rid, Variant = variant, ShowDot = true, Children = [new UIText(badgeText)] },
                                new CopyButton { Key = "cp-" + rid, Text = rec.ExpectedValue, Label = "Copy", CopiedLabel = "Copied" },
                            ],
                        },
                    ],
                },
            };

            if (!string.IsNullOrEmpty(rec.FixHint))
            {
                stack.Add(new Div
                {
                    Class = "mt-2 flex items-center gap-1.5 text-xs text-warning",
                    Children = [BlockParts.Glyph(ArcIcons.TriangleAlert, "size-3.5 shrink-0"), new UIText(rec.FixHint)],
                });
            }

            recordRows.Add(new Div
            {
                Class = "border-b border-border-subtle px-5 py-3.5 last:border-b-0",
                Children = stack,
            });
        }

        var body = new NodeList
        {
            header,
            domainForm,
            new Div { Class = "flex flex-col", Children = recordRows },
        };

        if (allVerified)
        {
            int rechecks = _recheckCount.Value;
            string recheckSuffix = rechecks > 0
                ? " Re-checked DNS (#" + rechecks.ToString(CultureInfo.InvariantCulture) + "): all 3 records remain healthy."
                : "";
            body.Add(new Div
            {
                Class = "p-5 pt-2",
                Children =
                [
                    new Alert
                    {
                        Tone = AlertTone.Success,
                        Title = "Domain verified & TLS certificate issued",
                        Description = "https://" + domain + " is live with Let's Encrypt TLS 1.3 and automatic renewal." + recheckSuffix,
                    },
                ],
            });
        }

        string? announcement = allVerified
            ? (_recheckCount.Value > 0
                ? "Re-checked DNS (#" + _recheckCount.Value.ToString(CultureInfo.InvariantCulture) + "): all records valid"
                : "Domain verified and SSL certificate issued")
            : null;
        body.Add(new BlockAnnouncer { Message = announcement });

        return BlockParts.Shell("arc-block-domain-verify", Class, Rest, body);
    }

    private void UpdateDomain()
    {
        string next = _domainDraft.Value.Trim();
        if (string.IsNullOrEmpty(next) || !next.Contains('.', StringComparison.Ordinal) || next.Contains(' ', StringComparison.Ordinal))
        {
            _domainError.Value = "Enter a valid domain name such as docs.yourdomain.com.";
            return;
        }
        _domainError.Value = null;
        _domain.Value = next;
        _checkPass.Value = 0;
        _recheckCount.Value = 0;
        _records.Value = BuildRecords(next, 0);
    }
}
