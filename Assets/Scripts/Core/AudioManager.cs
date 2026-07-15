using System.Collections.Generic;
using HighwayHavoc.SaveSystem;
using UnityEngine;

namespace HighwayHavoc.Core
{
    /// <summary>Every one-shot sound in the game (MDD audio list + Feature 009).</summary>
    public enum Sfx
    {
        ButtonClick, Purchase, Select, Coin, Shield, Magnet,
        MissionComplete, Crash, GameOver, RewardClaim, NewHighScore, Error
    }

    /// <summary>Looping background tracks.</summary>
    public enum MusicTrack { None, Menu, Gameplay }

    /// <summary>
    /// Centralized audio service (Feature 009): one music channel + one SFX
    /// channel, volumes driven by the saved settings (master × music/sfx).
    ///
    /// - Placed in scenes by the scene builder so every clip below is
    ///   INSPECTOR-ASSIGNABLE. Any clip left empty gets a small PROCEDURAL
    ///   placeholder tone generated at startup — the game is fully audible
    ///   with zero audio files, and real clips can be dropped in per-slot
    ///   whenever the audio pass happens.
    /// - Self-bootstrapping singleton like SaveManager/SceneLoader (survives
    ///   scene loads; duplicates from other scenes destroy themselves), so
    ///   music continues across menu <-> gameplay transitions.
    /// - SFX play on UNSCALED time semantics (PlayOneShot is unaffected by
    ///   timeScale), so pause/game-over UI still clicks.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager _instance;

        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("[AudioManager]");
                    _instance = go.AddComponent<AudioManager>(); // Awake completes setup
                }
                return _instance;
            }
        }

        [Header("Music (looping; empty = generated placeholder pad)")]
        public AudioClip menuMusic;
        public AudioClip gameplayMusic;

        [Header("SFX (empty slots = generated placeholder tones)")]
        public AudioClip buttonClick;
        public AudioClip purchase;
        public AudioClip select;
        public AudioClip coin;
        public AudioClip shield;
        public AudioClip magnet;
        public AudioClip missionComplete;
        public AudioClip crash;
        public AudioClip gameOver;
        public AudioClip rewardClaim;
        public AudioClip newHighScore;
        public AudioClip error;

        [Header("Mix")]
        [Tooltip("Music loudness relative to SFX (music should sit behind the action).")]
        [Range(0f, 1f)]
        [SerializeField] private float musicBaseLevel = 0.5f;

        private AudioSource _musicSource;
        private AudioSource _sfxSource;
        private MusicTrack _currentTrack = MusicTrack.None;
        private readonly Dictionary<Sfx, AudioClip> _sfxClips = new Dictionary<Sfx, AudioClip>();

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject); // a scene-placed copy already exists from an earlier scene
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;

            BuildClipTable();
            ApplyVolumes();
        }

        /// <summary>Maps enum -> assigned clip, generating placeholders for empty slots.</summary>
        private void BuildClipTable()
        {
            _sfxClips[Sfx.ButtonClick]     = buttonClick     != null ? buttonClick     : ToneSynth.Blip("click", 900f, 0.05f);
            _sfxClips[Sfx.Purchase]        = purchase        != null ? purchase        : ToneSynth.Sequence("purchase", 0.09f, 523f, 659f, 784f);
            _sfxClips[Sfx.Select]          = select          != null ? select          : ToneSynth.Sequence("select", 0.07f, 659f, 880f);
            _sfxClips[Sfx.Coin]            = coin            != null ? coin            : ToneSynth.Sequence("coin", 0.05f, 1319f, 1760f);
            _sfxClips[Sfx.Shield]          = shield          != null ? shield          : ToneSynth.Sequence("shield", 0.1f, 440f, 587f);
            _sfxClips[Sfx.Magnet]          = magnet          != null ? magnet          : ToneSynth.Sequence("magnet", 0.1f, 587f, 440f);
            _sfxClips[Sfx.MissionComplete] = missionComplete != null ? missionComplete : ToneSynth.Sequence("mission", 0.11f, 523f, 659f, 784f, 1047f);
            _sfxClips[Sfx.Crash]           = crash           != null ? crash           : ToneSynth.Noise("crash", 0.25f);
            _sfxClips[Sfx.GameOver]        = gameOver        != null ? gameOver        : ToneSynth.Sequence("gameover", 0.16f, 392f, 330f, 262f);
            _sfxClips[Sfx.RewardClaim]     = rewardClaim     != null ? rewardClaim     : ToneSynth.Sequence("claim", 0.08f, 784f, 1047f);
            _sfxClips[Sfx.NewHighScore]    = newHighScore    != null ? newHighScore    : ToneSynth.Sequence("highscore", 0.12f, 523f, 659f, 784f, 1047f, 1319f);
            _sfxClips[Sfx.Error]           = error           != null ? error           : ToneSynth.Blip("error", 180f, 0.15f);
        }

        // ---- Static convenience (short call sites everywhere) ----

        public static void Play(Sfx sfx) => Instance.PlaySfxInternal(sfx);
        public static void PlayMusic(MusicTrack track) => Instance.PlayMusicInternal(track);

        /// <summary>Re-reads the saved volume settings. SettingsUI calls this on every slider move.</summary>
        public void ApplyVolumes()
        {
            var s = SaveManager.Instance.Data.settings;
            if (_musicSource != null)
                _musicSource.volume = s.masterVolume * s.musicVolume * musicBaseLevel;
            // SFX volume is applied per-shot in PlaySfxInternal.
        }

        private void PlaySfxInternal(Sfx sfx)
        {
            var s = SaveManager.Instance.Data.settings;
            float vol = s.masterVolume * s.sfxVolume;
            if (vol <= 0.001f) return;
            if (_sfxClips.TryGetValue(sfx, out var clip) && clip != null)
                _sfxSource.PlayOneShot(clip, vol);
        }

        private void PlayMusicInternal(MusicTrack track)
        {
            if (track == _currentTrack) return; // already playing — don't restart
            _currentTrack = track;

            AudioClip clip = null;
            switch (track)
            {
                case MusicTrack.Menu:
                    clip = menuMusic != null ? menuMusic : ToneSynth.Pad("menupad", 110f, 165f);
                    break;
                case MusicTrack.Gameplay:
                    clip = gameplayMusic != null ? gameplayMusic : ToneSynth.Pad("gamepad", 131f, 196f);
                    break;
            }

            _musicSource.Stop();
            if (clip != null)
            {
                _musicSource.clip = clip;
                _musicSource.Play();
            }
        }
    }

    /// <summary>
    /// Tiny procedural tone generator for placeholder audio (Feature 009).
    /// Sine blips, note sequences, noise bursts, and soft looping pads — just
    /// enough to make every event audible until real clips are assigned.
    /// </summary>
    public static class ToneSynth
    {
        private const int SampleRate = 22050;

        /// <summary>One decaying sine blip.</summary>
        public static AudioClip Blip(string name, float frequency, float duration)
        {
            int n = (int)(SampleRate * duration);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float envelope = 1f - (float)i / n; // linear decay
                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * 0.5f;
            }
            return MakeClip(name, data);
        }

        /// <summary>Consecutive blips — cheap arpeggios/jingles.</summary>
        public static AudioClip Sequence(string name, float noteDuration, params float[] frequencies)
        {
            int perNote = (int)(SampleRate * noteDuration);
            var data = new float[perNote * frequencies.Length];
            for (int f = 0; f < frequencies.Length; f++)
            {
                for (int i = 0; i < perNote; i++)
                {
                    float t = (float)i / SampleRate;
                    float envelope = 1f - (float)i / perNote;
                    data[f * perNote + i] =
                        Mathf.Sin(2f * Mathf.PI * frequencies[f] * t) * envelope * 0.45f;
                }
            }
            return MakeClip(name, data);
        }

        /// <summary>Decaying white noise — the crash.</summary>
        public static AudioClip Noise(string name, float duration)
        {
            int n = (int)(SampleRate * duration);
            var data = new float[n];
            var rng = new System.Random(12345); // deterministic — same crash every time
            for (int i = 0; i < n; i++)
            {
                float envelope = 1f - (float)i / n;
                data[i] = ((float)rng.NextDouble() * 2f - 1f) * envelope * envelope * 0.5f;
            }
            return MakeClip(name, data);
        }

        /// <summary>Quiet two-note chord loop — placeholder background music.</summary>
        public static AudioClip Pad(string name, float freqA, float freqB)
        {
            const float duration = 4f; // seamless loop: both frequencies complete whole cycles
            int n = (int)(SampleRate * duration);
            var data = new float[n];
            float fa = Mathf.Round(freqA * duration) / duration; // snap to loop-safe frequencies
            float fb = Mathf.Round(freqB * duration) / duration;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float slowPulse = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t / duration);
                data[i] = (Mathf.Sin(2f * Mathf.PI * fa * t) + Mathf.Sin(2f * Mathf.PI * fb * t))
                          * 0.5f * 0.22f * slowPulse;
            }
            return MakeClip(name, data);
        }

        private static AudioClip MakeClip(string name, float[] data)
        {
            var clip = AudioClip.Create("tone_" + name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
