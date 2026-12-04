using System;
using System.Collections;
using UnityEngine;

public class CombatAnimator : MonoBehaviour
{
    public static CombatAnimator Instance { get; private set; }

    public static CombatAnimator EnsureExists()
    {
        if (Instance != null) return Instance;
        var existing = UnityEngine.Object.FindAnyObjectByType<CombatAnimator>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        var go = new GameObject("CombatAnimator");
        return go.AddComponent<CombatAnimator>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void PlayCombatSequence(Unit attacker, Unit defender, Unit winner, Unit loser, Action onComplete)
    {
        StartCoroutine(CombatRoutine(attacker, defender, winner, loser, onComplete));
    }

    private IEnumerator CombatRoutine(Unit attacker, Unit defender, Unit winner, Unit loser, Action onComplete)
    {
        if (attacker == null || defender == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        Vector3 atkOrigin = attacker.transform.position;
        Vector3 defOrigin = defender.transform.position;
        Vector3 lungePos = Vector3.Lerp(atkOrigin, defOrigin, 0.45f);

        // 1. Lunge forward
        float t = 0f;
        while (t < 0.22f)
        {
            t += Time.deltaTime;
            if (attacker != null)
                attacker.transform.position = Vector3.Lerp(atkOrigin, lungePos, t / 0.22f);
            yield return null;
        }

        // 2. Impact SFX + flash + camera micro-shake
        if (attacker.UnitType == UnitType.Naval)
            AudioManager.Play(SfxId.Cannon, 0.9f);
        else if (attacker is LandUnit lu && lu.HasMusket)
            AudioManager.Play(SfxId.Musket, 0.9f);
        else
            AudioManager.Play(SfxId.Clash, 0.9f);

        var defSr = defender.UnitSprite;
        Color origDefColor = defSr != null ? defSr.color : Color.white;
        if (defSr != null) defSr.color = new Color(1f, 0.35f, 0.35f, 1f);

        var cam = Camera.main;
        Vector3 camOrig = cam != null ? cam.transform.position : Vector3.zero;
        for (int s = 0; s < 6; s++)
        {
            if (cam != null)
                cam.transform.position = camOrig + new Vector3(UnityEngine.Random.Range(-0.14f, 0.14f), UnityEngine.Random.Range(-0.14f, 0.14f), 0f);
            yield return new WaitForSeconds(0.03f);
        }
        if (cam != null) cam.transform.position = camOrig;
        if (defSr != null) defSr.color = origDefColor;

        // 3. Return attacker to origin
        t = 0f;
        while (t < 0.18f)
        {
            t += Time.deltaTime;
            if (attacker != null)
                attacker.transform.position = Vector3.Lerp(lungePos, atkOrigin, t / 0.18f);
            yield return null;
        }
        if (attacker != null) attacker.transform.position = atkOrigin;

        // 4. Loser defeat fade/shrink
        if (loser != null)
        {
            var loserSr = loser.UnitSprite;
            Vector3 startScale = loser.transform.localScale;
            t = 0f;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.45f);
                if (loser != null)
                    loser.transform.localScale = Vector3.Lerp(startScale, startScale * 0.2f, k);
                if (loserSr != null)
                {
                    var c = loserSr.color;
                    c.a = 1f - k;
                    loserSr.color = c;
                }
                yield return null;
            }
        }

        // 5. Outcome audio fanfare
        var gm = GameManager.instance;
        if (gm != null && winner != null && winner.Faction == gm.PlayerFaction)
            AudioManager.Play(SfxId.Victory, 0.8f);
        else if (gm != null && loser != null && loser.Faction == gm.PlayerFaction)
            AudioManager.Play(SfxId.Defeat, 0.8f);

        onComplete?.Invoke();
    }
}
