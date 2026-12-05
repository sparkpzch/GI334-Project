using System;

public enum TutorialStepId
{
    WelcomeCamera = 0,
    SailWestDiscoverLand = 1,
    DisembarkPioneer = 2,
    ClearForestOrMoveClear = 3,
    FoundFirstColony = 4,
    OpenColonyAndProduce = 5,
    VisitEuropeanPort = 6,
    EndFirstTurn = 7,
    Completed = 8
}

public readonly struct TutorialStepInfo
{
    public readonly TutorialStepId StepId;
    public readonly int StepNumber;
    public readonly int TotalSteps;
    public readonly string Title;
    public readonly string Instruction;
    public readonly string ControlHint;

    public TutorialStepInfo(TutorialStepId id, int num, int total, string title, string instruction, string hint)
    {
        StepId = id;
        StepNumber = num;
        TotalSteps = total;
        Title = title;
        Instruction = instruction;
        ControlHint = hint;
    }
}

public sealed class TutorialStateMachine
{
    public TutorialStepId CurrentStep { get; private set; } = TutorialStepId.WelcomeCamera;
    public bool IsActive { get; private set; } = true;

    public event Action<TutorialStepInfo> OnStepChanged;
    public event Action OnTutorialFinished;

    private static readonly TutorialStepInfo[] Steps =
    {
        new TutorialStepInfo(
            TutorialStepId.WelcomeCamera, 1, 8,
            "Welcome to Crown & Compass",
            "Use WASD or Arrow keys to pan the map and scroll (or Z/X) to zoom. Check your Treasury, Year, and Unit card along the screen edges.",
            "Click 'Start Tutorial' below when ready to begin your voyage."),
        new TutorialStepInfo(
            TutorialStepId.SailWestDiscoverLand, 2, 8,
            "Chart the Atlantic",
            "Your Caravel starts in the Atlantic Ocean carrying a Soldier and a Hardy Pioneer. Right-click an adjacent Ocean hex to sail west toward the New World.",
            "Tip: Right-click any neighboring hex to move the selected unit."),
        new TutorialStepInfo(
            TutorialStepId.DisembarkPioneer, 3, 8,
            "Make Landfall",
            "Click 'Next Unit [Tab]' on the bottom bar to select your Hardy Pioneer aboard ship, then right-click an adjacent land hex to disembark.",
            "Tip: You can cycle between your ship and passengers anytime with Tab."),
        new TutorialStepInfo(
            TutorialStepId.ClearForestOrMoveClear, 4, 8,
            "Prepare the Frontier",
            "Colonies require cleared land. If your Pioneer stands on Forest, click 'Clear Forest [P]' (uses 20 Tools) or move onto a cleared Grassland/Plains hex.",
            "Tip: Watch the Unit Inspector on the bottom-left for tile terrain & remaining Tools."),
        new TutorialStepInfo(
            TutorialStepId.FoundFirstColony, 5, 8,
            "Found Your First Colony",
            "With your Hardy Pioneer on cleared land (not next to another village), click 'Build Colony [B]' on the bottom bar.",
            "Tip: Construction finishes at the start of the next turn."),
        new TutorialStepInfo(
            TutorialStepId.OpenColonyAndProduce, 6, 8,
            "Manage Colony & 16 Buildings",
            "Click your Colony (or press Enter) to open the Town Panel. Drag colonists onto terrain tiles for Food/raw goods, or click '+Assign' on workshops to refine Rum, Cloth, or Tools.",
            "Tip: Specialists earn Expert x2 output on their matching resource or workshop!"),
        new TutorialStepInfo(
            TutorialStepId.VisitEuropeanPort, 7, 8,
            "Inspect the European Port",
            "Click 'Europe [E]' in the top bar to check live market Bid/Ask prices, buy Ships or Specialists, and track immigration Crosses.",
            "Tip: You can never spend more Gold than your Treasury holds."),
        new TutorialStepInfo(
            TutorialStepId.EndFirstTurn, 8, 8,
            "Advance the Year",
            "Click the golden 'END TURN [Backspace]' button on the bottom-right to process colony production, food consumption, and rival expeditions.",
            "You can reopen this guide anytime by clicking 'Guide [H]' in the top bar.")
    };

    public TutorialStepInfo GetCurrentInfo()
    {
        int idx = (int)CurrentStep;
        if (idx < 0 || idx >= Steps.Length)
            return Steps[Steps.Length - 1];
        return Steps[idx];
    }

    public bool TryAdvanceIf(TutorialStepId expectedStep)
    {
        if (!IsActive || CurrentStep != expectedStep)
            return false;
        Advance();
        return true;
    }

    public bool TryAdvancePast(TutorialStepId completedStep)
    {
        if (!IsActive || CurrentStep > completedStep)
            return false;

        int next = (int)completedStep + 1;
        if (next >= (int)TutorialStepId.Completed)
        {
            CurrentStep = TutorialStepId.Completed;
            IsActive = false;
            OnTutorialFinished?.Invoke();
            return true;
        }
        CurrentStep = (TutorialStepId)next;
        OnStepChanged?.Invoke(GetCurrentInfo());
        return true;
    }

    public void SkipStep()
    {
        if (!IsActive) return;
        Advance();
    }

    public void SkipAll()
    {
        IsActive = false;
        CurrentStep = TutorialStepId.Completed;
        OnTutorialFinished?.Invoke();
    }

    public void Restart()
    {
        IsActive = true;
        CurrentStep = TutorialStepId.WelcomeCamera;
        OnStepChanged?.Invoke(GetCurrentInfo());
    }

    private void Advance()
    {
        int next = (int)CurrentStep + 1;
        if (next >= (int)TutorialStepId.Completed)
        {
            CurrentStep = TutorialStepId.Completed;
            IsActive = false;
            OnTutorialFinished?.Invoke();
            return;
        }
        CurrentStep = (TutorialStepId)next;
        OnStepChanged?.Invoke(GetCurrentInfo());
    }
}
