using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    Storm,
    UiHover,
    TabSwitch,
    NationSelect,
    StartVoyage,
    ParchmentOpen,
    EndTurn
}

public enum BgmId
{
    None,
    MainMenu,
    SelectNation,
    NewWorld,
    EuropePort
}

public enum AmbientId
{
    None,
    OceanBreeze
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const string PREF_MUSIC_VOL = "CrownCompass_MusicVol";
    private const string PREF_SFX_VOL = "CrownCompass_SfxVol";
    private const string PREF_AMB_VOL = "CrownCompass_AmbVol";
    private const string PREF_MUTE = "CrownCompass_Mute";

    private const float MUSIC_MAX_GAIN = 0.42f;
    private const float AMBIENT_MAX_GAIN = 0.24f;

    private readonly Dictionary<SfxId, AudioClip> sfxClips = new Dictionary<SfxId, AudioClip>();
    private readonly Dictionary<BgmId, AudioClip> bgmClips = new Dictionary<BgmId, AudioClip>();
    private readonly Dictionary<AmbientId, AudioClip> ambientClips = new Dictionary<AmbientId, AudioClip>();

    private AudioSource[] sfxPool;
    private int poolIndex;

    private AudioSource bgmSourceA;
    private AudioSource bgmSourceB;
    private bool usingBgmA = true;
    private BgmId currentBgm = BgmId.None;
    private Coroutine bgmFadeRoutine;

    private AudioSource ambientSource;
    private AmbientId currentAmbient = AmbientId.None;
    private Coroutine ambientFadeRoutine;

    private float duckMultiplier = 1f;
    private Coroutine duckRoutine;

    public float MusicVolume { get; private set; } = 0.65f;
    public float SfxVolume { get; private set; } = 0.80f;
    public float AmbientVolume { get; private set; } = 0.55f;
    public bool IsMuted { get; private set; } = false;
    public BgmId CurrentBgm => currentBgm;
    public AmbientId CurrentAmbient => currentAmbient;

    public static event System.Action OnAudioSettingsChanged;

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

        MusicVolume = PlayerPrefs.GetFloat(PREF_MUSIC_VOL, 0.65f);
        SfxVolume = PlayerPrefs.GetFloat(PREF_SFX_VOL, 0.80f);
        AmbientVolume = PlayerPrefs.GetFloat(PREF_AMB_VOL, 0.55f);
        IsMuted = PlayerPrefs.GetInt(PREF_MUTE, 0) == 1;

        sfxPool = new AudioSource[8];
        for (int i = 0; i < sfxPool.Length; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            sfxPool[i] = src;
        }

        bgmSourceA = CreateLoopSource();
        bgmSourceB = CreateLoopSource();
        ambientSource = CreateLoopSource();

        LoadAllClips();
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    void Start()
    {
        ApplySceneAudioDefaults(SceneManager.GetActiveScene().name);
    }

