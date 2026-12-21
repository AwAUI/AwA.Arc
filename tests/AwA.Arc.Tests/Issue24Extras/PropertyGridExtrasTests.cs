using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using AwA.Arc;
using AwAUI;

namespace AwA.Arc.Tests.Issue24Extras;

[Collection("ArcTheme")]
public sealed class PropertyGridExtrasTests
{
    private sealed class DemoSettings : INotifyPropertyChanged
    {
        private string _name = "Inspector";
        private int _port = 8080;

        public string Name
        {
            get => _name;
            set
            {
                if (_name == value) return;
                _name = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
            }
        }

        public int Port
        {
            get => _port;
            set
            {
                if (_port == value) return;
                _port = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Port)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public int SubscriberCount => PropertyChanged?.GetInvocationList().Length ?? 0;
    }

    [Fact]
    public void PropertyGrid_ObjectBinding_InpcSync_AndCleanDispose()
    {
        var model = new DemoSettings();
        using var binding = new PropertyGridObjectBinding<DemoSettings>(
            model,
            [
                new PropertyGridPropertyBinding<DemoSettings>
                {
                    Key = "name",
                    Label = "Service Name",
                    Kind = PropertyGridKind.Text,
                    Getter = m => m.Name,
                    Setter = (m, v) => m.Name = Convert.ToString(v) ?? "",
                    DefaultValue = "Inspector",
                    PropertyName = nameof(DemoSettings.Name),
                },
                new PropertyGridPropertyBinding<DemoSettings>
                {
                    Key = "port",
                    Label = "Port",
                    Kind = PropertyGridKind.Number,
                    Getter = m => (double)m.Port,
                    Setter = (m, v) => m.Port = Convert.ToInt32(v),
                    DefaultValue = 8080.0,
                    Min = 1,
                    Max = 65535,
                    PropertyName = nameof(DemoSettings.Port),
                    Validate = v => Convert.ToDouble(v) < 1024 ? "Use port >= 1024" : null,
                },
            ]);

        Assert.Equal(1, model.SubscriberCount);

        using var host = new ArcTestHost(width: 600f, height: 600f);
        PropertyGrid? grid = null;
        host.Mount(new PropertyGrid
        {
            Source = binding,
            OnReady = g => grid = g,
        });

        Assert.NotNull(grid);
        Assert.Equal(2, grid!.RealizedRowCount);

        // External INPC update refreshes grid & triggers validation error
        model.Port = 80;
        host.Frame();
        Assert.Equal(1, grid.ErrorCount);
        var summary = host.FindBySlot("arc-property-grid-error-summary")!;
        Assert.Contains("1 error", summary.TextContent, StringComparison.Ordinal);
        Assert.Contains("Use port >= 1024", host.FindBySlot("arc-property-grid-error")!.TextContent, StringComparison.Ordinal);

        // Toolbar Reset All restores default port and clears error
        host.Click(host.FindBySlot("arc-property-grid-reset-all")!);
        Assert.Equal(8080, model.Port);
        Assert.Equal(0, grid.ErrorCount);

        // Disposing binding cleanly removes INPC handler
        binding.Dispose();
        Assert.Equal(0, model.SubscriberCount);
    }

    [Fact]
    public void PropertyGrid_NestedChildren_AndNewBuiltInEditors()
    {
        var items = new PropertyGridItem[]
        {
            new("transform", "Transform", PropertyGridKind.ReadOnly, "(0, 0)", "Scene")
            {
                Children =
                [
                    new("tx", "X", PropertyGridKind.Number, 0.0, "Scene", DefaultValue: 0.0, Min: -100, Max: 100),
                    new("ty", "Y", PropertyGridKind.Number, 0.0, "Scene", DefaultValue: 0.0, Min: -100, Max: 100),
                ],
            },
            new("region", "Region", PropertyGridKind.SearchableChoice, "us-east-1", "Cloud",
                Choices: ["us-east-1", "us-west-2", "eu-west-1", "eu-central-1", "ap-northeast-1", "ap-southeast-1", "ap-south-1"]),
            new("due", "Due Date", PropertyGridKind.Date, "2026-12-31", "Schedule"),
            new("meeting", "Meeting", PropertyGridKind.DateTime, "2026-12-31T10:30", "Schedule"),
            new("perms", "Permissions", PropertyGridKind.Flags, new[] { "Read" }, "Security",
                Choices: ["Read", "Write", "Delete"]),
            new("cert", "Certificate", PropertyGridKind.FilePath, "/etc/ssl/cert.pem", "Security")
            {
                FileFilter = "*.pem",
                OnBrowse = _ => "/opt/new/cert.pem",
            },
            new("tags", "Tags", PropertyGridKind.List, new[] { "alpha", "beta" }, "Metadata"),
        };

        using var host = new ArcTestHost(width: 640f, height: 820f);
        PropertyGrid? grid = null;
        var changes = new List<(string Key, object? Value)>();

        host.Mount(new PropertyGrid
        {
            Items = items,
            PropertyChanged = (k, v) => changes.Add((k, v)),
            OnReady = g => grid = g,
        });

        Assert.NotNull(grid);

        // Nested children start collapsed -> expand via expander button
        Assert.Equal(7, grid!.RealizedRowCount);
        host.Click(host.FindBySlot("arc-property-grid-expander")!);
        Assert.Equal(9, grid.RealizedRowCount);

        // SearchableChoice dropdown opens, filters, and selects
        host.Click(host.FindBySlot("arc-property-editor-searchable-choice")!);
        Assert.NotNull(host.FindBySlot("arc-property-editor-choice-menu"));
        var searchBox = host.FindBySlot("arc-property-editor-choice-search")!;
        host.Click(searchBox);
        host.TypeText("eu-central");
        var options = host.FindAllBySlot("arc-property-editor-choice-option");
        Assert.Single(options);
        host.Click(options[0]);
        Assert.Contains(changes, c => c.Key == "region" && string.Equals(c.Value as string, "eu-central-1", StringComparison.Ordinal));

        // Date & DateTime editors mounted
        Assert.NotNull(host.FindBySlot("arc-property-editor-date"));
        Assert.NotNull(host.FindBySlot("arc-property-editor-datetime"));

        // Flags toggle adds "Write"
        var writeFlag = host.FindAllBySlot("arc-property-editor-flag")
            .Single(f => string.Equals(f.GetAttribute("data-flag"), "Write", StringComparison.Ordinal));
        host.Click(writeFlag);
        Assert.Contains(changes, c => c.Key == "perms" && c.Value is IReadOnlyList<string> l && l.Contains("Write"));

        // FilePath browse hook
        host.Click(host.FindBySlot("arc-property-editor-filepath-browse")!);
        Assert.Contains(changes, c => c.Key == "cert" && string.Equals(c.Value as string, "/opt/new/cert.pem", StringComparison.Ordinal));

        // List editor add & remove
        Assert.Equal(2, host.FindAllBySlot("arc-property-editor-list-item").Count);
        host.Click(host.FindBySlot("arc-property-editor-list-add")!);
        Assert.Equal(3, host.FindAllBySlot("arc-property-editor-list-item").Count);
        host.Click(host.FindAllBySlot("arc-property-editor-list-remove")[0]);
        Assert.Equal(2, host.FindAllBySlot("arc-property-editor-list-item").Count);
    }
}
