using UnityEngine;

namespace JamOut.Services
{
    public sealed class AudioHapticsManager : MonoBehaviour
    {
        [Header("6 Core SFX (G9)")]
        [SerializeField] private AudioClip tapClip;
        [SerializeField] private AudioClip exitClip;
        [SerializeField] private AudioClip bumpClip;
        [SerializeField] private AudioClip winClip;
        [SerializeField] private AudioClip loseClip;
        [SerializeField] private AudioClip buttonClip;

        private AudioSource _sfxSource;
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
                _sfxSource.playOnAwake = false;
                _sfxSource.spatialBlend = 0f;
            }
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

        private bool SoundEnabled => _save == null || _save.Data.soundEnabled;
        private bool HapticsEnabled => _save == null || _save.Data.hapticsEnabled;

        public void PlayTap()
        {
            PlayClip(tapClip, 1.0f, 0.85f);
            TriggerLightHaptic();
        }

        public void PlayExit(int comboCount)
        {
            float pitch = 1.0f + Mathf.Clamp(comboCount - 1, 0, 8) * 0.08f;
            PlayClip(exitClip, pitch, 0.9f);
        }

        public void PlayBump()
        {
            PlayClip(bumpClip, 1.0f, 0.95f);
            TriggerStrongHaptic();
        }

        public void PlayWin()
        {
            PlayClip(winClip, 1.0f, 0.95f);
            TriggerLightHaptic();
        }

        public void PlayLose()
        {
            PlayClip(loseClip, 1.0f, 0.9f);
            TriggerStrongHaptic();
        }

        public void PlayButton()
        {
            PlayClip(buttonClip, 1.0f, 0.8f);
            TriggerLightHaptic();
        }

        private void PlayClip(AudioClip clip, float pitch, float volume)
        {
            if (!SoundEnabled || clip == null || _sfxSource == null)
            {
                return;
            }
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, volume);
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
