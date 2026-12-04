using NUnit.Framework;

public class TutorialStateMachineTests
{
    [Test]
    public void SequentialProgression_AdvancesThroughAll8Steps_AndIgnoresOutOfOrderEvents()
    {
        var sm = new TutorialStateMachine();
        bool finished = false;
        sm.OnTutorialFinished += () => finished = true;

        Assert.IsTrue(sm.IsActive);
        Assert.AreEqual(TutorialStepId.WelcomeCamera, sm.CurrentStep);

        // Out-of-order event must not advance
        Assert.IsFalse(sm.TryAdvanceIf(TutorialStepId.FoundFirstColony));
        Assert.AreEqual(TutorialStepId.WelcomeCamera, sm.CurrentStep);

        // Advance sequentially from Step 1 to Step 8
        for (int s = 0; s < 8; s++)
        {
            Assert.IsTrue(sm.TryAdvanceIf((TutorialStepId)s), $"Failed to advance step {(TutorialStepId)s}");
        }

        Assert.IsFalse(sm.IsActive);
        Assert.AreEqual(TutorialStepId.Completed, sm.CurrentStep);
        Assert.IsTrue(finished);
    }

    [Test]
    public void SkipAll_AndRestart_ResetCleanlyToStep1()
    {
        var sm = new TutorialStateMachine();
        sm.SkipStep();
        Assert.AreEqual(TutorialStepId.SailWestDiscoverLand, sm.CurrentStep);

        sm.SkipAll();
        Assert.IsFalse(sm.IsActive);
        Assert.AreEqual(TutorialStepId.Completed, sm.CurrentStep);

        sm.Restart();
        Assert.IsTrue(sm.IsActive);
        Assert.AreEqual(TutorialStepId.WelcomeCamera, sm.CurrentStep);
    }
}