    void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private AudioSource CreateLoopSource()
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = true;
        src.spatialBlend = 0f;
        src.volume = 0f;
        return src;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySceneAudioDefaults(scene.name);
    }

    public void ApplySceneAudioDefaults(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        if (sceneName.Equals("MainMenu", System.StringComparison.OrdinalIgnoreCase))
        {
            PlayBgm(BgmId.MainMenu, 1.2f);
            PlayAmbient(AmbientId.OceanBreeze, 1.4f);
        }
        else if (sceneName.Equals("SelectNation", System.StringComparison.OrdinalIgnoreCase))
        {
            PlayBgm(BgmId.SelectNation, 1.2f);
            PlayAmbient(AmbientId.OceanBreeze, 1.2f);
        }
        else if (sceneName.Equals("Map01", System.StringComparison.OrdinalIgnoreCase))
        {
            PlayBgm(BgmId.NewWorld, 1.4f);
            PlayAmbient(AmbientId.OceanBreeze, 1.5f);
        }
    }

    private void LoadAllClips()
    {
        // Existing SFX
        LoadSfx(SfxId.Click, "Audio/SFX/sfx_click");
        LoadSfx(SfxId.Alert, "Audio/SFX/sfx_alert");
        LoadSfx(SfxId.Coin, "Audio/SFX/sfx_coin");
        LoadSfx(SfxId.Chop, "Audio/SFX/sfx_chop");
        LoadSfx(SfxId.ColonyBell, "Audio/SFX/sfx_colony_bell");
        LoadSfx(SfxId.Sail, "Audio/SFX/sfx_sail");
        LoadSfx(SfxId.Musket, "Audio/SFX/sfx_musket");
        LoadSfx(SfxId.Cannon, "Audio/SFX/sfx_cannon");
        LoadSfx(SfxId.Clash, "Audio/SFX/sfx_clash");
        LoadSfx(SfxId.Victory, "Audio/SFX/sfx_victory");
        LoadSfx(SfxId.Defeat, "Audio/SFX/sfx_defeat");
        LoadSfx(SfxId.Storm, "Audio/SFX/sfx_storm");

        // New UI & Navigation SFX
        LoadSfx(SfxId.UiHover, "Audio/SFX/sfx_ui_hover");
        LoadSfx(SfxId.TabSwitch, "Audio/SFX/sfx_tab_switch");
        LoadSfx(SfxId.NationSelect, "Audio/SFX/sfx_nation_select");
        LoadSfx(SfxId.StartVoyage, "Audio/SFX/sfx_start_voyage");
        LoadSfx(SfxId.ParchmentOpen, "Audio/SFX/sfx_parchment_open");
        LoadSfx(SfxId.EndTurn, "Audio/SFX/sfx_end_turn");

        // BGM
        LoadBgm(BgmId.MainMenu, "Audio/BGM/bgm_main_menu");
        LoadBgm(BgmId.SelectNation, "Audio/BGM/bgm_select_nation");
        LoadBgm(BgmId.NewWorld, "Audio/BGM/bgm_new_world");
        LoadBgm(BgmId.EuropePort, "Audio/BGM/bgm_europe_port");

        // Ambient
        LoadAmbient(AmbientId.OceanBreeze, "Audio/Ambient/amb_ocean_breeze");
    }

    private void LoadSfx(SfxId id, string resPath)
    {
        var clip = Resources.Load<AudioClip>(resPath);
        if (clip != null) sfxClips[id] = clip;
    }

    private void LoadBgm(BgmId id, string resPath)
    {
        var clip = Resources.Load<AudioClip>(resPath);
        if (clip != null) bgmClips[id] = clip;
    }

    private void LoadAmbient(AmbientId id, string resPath)
    {
        var clip = Resources.Load<AudioClip>(resPath);
        if (clip != null) ambientClips[id] = clip;
    }

    public static void Play(SfxId id, float volumeScale = 1f)
    {
        var inst = EnsureExists();
        if (inst != null)
            inst.PlaySfx(id, volumeScale);
    }

    public static void PlayMusic(BgmId id, float fadeDuration = 1.2f)
    {
        var inst = EnsureExists();
        if (inst != null)
            inst.PlayBgm(id, fadeDuration);
    }

    public static void PlayAmbience(AmbientId id, float fadeDuration = 1.2f)
    {
        var inst = EnsureExists();
        if (inst != null)
            inst.PlayAmbient(id, fadeDuration);
    }

    public void PlaySfx(SfxId id, float volumeScale = 1f)
    {
        if (IsMuted || sfxPool == null) return;
        if (!sfxClips.TryGetValue(id, out AudioClip clip) || clip == null)
            return;

        var src = sfxPool[poolIndex];
        poolIndex = (poolIndex + 1) % sfxPool.Length;

        bool varyPitch = id == SfxId.Click || id == SfxId.UiHover || id == SfxId.TabSwitch || id == SfxId.Chop || id == SfxId.Coin;
        src.pitch = varyPitch ? Random.Range(0.94f, 1.06f) : 1f;
        src.volume = Mathf.Clamp01(SfxVolume * volumeScale);
        src.PlayOneShot(clip);

        if (id == SfxId.Victory || id == SfxId.Defeat || id == SfxId.ColonyBell || id == SfxId.StartVoyage)
            TriggerMusicDuck(0.45f, 1.1f);
    }

    public void PlayBgm(BgmId id, float fadeDuration = 1.2f)
    {
        if (id == currentBgm && ActiveBgmSource != null && ActiveBgmSource.isPlaying)
            return;

        currentBgm = id;
        if (bgmFadeRoutine != null)
            StopCoroutine(bgmFadeRoutine);

        if (id == BgmId.None || !bgmClips.TryGetValue(id, out AudioClip nextClip) || nextClip == null)
        {
            bgmFadeRoutine = StartCoroutine(FadeOutAllBgm(fadeDuration));
            return;
        }

        AudioSource fromSrc = usingBgmA ? bgmSourceA : bgmSourceB;
        AudioSource toSrc = usingBgmA ? bgmSourceB : bgmSourceA;
        usingBgmA = !usingBgmA;

        toSrc.clip = nextClip;
        toSrc.volume = 0f;
        toSrc.Play();

        bgmFadeRoutine = StartCoroutine(CrossfadeBgm(fromSrc, toSrc, Mathf.Max(0.05f, fadeDuration)));
    }

    public void PlayAmbient(AmbientId id, float fadeDuration = 1.2f)
    {
        if (id == currentAmbient && ambientSource != null && ambientSource.isPlaying)
            return;

        currentAmbient = id;
        if (ambientFadeRoutine != null)
            StopCoroutine(ambientFadeRoutine);

        if (id == AmbientId.None || !ambientClips.TryGetValue(id, out AudioClip clip) || clip == null)
        {
            ambientFadeRoutine = StartCoroutine(FadeAmbient(0f, fadeDuration, true));
            return;
        }

        if (ambientSource.clip != clip)
            ambientSource.clip = clip;
        if (!ambientSource.isPlaying)
            ambientSource.Play();

        ambientFadeRoutine = StartCoroutine(FadeAmbient(TargetAmbientGain, fadeDuration, false));
    }

    private AudioSource ActiveBgmSource => usingBgmA ? bgmSourceA : bgmSourceB;
    private float TargetMusicGain => IsMuted ? 0f : MusicVolume * MUSIC_MAX_GAIN * duckMultiplier;
    private float TargetAmbientGain => IsMuted ? 0f : AmbientVolume * AMBIENT_MAX_GAIN;

    private IEnumerator CrossfadeBgm(AudioSource fromSrc, AudioSource toSrc, float duration)
    {
        float startFrom = fromSrc != null ? fromSrc.volume : 0f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (fromSrc != null) fromSrc.volume = Mathf.Lerp(startFrom, 0f, t);
            if (toSrc != null) toSrc.volume = Mathf.Lerp(0f, TargetMusicGain, t);
            yield return null;
        }
        if (fromSrc != null)
        {
            fromSrc.volume = 0f;
            fromSrc.Stop();
        }
        if (toSrc != null)
            toSrc.volume = TargetMusicGain;
        bgmFadeRoutine = null;
    }

    private IEnumerator FadeOutAllBgm(float duration)
    {
        float a0 = bgmSourceA != null ? bgmSourceA.volume : 0f;
        float b0 = bgmSourceB != null ? bgmSourceB.volume : 0f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
            if (bgmSourceA != null) bgmSourceA.volume = Mathf.Lerp(a0, 0f, t);
            if (bgmSourceB != null) bgmSourceB.volume = Mathf.Lerp(b0, 0f, t);
            yield return null;
        }
        if (bgmSourceA != null) { bgmSourceA.volume = 0f; bgmSourceA.Stop(); }
        if (bgmSourceB != null) { bgmSourceB.volume = 0f; bgmSourceB.Stop(); }
        bgmFadeRoutine = null;
    }

    private IEnumerator FadeAmbient(float target, float duration, bool stopAtEnd)
    {
        if (ambientSource == null) yield break;
        float start = ambientSource.volume;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
            ambientSource.volume = Mathf.Lerp(start, target, t);
            yield return null;
        }
        ambientSource.volume = target;
        if (stopAtEnd) ambientSource.Stop();
        ambientFadeRoutine = null;
    }

    private void TriggerMusicDuck(float duckLevel, float holdSeconds)
    {
        if (!gameObject.activeInHierarchy) return;
        if (duckRoutine != null) StopCoroutine(duckRoutine);
        duckRoutine = StartCoroutine(DuckMusicCoroutine(duckLevel, holdSeconds));
    }

    private IEnumerator DuckMusicCoroutine(float duckLevel, float holdSeconds)
    {
        duckMultiplier = Mathf.Clamp(duckLevel, 0.2f, 1f);
        RefreshActiveLoopVolumes();
        yield return new WaitForSecondsRealtime(holdSeconds);
        float elapsed = 0f;
        const float recover = 0.6f;
        while (elapsed < recover)
        {
            elapsed += Time.unscaledDeltaTime;
            duckMultiplier = Mathf.Lerp(duckLevel, 1f, elapsed / recover);
            RefreshActiveLoopVolumes();
            yield return null;
        }
        duckMultiplier = 1f;
        RefreshActiveLoopVolumes();
        duckRoutine = null;
    }

    private void RefreshActiveLoopVolumes()
    {
        if (bgmFadeRoutine == null && ActiveBgmSource != null && ActiveBgmSource.isPlaying)
            ActiveBgmSource.volume = TargetMusicGain;
        if (ambientFadeRoutine == null && ambientSource != null && ambientSource.isPlaying)
            ambientSource.volume = TargetAmbientGain;
    }

    public void SetMusicVolume(float volume)
    {
        MusicVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PREF_MUSIC_VOL, MusicVolume);
        RefreshActiveLoopVolumes();
        OnAudioSettingsChanged?.Invoke();
    }

    public void SetSfxVolume(float volume)
    {
        SfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PREF_SFX_VOL, SfxVolume);
        OnAudioSettingsChanged?.Invoke();
    }

    public void SetAmbientVolume(float volume)
    {
        AmbientVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PREF_AMB_VOL, AmbientVolume);
        RefreshActiveLoopVolumes();
        OnAudioSettingsChanged?.Invoke();
    }

    public void SetMuted(bool muted)
    {
        IsMuted = muted;
        PlayerPrefs.SetInt(PREF_MUTE, muted ? 1 : 0);
        RefreshActiveLoopVolumes();
        OnAudioSettingsChanged?.Invoke();
    }
}
