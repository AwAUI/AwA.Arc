using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

public sealed partial class CrmContacts
{
    /// <summary>New person modal dialog using Arc segmented controls for Status and Owner pickers.</summary>
    private sealed partial class NewPersonModalLeaf : Component
    {
        public CrmContacts Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            if (!o._newPersonOpen)
            {
                return new Div { Class = "hidden" };
            }

            var statusOptions = new List<SegmentedOption>(CrmContactsSampleData.AllStatuses.Length);
            for (int i = 0; i < CrmContactsSampleData.AllStatuses.Length; i++)
            {
                string st = CrmContactsSampleData.AllStatuses[i];
                statusOptions.Add(new SegmentedOption(st, st));
            }

            var owners = o.EffectiveOwners;
            var ownerOptions = new List<SegmentedOption>(owners.Count);
            for (int i = 0; i < owners.Count; i++)
            {
                ownerOptions.Add(new SegmentedOption(owners[i].Name, owners[i].Name));
            }

            var closeBtn = new UIButton
            {
                Class = "arc-crm-btn inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => o.CloseNewPersonModal(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Close new person dialog";
            closeBtn.Attributes["data-slot"] = "arc-crm-modal-close";

            var fields = new NodeList
            {
                BuildField("Full name *", o._draftName, "Jane Doe", v => o.SetDraftField("name", v), "arc-crm-new-name"),
                new Div
                {
                    Class = "grid grid-cols-1 @[440px]:grid-cols-2! gap-2.5",
                    Children =
                    [
                        BuildField("Role", o._draftRole, "VP of Engineering", v => o.SetDraftField("role", v), "arc-crm-new-role"),
                        BuildField("Company", o._draftCompany, "Stripe", v => o.SetDraftField("company", v), "arc-crm-new-company"),
                    ],
                },
                new Div
                {
                    Class = "grid grid-cols-1 @[440px]:grid-cols-2! gap-2.5",
                    Children =
                    [
                        BuildField("Email", o._draftEmail, "jane@company.com", v => o.SetDraftField("email", v), "arc-crm-new-email"),
                        BuildField("Phone", o._draftPhone, "+1 (415) 555-0100", v => o.SetDraftField("phone", v), "arc-crm-new-phone"),
                    ],
                },
                new Div
                {
                    Class = "grid grid-cols-1 @[440px]:grid-cols-2! gap-2.5",
                    Children =
                    [
                        BuildField("Location", o._draftLocation, "San Francisco, CA", v => o.SetDraftField("location", v), "arc-crm-new-location"),
                        BuildField("Source", o._draftSource, "LinkedIn", v => o.SetDraftField("source", v), "arc-crm-new-source"),
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new Span { Class = "text-[11px] font-medium text-secondary", Children = [new UIText("Status")] },
                        new SegmentedControl
                        {
                            Options = statusOptions,
                            Value = o._draftTag,
                            ValueChanged = v => o.SetDraftField("tag", v),
                            Size = ControlSize.Small,
                            FullWidth = true,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new Span { Class = "text-[11px] font-medium text-secondary", Children = [new UIText("Owner")] },
                        new SegmentedControl
                        {
                            Options = ownerOptions,
                            Value = o._draftOwner,
                            ValueChanged = v => o.SetDraftField("owner", v),
                            Size = ControlSize.Small,
                            FullWidth = true,
                        },
                    ],
                },
            };

            if (!string.IsNullOrEmpty(o._draftError))
            {
                fields.Add(new Span
                {
                    Class = "text-xs font-medium text-danger",
                    Children = [new UIText(o._draftError)],
                });
            }

            var cancelBtn = new UIButton
            {
                Class = "arc-crm-btn inline-flex h-8 items-center justify-center rounded-[8px] border border-border bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => o.CloseNewPersonModal(),
                Children = [new UIText("Cancel")],
            };
            cancelBtn.Attributes["type"] = "button";

            var submitBtn = new UIButton
            {
                Class = "arc-crm-btn inline-flex h-8 items-center justify-center rounded-[8px] bg-foreground px-3.5 text-xs font-medium text-background hover:opacity-90 cursor-pointer",
                OnClick = _ => o.SubmitNewPerson(),
                Children = [new UIText("Create person")],
            };
            submitBtn.Attributes["type"] = "button";
            submitBtn.Attributes["data-slot"] = "arc-crm-create-submit";

            var dialog = new Div
            {
                Role = Role.Dialog,
                AriaLabel = "New person",
                Class = "arc-crm-menu flex w-[480px] max-w-[calc(100%-24px)] max-h-[calc(100%-24px)] flex-col overflow-hidden rounded-[14px] border border-border bg-surface shadow-floating",
                OnPointerDown = e => e.StopPropagation(),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between border-b border-border-subtle px-4 py-3 shrink-0",
                        Children =
                        [
                            new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("New person")] },
                            closeBtn,
                        ],
                    },
                    new Div { Class = "flex flex-1 flex-col gap-3 overflow-y-auto p-4 min-h-0", Children = fields },
                    new Div
                    {
                        Class = "flex items-center justify-end gap-2 border-t border-border-subtle px-4 py-3 shrink-0",
                        Children = [cancelBtn, submitBtn],
                    },
                ],
            };
            dialog.Attributes["data-slot"] = "arc-crm-new-person-modal";

            return new Div
            {
                Class = "absolute inset-0 z-50 flex items-center justify-center bg-scrim p-3",
                OnPointerDown = _ => o.CloseNewPersonModal(),
                Children = [dialog],
            };
        }

        private static Node BuildField(string label, string value, string placeholder, Action<string> onChanged, string slot)
        {
            var rest = new AttributeDictionary();
            rest["data-slot"] = slot;
            rest["aria-label"] = label;

            return new Div
            {
                Class = "flex flex-col gap-1 min-w-0",
                Children =
                [
                    new Span { Class = "text-[11px] font-medium text-secondary", Children = [new UIText(label)] },
                    new Input
                    {
                        Value = value,
                        ValueChanged = onChanged,
                        Placeholder = placeholder,
                        Size = ControlSize.Small,
                        Class = "h-8 text-xs rounded-[8px]",
                        Rest = rest,
                    },
                ],
            };
        }
    }

    /// <summary>Floating bottom toast notification with Undo support for destructive bulk deletes.</summary>
    private sealed partial class ToastLeaf : Component
    {
        public CrmContacts Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var o = Owner;
            if (string.IsNullOrEmpty(o._toastText))
            {
                return new Div { Class = "hidden" };
            }

            var items = new NodeList
            {
                new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(o._toastText)] },
            };

            if (o._toastUndo is not null)
            {
                var undoBtn = new UIButton
                {
                    Class = "arc-crm-btn inline-flex h-7 items-center gap-1 rounded-[6px] border border-border bg-surface px-2 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer shrink-0",
                    OnClick = _ => o.InvokeToastUndo(),
                    Children = [BlockParts.Glyph(ArcIcons.Undo2, "size-3"), new UIText("Undo")],
                };
                undoBtn.Attributes["type"] = "button";
                undoBtn.Attributes["data-slot"] = "arc-crm-toast-undo";
                items.Add(undoBtn);
            }

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-6 items-center justify-center rounded-[6px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer shrink-0",
                OnClick = _ => o.DismissToast(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Dismiss notice";
            closeBtn.Attributes["data-slot"] = "arc-crm-toast-dismiss";
            items.Add(closeBtn);

            var toast = new Div
            {
                Class = "arc-crm-menu pointer-events-auto flex max-w-[420px] items-center gap-2.5 rounded-[10px] border border-border bg-surface-raised px-3 py-2 shadow-floating",
                Children = items,
            };
            toast.Attributes["data-slot"] = "arc-crm-toast";

            return new Div
            {
                Class = "pointer-events-none absolute right-0 bottom-3 left-0 z-30 flex justify-center px-4",
                Children = [toast],
            };
        }
    }
}
