using UnityEngine;

namespace JamOut.Services
{
    public sealed class AudioHapticsManager : MonoBehaviour
    {
        [Header("Core Gameplay SFX")]
        [SerializeField] private AudioClip tapClip;
        [SerializeField] private AudioClip exitClip;
        [SerializeField] private AudioClip bumpClip;
        [SerializeField] private AudioClip winClip;
        [SerializeField] private AudioClip loseClip;
        [SerializeField] private AudioClip buttonClip;

        [Header("Studio & Arcade Fun Audio")]
        [SerializeField] private AudioClip startupClip;
        [SerializeField] private AudioClip comboClip;
        [SerializeField] private AudioClip coinClip;
        [SerializeField] private AudioClip undoClip;
        [SerializeField] private AudioClip starClip;
        [SerializeField] private AudioClip unlockClip;
        [SerializeField] private AudioClip bgmClip;

        private AudioSource _sfxSource;
        private AudioSource _chimeSource;
        private AudioSource _bgmSource;
        private SaveManager _save;

        public void Initialize(SaveManager save)
        {
            _save = save;

            if (_sfxSource == null)
            {
                _sfxSource = gameObject.GetComponent<AudioSource>();
                if (_sfxSource == null)
                {
                    _sfxSource = gameObject.AddComponent<AudioSource>();
                }
                ConfigureOneShotSource(_sfxSource);
            }

            if (_chimeSource == null)
            {
                _chimeSource = gameObject.AddComponent<AudioSource>();
                ConfigureOneShotSource(_chimeSource);
            }

            if (_bgmSource == null)
            {
                _bgmSource = gameObject.AddComponent<AudioSource>();
                _bgmSource.playOnAwake = false;
                _bgmSource.spatialBlend = 0f;
                _bgmSource.loop = true;
                _bgmSource.volume = 0.16f;
            }
        }

        private static void ConfigureOneShotSource(AudioSource src)
        {
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = false;
        }

        public void SetClips(AudioClip tap, AudioClip exit, AudioClip bump, AudioClip win, AudioClip lose, AudioClip button)
        {
            tapClip = tap;
            exitClip = exit;
            bumpClip = bump;
            winClip = win;
            loseClip = lose;
            buttonClip = button;
        }

        public void SetExtraClips(
            AudioClip startup,
            AudioClip combo,
            AudioClip coin,
            AudioClip undo,
            AudioClip bgm,
            AudioClip star = null,
            AudioClip unlock = null)
        {
            if (startup != null) startupClip = startup;
            if (combo != null) comboClip = combo;
            if (coin != null) coinClip = coin;
            if (undo != null) undoClip = undo;
            if (star != null) starClip = star;
            if (unlock != null) unlockClip = unlock;
            if (bgm != null)
            {
                bgmClip = bgm;
                if (_bgmSource != null)
                {
                    _bgmSource.clip = bgmClip;
                }
            }
        }

        public bool SoundEnabled => _save == null || _save.Data.soundEnabled;
        public bool MusicEnabled => _save == null || _save.Data.musicEnabled;
        private bool HapticsEnabled => _save == null || _save.Data.hapticsEnabled;

        public void PlayStartup()
        {
            PlayOnSource(_chimeSource, startupClip, 1.0f, 0.90f);
        }

        public void PlayTap()
        {
            PlayOnSource(_sfxSource, tapClip, Random.Range(0.96f, 1.05f), 0.85f);
            TriggerLightHaptic();
        }

        public void PlayExit(int comboCount)
        {
            float pitch = 1.0f + Mathf.Clamp(comboCount - 1, 0, 8) * 0.08f;
            PlayOnSource(_sfxSource, exitClip, pitch, 0.88f);
        }

        public void PlayCombo(int comboCount)
        {
            if (comboCount < 2) return;
            float pitch = 1.0f + Mathf.Clamp(comboCount - 2, 0, 6) * 0.06f;
            PlayOnSource(_chimeSource, comboClip, pitch, 0.72f);
        }

        public void PlayBump()
        {
            PlayOnSource(_sfxSource, bumpClip, 1.0f, 0.92f);
            TriggerStrongHaptic();
        }

        public void PlayCoin()
        {
            PlayOnSource(_chimeSource, coinClip, 1.0f, 0.85f);
        }

        public void PlayUndo()
        {
            PlayOnSource(_sfxSource, undoClip, 1.0f, 0.88f);
        }

        public void PlayStar(int starIndex)
        {
            float pitch = 0.95f + Mathf.Clamp(starIndex, 0, 3) * 0.12f;
            PlayOnSource(_chimeSource, starClip != null ? starClip : coinClip, pitch, 0.88f);
        }

        public void PlayUnlock()
        {
            PlayOnSource(_chimeSource, unlockClip != null ? unlockClip : winClip, 1.0f, 0.90f);
        }

        public void PlayWin()
        {
            PlayOnSource(_chimeSource, winClip, 1.0f, 0.95f);
            TriggerLightHaptic();
        }

        public void PlayLose()
        {
            PlayOnSource(_chimeSource, loseClip, 1.0f, 0.88f);
            TriggerStrongHaptic();
        }

        public void PlayButton()
        {
            PlayOnSource(_sfxSource, buttonClip, Random.Range(0.98f, 1.04f), 0.80f);
            TriggerLightHaptic();
        }

        public void StartBgm()
        {
            if (_bgmSource == null || bgmClip == null) return;
            if (_bgmSource.clip != bgmClip)
            {
                _bgmSource.clip = bgmClip;
            }
            RefreshAudioSettings();
        }

        public void RefreshSoundState()
        {
            RefreshAudioSettings();
        }

        public void RefreshAudioSettings()
        {
            if (_bgmSource == null || bgmClip == null) return;
            if (MusicEnabled)
            {
                if (!_bgmSource.isPlaying)
                {
                    _bgmSource.clip = bgmClip;
                    _bgmSource.Play();
                }
            }
            else if (_bgmSource.isPlaying)
            {
                _bgmSource.Pause();
            }
        }

        private void PlayOnSource(AudioSource src, AudioClip clip, float pitch, float volume)
        {
            if (!SoundEnabled || clip == null || src == null)
            {
                return;
            }
            src.pitch = pitch;
            src.PlayOneShot(clip, volume);
        }

        public void TriggerLightHaptic()
        {
            if (!HapticsEnabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            TriggerAndroidVibration(18);
#endif
        }

        public void TriggerStrongHaptic()
        {
            if (!HapticsEnabled) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void TriggerAndroidVibration(long ms)
        {
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator != null)
                    {
                        vibrator.Call("vibrate", ms);
                    }
                }
            }
            catch
            {
                // Ignore vibration failures on devices without vibrator permission/hardware
            }
        }
#endif
    }
}
