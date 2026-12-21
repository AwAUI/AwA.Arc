using AwA.Arc;
using AwAUI.UI;

namespace AwA.Arc.Tests.Issue24Primitives;

[Collection("ArcTheme")]
public sealed class StepperAndWizardTests
{
    [Fact]
    public void Stepper_RendersWarning_Skipped_CustomIcon_And_DisabledStep()
    {
        using var host = new ArcTestHost(width: 720f, height: 240f);
        int? clicked = null;

        host.Mount(new Stepper
        {
            ActiveIndex = 2,
            Steps =
            [
                new("Account", "Done", StepStatus.Completed),
                new("Optional", "Skipped", StepStatus.Skipped),
                new("Verify", "Needs check", StepStatus.Warning) { Icon = new Span("★") },
                new("Locked", "Unavailable", StepStatus.Pending) { IsDisabled = true },
            ],
            OnStepClick = i => clicked = i,
        });

        var items = host.FindAll(e => e.GetAttribute("role") == "listitem");
        Assert.Equal(4, items.Count);
        Assert.Equal("completed", items[0].GetAttribute("data-status"));
        Assert.Equal("skipped", items[1].GetAttribute("data-status"));
        Assert.Equal("warning", items[2].GetAttribute("data-status"));
        Assert.Equal("true", items[3].GetAttribute("aria-disabled"));

        var indicators = host.FindAllBySlot("arc-step-indicator");
        Assert.Equal("true", indicators[2].GetAttribute("data-custom-icon"));

        host.Click(items[3]);
        Assert.Null(clicked);
        host.Click(items[0]);
        Assert.Equal(0, clicked);
    }

    [Fact]
    public async Task Wizard_ValidatesSyncAndAsync_SupportsSkipLockCancel_And_SubmitsAsync()
    {
        using var host = new ArcTestHost(width: 820f, height: 520f);
        bool step1Valid = false;
        int asyncCallCount = 0;
        var asyncTcs = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var submitTcs = new TaskCompletionSource<WizardSubmitResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        bool finishFired = false;
        int skippedIdx = -1;
        Wizard? wizard = null;

        var steps = new WizardStep[]
        {
            new("info", "Info", () => new Text("Step 1 Body"))
            {
                Validate = () => step1Valid ? null : "Name is required.",
                ValidateAsync = async ct =>
                {
                    asyncCallCount++;
                    if (asyncCallCount == 1)
                    {
                        await Task.Delay(Timeout.InfiniteTimeSpan, ct);
                        return null;
                    }
                    return await asyncTcs.Task;
                },
            },
            new("extras", "Extras", () => new Text("Optional Step"))
            {
                CanSkip = true,
            },
            new("confirm", "Confirm", () => new Text("Final Review")),
        };

        host.Mount(new Wizard
        {
            Steps = steps,
            OnStepSkipped = i => skippedIdx = i,
            OnFinishAsync = _ => submitTcs.Task,
            OnFinish = () => finishFired = true,
            CompletedContent = new Text("All done!"),
            OnReady = w => wizard = w,
        });

        Assert.NotNull(wizard);
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");

        // Sync validation fails
        Assert.False(await wizard!.NextAsync());
        host.Frame();
        Assert.Equal(0, wizard.CurrentIndex);
        Assert.Equal("Name is required.", wizard.CurrentError);
        Assert.NotNull(host.FindBySlot("arc-wizard-error"));

        // Async validation enters busy state and supports cancellation
        step1Valid = true;
        var firstNext = wizard.NextAsync();
        host.Frame();
        Assert.Equal(WizardState.Validating, wizard.CurrentState);
        Assert.NotNull(host.FindBySlot("arc-wizard-busy"));

        wizard.CancelPendingOperation();
        Assert.False(await firstNext);
        host.Frame();
        Assert.Equal(WizardState.Idle, wizard.CurrentState);
        Assert.Equal(0, wizard.CurrentIndex);

        // Second async validation succeeds and advances
        var secondNext = wizard.NextAsync();
        asyncTcs.SetResult(null);
        Assert.True(await secondNext);
        host.Frame();
        Assert.Equal(1, wizard.CurrentIndex);
        Assert.Equal(StepStatus.Completed, wizard.GetStepStatus("info"));

        // Skip optional step
        host.Click(host.FindBySlot("arc-wizard-skip")!);
        Assert.Equal(1, skippedIdx);
        Assert.Equal(StepStatus.Skipped, wizard.GetStepStatus("extras"));
        Assert.Equal(2, wizard.CurrentIndex);

        // Final async submit lifecycle
        var finishTask = wizard.FinishAsync();
        host.Frame();
        Assert.Equal(WizardState.Submitting, wizard.CurrentState);
        submitTcs.SetResult(new WizardSubmitResult(true));
        Assert.True(await finishTask);
        host.Frame();
        Assert.True(finishFired);
        Assert.Equal(WizardState.Completed, wizard.CurrentState);
        Assert.NotNull(host.FindBySlot("arc-wizard-completed"));
    }
}
