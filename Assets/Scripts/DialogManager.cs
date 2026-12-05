using UnityEngine;
using UnityEngine.UI;

public class DialogManager : MonoBehaviour
{
    [SerializeField]
    private Dialog[] dialogs; // 0 - Naval, 1 - AI move, 2 - Army, 3 - Foreign, 4 - Scout, 5 - King, 6 - Colony, 7 - Trade, 8 - Religious, 9 - Combat

    [SerializeField]
    private DialogData[] dialogData;

    [SerializeField]
    private GameObject[] eventPanels;

    private GameObject dialogBackdrop;
    private bool shownStarvationAdvice;
    private bool shownWarehouseAdvice;
    private bool shownFirstBuildingAdvice;
    private bool shownNativeScoutAdvice;
    private bool styledNewLandPanel;

    public static DialogManager instance;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        EnsureBackdrop();
    }

    private void EnsureBackdrop()
    {
        if (dialogBackdrop != null || dialogs == null || dialogs.Length == 0 || dialogs[0] == null)
            return;

        Transform parent = dialogs[0].transform.parent;
        if (parent == null) return;

        var existing = parent.Find("DialogBackdropDim");
        if (existing != null)
        {
            dialogBackdrop = existing.gameObject;
            return;
        }

        // Make sure Dialogs parent stretches fullscreen so backdrop covers whole viewport
        var parentRt = parent.GetComponent<RectTransform>();
        if (parentRt != null)
        {
            parentRt.anchorMin = Vector2.zero;
            parentRt.anchorMax = Vector2.one;
            parentRt.offsetMin = Vector2.zero;
            parentRt.offsetMax = Vector2.zero;
        }

        dialogBackdrop = new GameObject("DialogBackdropDim");
        dialogBackdrop.transform.SetParent(parent, false);
        dialogBackdrop.transform.SetSiblingIndex(0);
        var rt = dialogBackdrop.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = dialogBackdrop.AddComponent<UnityEngine.UI.Image>();
        img.color = UIThemePalette.OverlayDim;
        img.raycastTarget = true; // Blocks accidental map clicks behind open dialogs
        dialogBackdrop.SetActive(false);
    }

    public void RefreshBackdrop()
    {
        EnsureBackdrop();
        if (dialogBackdrop == null || dialogs == null) return;

        bool anyModalOpen = false;
        for (int i = 0; i < dialogs.Length; i++)
        {
            if (i == 1) continue; // AIMoveDialog is a small turn toast, not a blocking modal
            if (dialogs[i] != null && dialogs[i].gameObject.activeSelf)
            {
                anyModalOpen = true;
                break;
            }
        }
        dialogBackdrop.SetActive(anyModalOpen);
        if (anyModalOpen) dialogBackdrop.transform.SetSiblingIndex(0);
    }

    private void SetDialogActive(int idx, bool active)
    {
        if (dialogs == null || idx < 0 || idx >= dialogs.Length || dialogs[idx] == null)
            return;
        if (active)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (idx != 1 && dialogs[idx].transform.parent != null)
                dialogs[idx].transform.parent.SetAsLastSibling();
        }
        dialogs[idx].gameObject.SetActive(active);
        if (active) dialogs[idx].transform.SetAsLastSibling();
        RefreshBackdrop();
    }

    #region Naval Dialog
    public void GoToEuropeQuestion()
    {
        SetDialogActive(0, true);
        if (dialogData != null && dialogData.Length > 0)
            dialogs[0].DialogGoToEuropeInit(dialogData[0]);
    }

    public void YesGoToEurope()
    {
        AudioManager.Play(SfxId.Click, 0.75f);
        SetDialogActive(0, false);
        EuropeManager.instance.AllowToGoToEurope();
    }

    public void NoGoToEurope()
    {
        AudioManager.Play(SfxId.Click, 0.7f);
        SetDialogActive(0, false);
    }

    public void ToggleNavalDialog(bool flag)
    {
        SetDialogActive(0, flag);
    }

    public void ShowNavalCombatResult(Unit winner, Unit loser)
    {
        SetDialogActive(0, true);
        dialogs[0].DialogCombatResultInit(winner, loser);
    }
    #endregion

    #region AI move Dialog
    public void ToggleAiMoveDialog(bool flag)
    {
        if (dialogs == null || dialogs.Length <= 1 || dialogs[1] == null) return;
        if (flag)
            dialogs[1].NotiText.text = $"Year: {GameManager.instance.Year}\nRival Expeditions Moving...";

        dialogs[1].gameObject.SetActive(flag);
    }
    #endregion

    #region Army Dialog
    public void ToggleArmyDialog(bool flag)
    {
        SetDialogActive(2, flag);
    }

    public void WhetherToDeclareWarOnNation()
    {
        GameManager.instance.CurForeignFaction.MetByPlayer = true;
        SetDialogActive(2, true);
        dialogs[2].ToDeclareWarQuestion(GameManager.instance.CurForeignFaction);
    }

    public void LetsDeclareWarOnThem()
    {
        AudioManager.Play(SfxId.Alert, 0.8f);
        GameManager.instance.CurForeignFaction.AtPeaceWithPlayer = false;
        dialogs[2].YouHaveDeclaredWarByAttack(GameManager.instance.CurForeignFaction);
    }

    public void AttackAfterDeclareWar()
    {
        ToggleArmyDialog(false);
        if (GameManager.instance != null && GameManager.instance.CurTarget != null)
        {
            Unit defender = GameManager.instance.CurTarget;
            GameManager.instance.CurUnit.AttackUnit(defender.CurHex, defender);
        }
    }

    public void ShowArmyCombatResult(Unit winner, Unit loser)
    {
        SetDialogActive(2, true);
        dialogs[2].DialogCombatResultInit(winner, loser);
    }
    #endregion

    #region Foreign Dialog
    public void ToggleForeignDialog(bool flag)
    {
        SetDialogActive(3, flag);

        if (flag && GameManager.instance != null && GameManager.instance.CurForeignFaction != null)
        {
            dialogs[3].DialogFactionIntroInit(GameManager.instance.CurForeignFaction);
            if (!GameManager.instance.CurForeignFaction.IsEuropean)
                shownNativeScoutAdvice = true;
        }
        else if (!flag && GameManager.instance != null)
        {
            GameManager.instance.CurForeignFaction = null;
        }
    }

    public void MakePeaceWithNation(bool flag)
    {
        AudioManager.Play(SfxId.Click, 0.75f);
        GameManager.instance.CurForeignFaction.MetByPlayer = true;
        GameManager.instance.CurForeignFaction.AtPeaceWithPlayer = flag;

        if (flag)
        {
            string fName = GameManager.instance.CurForeignFaction.DisplayNationName;
            ToggleForeignDialog(false);
            AlertBannerController.Show(AlertSeverity.Success, "Peace Treaty Signed", $"You agreed to peaceful relations with {fName}.");
        }
        else
        {
            dialogs[3].ThisMeansWar(GameManager.instance.CurForeignFaction);
        }
    }
    #endregion

    #region Scout Dialog
    public void ToggleScoutDialog(bool flag)
    {
        SetDialogActive(4, flag);
    }

    public void ShowScoutCombatResult(Unit winner, Unit loser)
    {
        SetDialogActive(4, true);
        dialogs[4].DialogCombatResultInit(winner, loser);
    }

    public void ShowScoutToMakeLandFall()
    {
        SetDialogActive(4, true);
        dialogs[4].NotifyAboutMakingLandFall();
    }

    public void ShowFirstNativeVillageAdvice(string tribeName)
    {
        if (shownNativeScoutAdvice) return;
        shownNativeScoutAdvice = true;
        SetDialogActive(4, true);
        dialogs[4].ShowNotiText(
            $"Scout Report: We have sighted a <color=#D9B46E><b>{tribeName}</b></color> settlement nearby. " +
            $"Maintaining peace lets our colonists focus on trade and expansion, whereas provoking war risks raids on undefended towns.",
            "Proceed Carefully");
    }
    #endregion

    #region King Dialog
    public void ToggleKingDialog(bool flag)
    {
        SetDialogActive(5, flag);
    }

    public void ShowFirstKingQuestDialogText()
    {
        ToggleKingDialog(true);
        var pf = GameManager.instance != null ? GameManager.instance.PlayerFaction : null;
        string leader = pf != null && !string.IsNullOrEmpty(pf.LeaderName) ? pf.LeaderName : "Your Excellency";
        string nation = pf != null ? pf.DisplayNationName : "the Crown";
        string goods = pf != null && pf.Data != null && !string.IsNullOrEmpty(pf.Data.openingMandateGoods)
            ? pf.Data.openingMandateGoods
            : "<color=#D9B46E>Sugar</color>, <color=#D9B46E>Tobacco</color>, and <color=#D9B46E>Cotton</color>";

        string text =
            $"Royal Mandate for <color=#D9B46E><b>{leader}</b></color> ({nation}):\n\n" +
            $"Chart the western coastline, establish self-sustaining colonies, and ship prized colonial goods — especially {goods} — back to our European port. " +
            $"Click your nation crest in the top-left bar anytime to review your Crown's passive bonuses.";
        dialogs[5].ShowNotiText(text, "By Your Majesty's Command");
    }
    #endregion

    #region Colony Dialog
    public void ToggleColonyDialog(bool flag)
    {
        SetDialogActive(6, flag);
    }

    public void ShowColonyClearLandText()
    {
        ToggleColonyDialog(true);
        string text = "Colony Advisor: A settlement must be built on cleared land or hills, not forest or mountains. Press <color=#D9B46E><b>P</b></color> with a Hardy Pioneer to clear the forest first.";
        dialogs[6].ShowNotiText(text);
    }

    public void ShowColonyNotEnoughToolsText(int n)
    {
        ToggleColonyDialog(true);
        string text = $"Colony Advisor: This Pioneer carries only <color=#D9B46E><b>{n} Tools</b></color>. Resupply Tools from a Blacksmith's House or purchase Tools in Europe (<color=#D9B46E><b>E</b></color>).";
        dialogs[6].ShowNotiText(text);
    }

    public void ShowColonyHasOtherTownAround()
    {
        ToggleColonyDialog(true);
        string text = "Colony Advisor: Settlements cannot be founded directly adjacent to another colony or indigenous village. Move at least two tiles away to give the colony room to work surrounding tiles.";
        dialogs[6].ShowNotiText(text);
    }

    public void ShowColonyNotifyBuildSettlement()
    {
        ToggleColonyDialog(true);
        dialogs[6].NotifyAboutBuildingSettlement();
    }

    public void ShowColonyStarvationAdvice(string townName)
    {
        if (shownStarvationAdvice) return;
        shownStarvationAdvice = true;
        ToggleColonyDialog(true);
        dialogs[6].ShowNotiText(
            $"Colony Advisor: <color=#E05252><b>{townName}</b></color> is running out of Food! " +
            $"Each colonist consumes 2 Food per turn, and starving workshops operate at half speed.\n\n" +
            $"Open the colony and drag a colonist onto a fertile Grassland/Plains tile (or build a Dock on coastal waters) to restore a food surplus.",
            "Tend the Granary");
    }

    public void ShowFirstBuildingCompletedAdvice(string townName, string buildingName)
    {
        if (shownFirstBuildingAdvice) return;
        shownFirstBuildingAdvice = true;
        ToggleColonyDialog(true);
        dialogs[6].ShowNotiText(
            $"Colony Advisor: Carpenters in <color=#D9B46E><b>{townName}</b></color> have completed construction of the <color=#5FD18B><b>{buildingName}</b></color>! " +
            $"Open the colony panel to assign workers or queue your next colonial building.",
            "Splendid Work");
    }
    #endregion

    #region Trade Dialog
    public void ToggleTradeDialog(bool flag)
    {
        SetDialogActive(7, flag);
    }

    public void PriceChangeNotification(int id, int newPrice, int priceDelta = 0)
    {
        SetDialogActive(7, true);
        string productName = GameManager.instance.ProductData[id].productName;
        dialogs[7].PriceInEuropeChange(productName, newPrice.ToString(), priceDelta);
    }

    public void ShowWarehouseNearFullAdvice(string townName, string productName)
    {
        if (shownWarehouseAdvice) return;
        shownWarehouseAdvice = true;
        SetDialogActive(7, true);
        dialogs[7].ShowNotiText(
            $"Trade Advisor: Storage for <color=#D9B46E><b>{productName}</b></color> in <color=#D9B46E><b>{townName}</b></color> is nearly full! " +
            $"Sail a merchant vessel into port to haul these goods back to Europe for profit, or build a <color=#5FD18B>Warehouse</color> to double storage capacity.",
            "Dispatch a Ship");
    }
    #endregion

    #region Religious Dialog
    public void ToggleReligiousDialog(bool flag)
    {
        SetDialogActive(8, flag);
    }

    public void ImmigrantsNotification(int id)
    {
        ToggleReligiousDialog(true);
        string unitName = GameManager.instance.LandUnitData[id].unitName;
        dialogs[8].NotifyAboutImmigrantsWaiting(unitName);
    }
    #endregion

    #region Combat Dialog
    public void CombatAnalysisInit(Unit ourUnit, Unit enemyUnit)
    {
        dialogs[9].DialogCombatAnalysisInit(ourUnit, enemyUnit);
    }

    public void ToggleCombatPanel(bool flag)
    {
        SetDialogActive(9, flag);
    }
    #endregion

    #region Events
    public void ToggleNewLandEvent(bool flag)
    {
        if (eventPanels == null || eventPanels.Length <= 0 || eventPanels[0] == null) return;
        if (flag && !styledNewLandPanel)
        {
            styledNewLandPanel = true;
            var texts = eventPanels[0].GetComponentsInChildren<TMPro.TMP_Text>(true);
            foreach (var txt in texts)
            {
                if (txt.GetComponentInParent<Button>() != null) continue;
                txt.fontSize = Mathf.Max(txt.fontSize, 20f);
                txt.lineSpacing = Mathf.Max(txt.lineSpacing, 8f);
                txt.margin = new Vector4(36f, 12f, 24f, 12f);
            }
        }
        eventPanels[0].SetActive(flag);
        if (flag)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            eventPanels[0].transform.SetAsLastSibling();
            AudioManager.Play(SfxId.ColonyBell, 0.8f);
        }
    }

    public void ToggleMakeLandfallEvent(bool flag)
    {
        if (eventPanels == null || eventPanels.Length <= 1 || eventPanels[1] == null) return;
        eventPanels[1].SetActive(flag);
        if (flag)
        {
            eventPanels[1].transform.SetAsLastSibling();
            AudioManager.Play(SfxId.Victory, 0.75f);
        }
    }
    #endregion
}
