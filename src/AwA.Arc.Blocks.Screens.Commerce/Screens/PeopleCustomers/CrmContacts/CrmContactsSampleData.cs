using System.Collections.Generic;

namespace AwA.Arc.Blocks;

/// <summary>
/// Built-in Vela CRM sample dataset (contacts, owners, deals across all 4 stages,
/// multi-day activity timelines, and follow-up tasks relative to <c>2026-11-12</c>).
/// </summary>
internal static class CrmContactsSampleData
{
    public static readonly string[] AllStatuses = ["Customer", "Lead", "Partner", "At risk"];

    public static IReadOnlyList<CrmOwner> CreateDefaultOwners() =>
    [
        new("Ryan Sullivan"),
        new("Hannah Walsh"),
        new("Marcus Johnson"),
    ];

    public static List<CrmContact> CreateDefaultContacts() =>
    [
        new(
            Id: "elena-rostova",
            Name: "Elena Rostova",
            Role: "VP of Platform Engineering",
            Company: "Stripe",
            Email: "elena.rostova@stripe.com",
            Phone: "+1 (415) 555-0142",
            Location: "San Francisco, CA",
            Owner: "Ryan Sullivan",
            Tag: "Customer",
            LastContact: "Today",
            Deals:
            [
                new("d-stripe-1", "Global Billing Seat Expansion", 84000m, 3, "2026-11-08"),
                new("d-stripe-2", "EMEA Sandbox Add-on", 28000m, 2, "2026-11-28"),
            ],
            Activity:
            [
                new("a-elena-1", "call", "Q4 expansion architecture sync", "10:15 AM",
                    Body: "Confirmed 180 additional engineering seats for EMEA rollout and reviewed SSO provisioning SLA.",
                    Author: "Ryan Sullivan", Date: "2026-11-12", Via: "Zoom"),
                new("a-elena-2", "email", "Signed order form for Global Billing expansion", "4:40 PM",
                    Body: "Procurement countersigned the multi-year addendum. Kickoff scheduled for Monday.",
                    Author: "Elena Rostova", Date: "2026-11-11", Via: "Gmail"),
                new("a-elena-3", "deal", "Moved Global Billing Seat Expansion to Won", "2:15 PM",
                    Body: "Closed-won at $84,000 ARR with annual upfront billing.",
                    Author: "Ryan Sullivan", Date: "2026-11-08", Via: "Vela"),
                new("a-elena-4", "note", "Executive sponsor notes", "11:20 AM",
                    Body: "Elena wants quarterly latency benchmarks bundled into QBR decks.",
                    Author: "Ryan Sullivan", Date: "2026-11-04", Via: "Vela"),
            ],
            LastContactAt: "2026-11-12",
            Starred: true,
            Brand: "Stripe",
            Domain: "stripe.com",
            Source: "Customer referral"),

        new(
            Id: "daniel-kim",
            Name: "Daniel Kim",
            Role: "Director of Developer Experience",
            Company: "GitHub",
            Email: "daniel.kim@github.com",
            Phone: "+1 (206) 555-0193",
            Location: "Seattle, WA",
            Owner: "Ryan Sullivan",
            Tag: "Customer",
            LastContact: "Yesterday",
            Deals:
            [
                new("d-gh-1", "Enterprise Audit Stream", 64000m, 3, "2026-11-05"),
                new("d-gh-2", "Copilot Telemetry Bridge", 42000m, 1, "2026-12-10"),
            ],
            Activity:
            [
                new("a-dan-1", "note", "Security review passed", "3:10 PM",
                    Body: "SOC 2 Type II and webhook signing verification cleared without exceptions.",
                    Author: "Ryan Sullivan", Date: "2026-11-11", Via: "Vela"),
                new("a-dan-2", "call", "Telemetry schema walkthrough", "1:00 PM",
                    Body: "Walked through streaming partition keys with Daniel's staff engineers.",
                    Author: "Ryan Sullivan", Date: "2026-11-09", Via: "Zoom"),
            ],
            LastContactAt: "2026-11-11",
            Starred: true,
            Brand: "GitHub",
            Domain: "github.com",
            Source: "Inbound web"),

        new(
            Id: "claire-dubois",
            Name: "Claire Dubois",
            Role: "Head of Creator Partnerships",
            Company: "Spotify",
            Email: "claire.dubois@spotify.com",
            Phone: "+46 8 555 0134",
            Location: "Stockholm, SE",
            Owner: "Hannah Walsh",
            Tag: "Lead",
            LastContact: "2d ago",
            Deals:
            [
                new("d-spot-1", "Podcast Attribution Suite", 56000m, 2, "2026-11-26"),
            ],
            Activity:
            [
                new("a-claire-1", "email", "Redlines on MSA section 8", "9:45 AM",
                    Body: "Legal team returned minor wording tweaks on data retention window.",
                    Author: "Claire Dubois", Date: "2026-11-10", Via: "Gmail"),
                new("a-claire-2", "call", "Pricing tier comparison", "11:30 AM",
                    Body: "Compared usage-based tier vs annual committed volume.",
                    Author: "Hannah Walsh", Date: "2026-11-07", Via: "Zoom"),
            ],
            LastContactAt: "2026-11-10",
            Starred: false,
            Brand: "Spotify",
            Domain: "spotify.com",
            Source: "LinkedIn"),

        new(
            Id: "marcus-vance",
            Name: "Marcus Vance",
            Role: "VP of Infrastructure",
            Company: "NVIDIA",
            Email: "mvance@nvidia.com",
            Phone: "+1 (408) 555-0176",
            Location: "Santa Clara, CA",
            Owner: "Ryan Sullivan",
            Tag: "Customer",
            LastContact: "3d ago",
            Deals:
            [
                new("d-nvda-1", "Cluster Fleet Observability", 95000m, 2, "2026-11-30"),
            ],
            Activity:
            [
                new("a-marcus-1", "deal", "Advanced Cluster Fleet Observability to Negotiation", "5:05 PM",
                    Body: "Technical POC completed across 4 DGX regions with 99.98% ingest reliability.",
                    Author: "Ryan Sullivan", Date: "2026-11-09", Via: "Vela"),
                new("a-marcus-2", "call", "Hardware procurement alignment", "2:30 PM",
                    Body: "Aligning contract start date with December fiscal allocation.",
                    Author: "Ryan Sullivan", Date: "2026-11-06", Via: "Zoom"),
            ],
            LastContactAt: "2026-11-09",
            Starred: true,
            Brand: "NVIDIA",
            Domain: "nvidia.com",
            Source: "Conference"),

        new(
            Id: "priya-nair",
            Name: "Priya Nair",
            Role: "Senior Engineering Manager",
            Company: "Netflix",
            Email: "pnair@netflix.com",
            Phone: "+1 (408) 555-0188",
            Location: "Los Gatos, CA",
            Owner: "Marcus Johnson",
            Tag: "At risk",
            LastContact: "18d ago",
            Deals:
            [
                new("d-nflx-1", "Playback Diagnostics Renewal", 72000m, 1, "2026-12-01"),
            ],
            Activity:
            [
                new("a-priya-1", "note", "Renewal escalation risk", "4:15 PM",
                    Body: "Team flagged slower dashboard query speeds during peak premiere spikes. Need engineering follow-up.",
                    Author: "Marcus Johnson", Date: "2026-10-25", Via: "Vela"),
                new("a-priya-2", "email", "Follow-up on support ticket #4418", "10:12 AM",
                    Body: "Shared index tuning patch notes and requested load test confirmation.",
                    Author: "Marcus Johnson", Date: "2026-10-22", Via: "Gmail"),
            ],
            LastContactAt: "2026-10-25",
            Starred: false,
            Brand: "Netflix",
            Domain: "netflix.com",
            Source: "Outbound"),

        new(
            Id: "oliver-grant",
            Name: "Oliver Grant",
            Role: "Staff Product Manager",
            Company: "Coinbase",
            Email: "oliver.grant@coinbase.com",
            Phone: "+1 (646) 555-0155",
            Location: "New York, NY",
            Owner: "Ryan Sullivan",
            Tag: "Lead",
            LastContact: "16d ago",
            Deals:
            [
                new("d-coin-1", "Institutional Custody Alerts", 38000m, 0, "2026-12-18"),
            ],
            Activity:
            [
                new("a-oliver-1", "call", "Discovery call on compliance alerting", "11:00 AM",
                    Body: "Needs real-time anomaly routing to Slack and PagerDuty with RBAC.",
                    Author: "Ryan Sullivan", Date: "2026-10-27", Via: "Zoom"),
            ],
            LastContactAt: "2026-10-27",
            Starred: false,
            Brand: "Coinbase",
            Domain: "coinbase.com",
            Source: "LinkedIn"),

        new(
            Id: "sophia-chen",
            Name: "Sophia Chen",
            Role: "Head of Growth Operations",
            Company: "Substack",
            Email: "sophia@substackinc.com",
            Phone: "+1 (415) 555-0129",
            Location: "San Francisco, CA",
            Owner: "Hannah Walsh",
            Tag: "Partner",
            LastContact: "Today",
            Deals:
            [
                new("d-sub-1", "Publisher Analytics Co-Sell", 32000m, 3, "2026-11-03"),
            ],
            Activity:
            [
                new("a-sophia-1", "email", "Joint webinar co-marketing brief", "8:50 AM",
                    Body: "Confirmed December 4 launch slot with 12k subscriber distribution.",
                    Author: "Sophia Chen", Date: "2026-11-12", Via: "Gmail"),
                new("a-sophia-2", "note", "Partner tier signed", "3:40 PM",
                    Body: "Added to Vela Strategic Partner directory with shared sandbox.",
                    Author: "Hannah Walsh", Date: "2026-11-03", Via: "Vela"),
            ],
            LastContactAt: "2026-11-12",
            Starred: true,
            Brand: "Substack",
            Domain: "substack.com",
            Source: "Partner intro"),

        new(
            Id: "lucas-meyer",
            Name: "Lucas Meyer",
            Role: "Principal Systems Architect",
            Company: "Stripe",
            Email: "lucas.meyer@stripe.com",
            Phone: "+353 1 555 0161",
            Location: "Dublin, IE",
            Owner: "Ryan Sullivan",
            Tag: "Customer",
            LastContact: "4d ago",
            Deals:
            [
                new("d-stripe-3", "Ledger Reconciliation API", 45000m, 1, "2026-12-12"),
            ],
            Activity:
            [
                new("a-lucas-1", "call", "API throughput sizing review", "10:30 AM",
                    Body: "Validated 12k req/s burst capacity in eu-west-1.",
                    Author: "Ryan Sullivan", Date: "2026-11-08", Via: "Zoom"),
            ],
            LastContactAt: "2026-11-08",
            Starred: false,
            Brand: "Stripe",
            Domain: "stripe.com",
            Source: "Customer referral"),

        new(
            Id: "amara-okafor",
            Name: "Amara Okafor",
            Role: "Director of Revenue Systems",
            Company: "Linear",
            Email: "amara@linear.app",
            Phone: "+44 20 7946 0192",
            Location: "London, UK",
            Owner: "Hannah Walsh",
            Tag: "Partner",
            LastContact: "5d ago",
            Deals:
            [
                new("d-lin-1", "Bi-Directional Issue Sync", 24000m, 2, "2026-11-24"),
            ],
            Activity:
            [
                new("a-amara-1", "note", "Webhook beta integration live", "2:05 PM",
                    Body: "Mutual customers can now link Linear cycles directly inside Vela records.",
                    Author: "Hannah Walsh", Date: "2026-11-07", Via: "Vela"),
            ],
            LastContactAt: "2026-11-07",
            Starred: false,
            Brand: null,
            Domain: "linear.app",
            Source: "Partner intro"),

        new(
            Id: "mateo-silva",
            Name: "Mateo Silva",
            Role: "VP of Engineering",
            Company: "Vercel",
            Email: "mateo@vercel.com",
            Phone: "+1 (512) 555-0148",
            Location: "Austin, TX",
            Owner: "Marcus Johnson",
            Tag: "Lead",
            LastContact: "21d ago",
            Deals:
            [
                new("d-vcl-1", "Edge Preview Telemetry", 34000m, 0, "2026-12-20"),
            ],
            Activity:
            [
                new("a-mateo-1", "email", "Requested sandbox credentials", "1:18 PM",
                    Body: "Interested in evaluating edge log retention ahead of Q1 planning.",
                    Author: "Mateo Silva", Date: "2026-10-22", Via: "Gmail"),
            ],
            LastContactAt: "2026-10-22",
            Starred: false,
            Brand: null,
            Domain: "vercel.com",
            Source: "LinkedIn"),

        new(
            Id: "hannah-lindqvist",
            Name: "Hannah Lindqvist",
            Role: "Staff Design Technologist",
            Company: "Figma",
            Email: "hlindqvist@figma.com",
            Phone: "+1 (415) 555-0199",
            Location: "San Francisco, CA",
            Owner: "Ryan Sullivan",
            Tag: "Customer",
            LastContact: "6d ago",
            Deals:
            [
                new("d-fig-1", "Design Systems Enterprise", 48000m, 3, "2026-11-02"),
            ],
            Activity:
            [
                new("a-hannah-1", "deal", "Design Systems Enterprise closed won", "4:20 PM",
                    Body: "Annual contract active for 95 designers and engineers.",
                    Author: "Ryan Sullivan", Date: "2026-11-06", Via: "Vela"),
            ],
            LastContactAt: "2026-11-06",
            Starred: false,
            Brand: null,
            Domain: "figma.com",
            Source: "Inbound web"),

        new(
            Id: "noah-alvarez",
            Name: "Noah Alvarez",
            Role: "Head of Enterprise Risk",
            Company: "Plaid",
            Email: "nalvarez@plaid.com",
            Phone: "+1 (212) 555-0131",
            Location: "New York, NY",
            Owner: "Marcus Johnson",
            Tag: "At risk",
            LastContact: "15d ago",
            Deals:
            [
                new("d-plaid-1", "Risk Scoring Pipeline", 52000m, 1, "2026-12-05"),
            ],
            Activity:
            [
                new("a-noah-1", "call", "Quarterly executive check-in", "3:00 PM",
                    Body: "Evaluating consolidation across three telemetry vendors before renewal.",
                    Author: "Marcus Johnson", Date: "2026-10-28", Via: "Zoom"),
            ],
            LastContactAt: "2026-10-28",
            Starred: false,
            Brand: null,
            Domain: "plaid.com",
            Source: "Outbound"),
    ];

    public static List<CrmTask> CreateDefaultTasks() =>
    [
        new("t-1", "Send latency benchmark deck to Priya", "priya-nair", "2026-11-10", Done: false),
        new("t-2", "Follow up on Coinbase security questionnaire", "oliver-grant", "2026-11-11", Done: false),
        new("t-3", "Finalize EMEA seat kickoff agenda", "elena-rostova", "2026-11-12", Done: false),
        new("t-4", "Return MSA redlines to Spotify legal", "claire-dubois", "2026-11-12", Done: false),
        new("t-5", "Review December fiscal start date with NVIDIA", "marcus-vance", "2026-11-14", Done: false),
        new("t-6", "Re-engage Mateo with edge preview sandbox", "mateo-silva", "2026-11-16", Done: false),
        new("t-7", "Share Q4 co-sell webinar deck", "sophia-chen", "2026-11-09", Done: true),
    ];
}
