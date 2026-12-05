using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Dialog : MonoBehaviour
{
    [SerializeField]
    private TMP_Text notiText;
    public TMP_Text NotiText { get { return notiText; } set { notiText = value; } }

    [SerializeField]
    private TMP_Text yesText;

    [SerializeField]
    private TMP_Text noText;

    [SerializeField]
    private UnityEngine.UI.Button btnYes;

    [SerializeField]
    private UnityEngine.UI.Button btnNo;

    [SerializeField]
    private UnityEngine.UI.Button btnOkay;

    [SerializeField]
    private TMP_Text okayText;

    [SerializeField]
    private UnityEngine.UI.Image charImage;

    [Header("Combat Dialog")]
    [SerializeField] private UnityEngine.UI.Image attackerFactionImage;
    [SerializeField] private UnityEngine.UI.Image[] attackerImage;
    [SerializeField] private TMP_Text[] attackerNameText;
    [SerializeField] private TMP_Text[] attackerStrText;

    [SerializeField] private UnityEngine.UI.Image defenderFactionImage;
    [SerializeField] private UnityEngine.UI.Image[] defenderImage;
    [SerializeField] private TMP_Text[] defenderNameText;
    [SerializeField] private TMP_Text[] defenderStrText;

    private Coroutine typewriterRoutine;
    private string fullText = string.Empty;
    private bool isTyping;

    void OnEnable()
    {
        if (charImage != null)
            charImage.preserveAspect = true;
    }

    void OnDisable()
    {
        if (typewriterRoutine != null)
        {
            StopCoroutine(typewriterRoutine);
            typewriterRoutine = null;
        }
        isTyping = false;
        DialogManager.instance?.RefreshBackdrop();
    }

    void Update()
    {
        if (Keyboard.current == null) return;
        if (AudioSettingsModalController.Instance != null && AudioSettingsModalController.Instance.IsOpen)
            return;

        if (isTyping && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
        {
            RevealAllTextImmediately();
            return;
        }

        if (btnOkay != null && btnOkay.gameObject.activeInHierarchy &&
            (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            btnOkay.onClick.Invoke();
            return;
        }

        if (btnYes != null && btnYes.gameObject.activeInHierarchy && Keyboard.current.digit1Key.wasPressedThisFrame)
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            btnYes.onClick.Invoke();
            return;
        }

        if (btnNo != null && btnNo.gameObject.activeInHierarchy && Keyboard.current.digit2Key.wasPressedThisFrame)
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            btnNo.onClick.Invoke();
        }
    }

    private void SetBodyText(string text, bool animate = true)
    {
        fullText = text ?? string.Empty;
        if (notiText == null) return;

        EnsureReadableDialogStyling();

        if (typewriterRoutine != null)
        {
            StopCoroutine(typewriterRoutine);
            typewriterRoutine = null;
        }

        notiText.text = fullText;
        notiText.color = UIThemePalette.Parchment;
        notiText.enableAutoSizing = true;
        notiText.fontSizeMin = 14f;
        notiText.fontSizeMax = 24f;
        notiText.textWrappingMode = TextWrappingModes.Normal;
        notiText.overflowMode = TextOverflowModes.Overflow;
        var textRt = notiText.GetComponent<RectTransform>();
        if (textRt != null && notiText.transform.parent != null && notiText.transform.parent.name == "NotiPanel")
        {
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(24f, 16f);
            textRt.offsetMax = new Vector2(-24f, -16f);
        }
        // Skip typewriter on initial scene startup frames so opening King Mandate is immediately readable
        if (animate && Time.frameCount > 10 && gameObject.activeInHierarchy && fullText.Length > 0)
        {
            typewriterRoutine = StartCoroutine(TypeTextRoutine());
        }
        else
        {
            notiText.maxVisibleCharacters = int.MaxValue;
            isTyping = false;
        }
    }

    private void EnsureReadableDialogStyling()
    {
        // Ensure NotiPanel always has a dark Crown & Compass backing card (never floating text on bright carpet!)
        var notiPanel = transform.Find("NotiPanel");
        if (notiPanel != null)
        {
            var bg = notiPanel.GetComponent<UnityEngine.UI.Image>();
            if (bg != null)
            {
                bg.sprite = null;
                bg.color = new Color32(11, 31, 40, 236);
            }
            var outl = notiPanel.GetComponent<Outline>();
            if (outl == null) outl = notiPanel.gameObject.AddComponent<Outline>();
            outl.effectColor = UIThemePalette.BrushedGold;
            outl.effectDistance = new Vector2(1.5f, -1.5f);
        }

        // Ensure AnswerPanel buttons have high-contrast Crown & Compass plates
        StyleDialogButton(btnOkay, UIThemePalette.BrushedGold, UIThemePalette.InkDark, okayText);
        StyleDialogButton(btnYes, UIThemePalette.BrushedGold, UIThemePalette.InkDark, yesText);
        StyleDialogButton(btnNo, UIThemePalette.PanelCard, UIThemePalette.Parchment, noText);

        var ansPanel = transform.Find("AnswerPanel");
        if (ansPanel != null)
        {
            var aBg = ansPanel.GetComponent<UnityEngine.UI.Image>();
            if (aBg != null) aBg.color = new Color32(11, 31, 40, 220);
            var aOut = ansPanel.GetComponent<Outline>();
            if (aOut == null) aOut = ansPanel.gameObject.AddComponent<Outline>();
            aOut.effectColor = UIThemePalette.WarmGoldDark;
        }
    }

    private static void StyleDialogButton(UnityEngine.UI.Button btn, Color bgCol, Color txtCol, TMP_Text label)
    {
        if (btn == null) return;
        var img = btn.GetComponent<UnityEngine.UI.Image>();
        if (img != null)
        {
            img.sprite = null;
            img.color = bgCol;
        }
        var outl = btn.GetComponent<Outline>();
        if (outl == null) outl = btn.gameObject.AddComponent<Outline>();
        outl.effectColor = UIThemePalette.WarmGoldDark;
        outl.effectDistance = new Vector2(1.5f, -1.5f);

        var t = label != null ? label : btn.GetComponentInChildren<TMP_Text>(true);
        if (t != null)
        {
            t.color = txtCol;
            t.fontStyle = FontStyles.Bold;
            t.enableAutoSizing = true;
            t.fontSizeMin = 13f;
            t.fontSizeMax = 20f;
            t.raycastTarget = false;
        }
    }

    private IEnumerator TypeTextRoutine()
    {
        isTyping = true;
        yield return null; // Wait 1 frame for active Canvas layout before measuring characterCount
        notiText.ForceMeshUpdate();
        int totalVisible = notiText.textInfo.characterCount;
        if (totalVisible <= 1)
        {
            notiText.maxVisibleCharacters = int.MaxValue;
            isTyping = false;
            yield break;
        }

        float charsPerSec = AudioSettingsModalController.GetTypewriterCharsPerSecond();
        if (charsPerSec <= 0f)
        {
            notiText.maxVisibleCharacters = int.MaxValue;
            isTyping = false;
            yield break;
        }
        notiText.maxVisibleCharacters = 0;
        float acc = 0f;
        while (notiText.maxVisibleCharacters < totalVisible)
        {
            acc += Time.unscaledDeltaTime * charsPerSec;
            notiText.maxVisibleCharacters = Mathf.Min(totalVisible, Mathf.FloorToInt(acc));
            yield return null;
        }
        notiText.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
        typewriterRoutine = null;
    }

    public void RevealAllTextImmediately()
    {
        if (typewriterRoutine != null)
        {
            StopCoroutine(typewriterRoutine);
            typewriterRoutine = null;
        }
        if (notiText != null)
            notiText.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
    }

    private void CloseThisDialog()
    {
        AudioManager.Play(SfxId.Click, 0.7f);
        gameObject.SetActive(false);
        DialogManager.instance?.RefreshBackdrop();
    }

    public void DialogGoToEuropeInit(DialogData data)
    {
        AudioManager.Play(SfxId.ParchmentOpen, 0.7f);
        if (data != null)
        {
            SetBodyText(data.question);
            if (yesText != null && data.answers != null && data.answers.Length > 0)
                yesText.text = data.answers[0];
            if (noText != null && data.answers != null && data.answers.Length > 1)
                noText.text = data.answers[1];
        }
        if (btnYes != null) btnYes.gameObject.SetActive(true);
        if (btnNo != null) btnNo.gameObject.SetActive(true);
        if (btnOkay != null) btnOkay.gameObject.SetActive(false);
    }

    public void DialogCombatAnalysisInit(Unit attacker, Unit defender)
    {
        attackerFactionImage.sprite = attacker.Faction.ShieldIcon;
        attackerImage[0].sprite = attacker.UnitSprite.sprite;
        attackerNameText[0].text = attacker.UnitName;
        attackerStrText[0].text = attacker.Strength.ToString();

        defenderFactionImage.sprite = defender.Faction.ShieldIcon;
        defenderImage[0].sprite = defender.UnitSprite.sprite;
        defenderNameText[0].text = defender.UnitName;
        defenderStrText[0].text = defender.Strength.ToString();
    }

    public void DialogCombatResultInit(Unit winner, Unit loser)
    {
        string winnerNation = winner.Faction != null ? winner.Faction.DisplayNationName : string.Empty;
        string loserNation = loser.Faction != null ? loser.Faction.DisplayNationName : string.Empty;
        SetBodyText(
            $"<color=#D9B46E><b>{winnerNation} {winner.UnitName}</b></color> defeated " +
            $"<color=#E05252><b>{loserNation} {loser.UnitName}</b></color> on the field of battle.",
            animate: false);

        if (btnYes != null) btnYes.gameObject.SetActive(false);
        if (btnNo != null) btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
            if (okayText != null) okayText.text = "Acknowledge";
            btnOkay.onClick.RemoveAllListeners();
            // Fixed: closes THIS dialog (Army, Naval, or Scout) rather than hardcoding ArmyDialog
            btnOkay.onClick.AddListener(CloseThisDialog);
        }
    }

    public void DialogFactionIntroInit(Faction faction)
    {
        AudioManager.Play(SfxId.ParchmentOpen, 0.75f);
        if (charImage != null && faction.LeaderSprite != null)
        {
            charImage.sprite = faction.LeaderSprite;
            charImage.preserveAspect = true;
        }

        string leaderTitle = !string.IsNullOrEmpty(faction.LeaderName) ? faction.LeaderName : $"Envoy of {faction.DisplayNationName}";
        if (faction.IsEuropean)
        {
            SetBodyText(
                $"\"Greetings, Your Excellency. I am <color=#D9B46E><b>{leaderTitle}</b></color>, representing <color=#D9B46E><b>{faction.DisplayNationName}</b></color>. " +
                $"Our Crown has charted these shores in pursuit of trade and settlement. " +
                $"Shall we sign a <color=#5FD18B>treaty of peace</color> and respect each other's colonial charters?\"");
        }
        else
        {
            SetBodyText(
                $"\"Welcome, traveler from across the sea. The <color=#D9B46E><b>{faction.Nation}</b></color> people have tended these lands for generations. " +
                $"If you come in good faith, we offer our <color=#5FD18B>friendship and peaceful coexistence</color>. " +
                $"Will you honor a treaty of peace with our villages?\"");
        }

        if (yesText != null) yesText.text = "Accept Peace Treaty";
        if (noText != null) noText.text = "Reject — Declare War";
        if (btnYes != null) btnYes.gameObject.SetActive(true);
        if (btnNo != null) btnNo.gameObject.SetActive(true);
        if (btnOkay != null) btnOkay.gameObject.SetActive(false);
    }

    public void ShowNotiText(string s, string buttonLabel = "Understood")
    {
        AudioManager.Play(SfxId.ParchmentOpen, 0.7f);
        SetBodyText(s);

        if (btnYes != null) btnYes.gameObject.SetActive(false);
        if (btnNo != null) btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
            if (okayText != null) okayText.text = buttonLabel;
            btnOkay.onClick.RemoveAllListeners();
            btnOkay.onClick.AddListener(CloseThisDialog);
        }
    }

    public void ThisMeansWar(Faction faction)
    {
        AudioManager.Play(SfxId.Alert, 0.8f);
        if (faction.IsEuropean)
        {
            SetBodyText(
                $"\"Then diplomacy has failed. <color=#E05252><b>{faction.DisplayNationName}</b></color> considers this an act of war. " +
                $"Our fleets and regiments will answer your challenge on the field.\"",
                animate: false);
        }
        else
        {
            SetBodyText(
                $"\"You have spurned our offer of peace. The warriors of the <color=#E05252><b>{faction.Nation}</b></color> will defend our ancestral homeland to the last!\"",
                animate: false);
        }

        if (btnYes != null) btnYes.gameObject.SetActive(false);
        if (btnNo != null) btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
            if (okayText != null) okayText.text = "To Arms";
            btnOkay.onClick.RemoveAllListeners();
            btnOkay.onClick.AddListener(() =>
            {
                AudioManager.Play(SfxId.Click, 0.75f);
                if (DialogManager.instance != null)
                {
                    DialogManager.instance.ToggleForeignDialog(false);
                    DialogManager.instance.AttackAfterDeclareWar();
                }
                else
                {
                    CloseThisDialog();
                }
            });
        }
    }

    public void ToDeclareWarQuestion(Faction faction)
    {
        AudioManager.Play(SfxId.Alert, 0.75f);
        SetBodyText(
            $"We currently maintain peaceful relations with <color=#D9B46E><b>{faction.DisplayNationName}</b></color>. " +
            $"Attacking their forces will formally declare <color=#E05252><b>WAR</b></color>. Proceed with the assault?");

        if (yesText != null) yesText.text = "Declare War & Attack";
        if (noText != null) noText.text = "Call Off the Attack";
        if (btnYes != null) btnYes.gameObject.SetActive(true);
        if (btnNo != null) btnNo.gameObject.SetActive(true);
        if (btnOkay != null) btnOkay.gameObject.SetActive(false);
    }

    public void YouHaveDeclaredWarByAttack(Faction faction)
    {
        SetBodyText(
            $"Hostilities have commenced! You are now formally at <color=#E05252><b>WAR</b></color> with <color=#D9B46E><b>{faction.DisplayNationName}</b></color>.",
            animate: false);

        if (btnYes != null) btnYes.gameObject.SetActive(false);
        if (btnNo != null) btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
            if (okayText != null) okayText.text = "Engage";
            btnOkay.onClick.RemoveAllListeners();
            btnOkay.onClick.AddListener(() =>
            {
                AudioManager.Play(SfxId.Click, 0.75f);
                DialogManager.instance?.AttackAfterDeclareWar();
            });
        }
    }

    public void PriceInEuropeChange(string productName, string newPrice, int priceDelta = 0)
    {
        AudioManager.Play(SfxId.Coin, 0.7f);
        string reason = priceDelta > 0
            ? "Strong merchant demand in European ports has driven the bid price upward."
            : (priceDelta < 0
                ? "Heavy colonial shipments have saturated European warehouses, lowering prices."
                : "European commodity markets have adjusted their current exchange rates.");

        SetBodyText(
            $"Market Dispatch: <color=#D9B46E><b>{productName}</b></color> is now trading at <color=#5FD18B><b>{newPrice} Gold</b></color> per unit in Europe.\n\n{reason}");

        if (btnYes != null) btnYes.gameObject.SetActive(false);
        if (btnNo != null) btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
            if (okayText != null) okayText.text = "Noted";
            btnOkay.onClick.RemoveAllListeners();
            btnOkay.onClick.AddListener(CloseThisDialog);
        }
    }

    public void NotifyAboutImmigrantsWaiting(string unitName)
    {
        AudioManager.Play(SfxId.ColonyBell, 0.7f);
        SetBodyText(
            $"Seeking new opportunity and religious freedom, a <color=#D9B46E><b>{unitName}</b></color> has arrived at your European home port awaiting passage. " +
            $"Press <color=#D9B46E><b>E</b></color> to inspect the port and embark them aboard a vessel.");

        if (btnYes != null) btnYes.gameObject.SetActive(false);
        if (btnNo != null) btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
            if (okayText != null) okayText.text = "Welcome Them";
            btnOkay.onClick.RemoveAllListeners();
            btnOkay.onClick.AddListener(CloseThisDialog);
        }
    }

    public void NotifyAboutMakingLandFall()
    {
        AudioManager.Play(SfxId.ParchmentOpen, 0.7f);
        SetBodyText(
            $"Scout Report: Press <color=#D9B46E><b>Tab</b></color> to select your embarked <color=#D9B46E><b>Land Units</b></color>, " +
            $"then right-click an adjacent coastal tile to disembark and explore the shoreline.");

        if (btnYes != null) btnYes.gameObject.SetActive(false);
        if (btnNo != null) btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
            if (okayText != null) okayText.text = "Ready to Land";
            btnOkay.onClick.RemoveAllListeners();
            btnOkay.onClick.AddListener(CloseThisDialog);
        }
    }

    public void NotifyAboutBuildingSettlement()
    {
        AudioManager.Play(SfxId.ParchmentOpen, 0.7f);
        SetBodyText(
            $"Colony Advisor: Guide your Hardy Pioneer onto fertile cleared land and press <color=#D9B46E><b>B</b></color> to found a settlement. " +
            $"If the tile is forested, press <color=#D9B46E><b>P</b></color> first to clear the timber.");

        if (btnYes != null) btnYes.gameObject.SetActive(false);
        if (btnNo != null) btnNo.gameObject.SetActive(false);

        if (btnOkay != null)
        {
            btnOkay.gameObject.SetActive(true);
            if (okayText != null) okayText.text = "Understood";
            btnOkay.onClick.RemoveAllListeners();
            btnOkay.onClick.AddListener(CloseThisDialog);
        }
    }
}
