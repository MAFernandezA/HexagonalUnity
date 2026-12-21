using UnityEngine;

// Sonido del juego. Los volúmenes se guardan en PlayerPrefs y sobreviven al cambio de escena.
public class GameAudio : MonoBehaviour {
    public static GameAudio Instance { get; private set; }

    const string MasterKey = "HexCombat.Master";
    const string MusicKey = "HexCombat.Music";
    const string SfxKey = "HexCombat.Sfx";
    const string MuteKey = "HexCombat.Mute";

    AudioSource music;
    AudioSource sfx;
    AudioClip menuMusic;
    AudioClip combatMusic;
    AudioClip clickClip;
    AudioClip hoverClip;
    AudioClip confirmClip;
    AudioClip backClip;
    bool combatTrack;

    public float Master { get; private set; }
    public float Music { get; private set; }
    public float Sfx { get; private set; }
    public bool Muted { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() {
        Instance = null;
    }

    public static GameAudio Ensure() {
        if (Instance != null)
            return Instance;

        var host = new GameObject("GameAudio");
        DontDestroyOnLoad(host);
        Instance = host.AddComponent<GameAudio>();
        Instance.Build();
        return Instance;
    }

    void Build() {
        Master = PlayerPrefs.GetFloat(MasterKey, 0.8f);
        Music = PlayerPrefs.GetFloat(MusicKey, 0.55f);
        Sfx = PlayerPrefs.GetFloat(SfxKey, 0.8f);
        Muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;

        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        music.spatialBlend = 0f;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.loop = false;
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;

        menuMusic = MakeMusic("MenuMusic", 8f, 110f, 164.81f, 196f, 0.18f);
        combatMusic = MakeMusic("CombatMusic", 6f, 98f, 146.83f, 185f, 0.22f);
        clickClip = MakeBlip("Click", 0.07f, 740f, 0.35f);
        hoverClip = MakeBlip("Hover", 0.04f, 520f, 0.16f);
        confirmClip = MakeBlip("Confirm", 0.12f, 620f, 0.32f);
        backClip = MakeBlip("Back", 0.09f, 340f, 0.28f);
        ApplyVolumes();
        PlayMenuMusic();
    }

    public void PlayMenuMusic() {
        combatTrack = false;
        PlayTrack(menuMusic);
    }

    public void PlayCombatMusic() {
        combatTrack = true;
        PlayTrack(combatMusic);
    }

    public void PlayClick() {
        PlaySfx(clickClip);
    }

    public void PlayHover() {
        PlaySfx(hoverClip);
    }

    public void PlayConfirm() {
        PlaySfx(confirmClip);
    }

    public void PlayBack() {
        PlaySfx(backClip);
    }

    public void SetMaster(float value) {
        Master = Mathf.Clamp01(value);
        Save();
    }

    public void SetMusic(float value) {
        Music = Mathf.Clamp01(value);
        Save();
    }

    public void SetSfx(float value) {
        Sfx = Mathf.Clamp01(value);
        Save();
        PlayClick();
    }

    public void SetMuted(bool muted) {
        Muted = muted;
        Save();
        if (!Muted)
            PlayClick();
    }

    void Save() {
        PlayerPrefs.SetFloat(MasterKey, Master);
        PlayerPrefs.SetFloat(MusicKey, Music);
        PlayerPrefs.SetFloat(SfxKey, Sfx);
        PlayerPrefs.SetInt(MuteKey, Muted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyVolumes();
        if (!music.isPlaying)
            PlayTrack(combatTrack ? combatMusic : menuMusic);
    }

    void ApplyVolumes() {
        AudioListener.volume = Muted ? 0f : Master;
        if (music != null)
            music.volume = Music;
        if (sfx != null)
            sfx.volume = Sfx;
    }

    void PlayTrack(AudioClip clip) {
        if (music == null || clip == null)
            return;
        if (music.clip == clip && music.isPlaying)
            return;
        music.clip = clip;
        music.Play();
    }

    void PlaySfx(AudioClip clip) {
        if (sfx == null || clip == null)
            return;
        sfx.PlayOneShot(clip, 1f);
    }

    static AudioClip MakeBlip(string name, float seconds, float frequency, float gain) {
        return MakeClip(name, seconds, time => {
            float envelope = Mathf.Exp(-time * 28f);
            return Mathf.Sin(2f * Mathf.PI * frequency * time) * envelope * gain;
        });
    }

    static AudioClip MakeMusic(string name, float seconds, float root, float third, float fifth, float gain) {
        return MakeClip(name, seconds, time => {
            float pulse = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 0.25f * time);
            float wave = Mathf.Sin(2f * Mathf.PI * root * time)
                + 0.55f * Mathf.Sin(2f * Mathf.PI * third * time)
                + 0.35f * Mathf.Sin(2f * Mathf.PI * fifth * time);
            return wave * pulse * gain * 0.28f;
        });
    }

    static AudioClip MakeClip(string name, float seconds, System.Func<float, float> sample) {
        const int rate = 22050;
        int count = Mathf.CeilToInt(seconds * rate);
        var data = new float[count];
        for (int i = 0; i < count; i++)
            data[i] = Mathf.Clamp(sample(i / (float)rate), -1f, 1f);
        AudioClip clip = AudioClip.Create(name, count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
