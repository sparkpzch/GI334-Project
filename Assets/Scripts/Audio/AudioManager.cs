using System.Collections.Generic;
using UnityEngine;

public enum SfxId
{
    Click,
    Alert,
    Coin,
    Chop,
    ColonyBell,
    Sail,
    Musket,
    Cannon,
    Clash,
    Victory,
    Defeat,
    Storm
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const string PREF_SFX_VOL = "CrownCompass_SfxVol";
    private const string PREF_MUTE = "CrownCompass_Mute";

    private readonly Dictionary<SfxId, AudioClip> clips = new Dictionary<SfxId, AudioClip>();
    private AudioSource[] sfxPool;
    private int poolIndex;

    public float SfxVolume { get; private set; } = 0.75f;
    public bool IsMuted { get; private set; } = false;

    public static AudioManager EnsureExists()
    {
        if (Instance != null) return Instance;
        var existing = Object.FindAnyObjectByType<AudioManager>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        var go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        return go.AddComponent<AudioManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        SfxVolume = PlayerPrefs.GetFloat(PREF_SFX_VOL, 0.75f);
        IsMuted = PlayerPrefs.GetInt(PREF_MUTE, 0) == 1;

        sfxPool = new AudioSource[6];
        for (int i = 0; i < sfxPool.Length; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            sfxPool[i] = src;
        }

        LoadClips();
    }

    private void LoadClips()
    {
        LoadOne(SfxId.Click, "Audio/SFX/sfx_click");
        LoadOne(SfxId.Alert, "Audio/SFX/sfx_alert");
        LoadOne(SfxId.Coin, "Audio/SFX/sfx_coin");
        LoadOne(SfxId.Chop, "Audio/SFX/sfx_chop");
        LoadOne(SfxId.ColonyBell, "Audio/SFX/sfx_colony_bell");
        LoadOne(SfxId.Sail, "Audio/SFX/sfx_sail");
        LoadOne(SfxId.Musket, "Audio/SFX/sfx_musket");
        LoadOne(SfxId.Cannon, "Audio/SFX/sfx_cannon");
        LoadOne(SfxId.Clash, "Audio/SFX/sfx_clash");
        LoadOne(SfxId.Victory, "Audio/SFX/sfx_victory");
        LoadOne(SfxId.Defeat, "Audio/SFX/sfx_defeat");
        LoadOne(SfxId.Storm, "Audio/SFX/sfx_storm");
    }

    private void LoadOne(SfxId id, string resPath)
    {
        var clip = Resources.Load<AudioClip>(resPath);
        if (clip != null)
            clips[id] = clip;
    }

    public static void Play(SfxId id, float volumeScale = 1f)
    {
        var inst = EnsureExists();
        if (inst != null)
            inst.PlaySfx(id, volumeScale);
    }

    public void PlaySfx(SfxId id, float volumeScale = 1f)
    {
        if (IsMuted || sfxPool == null) return;
        if (!clips.TryGetValue(id, out AudioClip clip) || clip == null)
            return;

        var src = sfxPool[poolIndex];
        poolIndex = (poolIndex + 1) % sfxPool.Length;
        src.volume = Mathf.Clamp01(SfxVolume * volumeScale);
        src.PlayOneShot(clip);
    }

    public void SetSfxVolume(float volume)
    {
        SfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PREF_SFX_VOL, SfxVolume);
    }

    public void SetMuted(bool muted)
    {
        IsMuted = muted;
        PlayerPrefs.SetInt(PREF_MUTE, muted ? 1 : 0);
    }
}
