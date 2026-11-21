using System;
using UnityEngine;

namespace HeartOfTheRain.App.Settings
{
    [DisallowMultipleComponent]
    public sealed class HomeMusicPlayer : MonoBehaviour
    {
        AudioSource music;
        Func<bool> isMenu;
        bool focused = true, suspended, playing, started;

        public void Configure(AudioClip clip, Func<bool> isMenu)
        {
            this.isMenu = isMenu;
            if (music) return;

            music = gameObject.AddComponent<AudioSource>();
            music.clip = clip;
            music.playOnAwake = false;
            music.loop = true;
            music.spatialBlend = 0;
            music.volume = .17f;

            EnsureListener();
        }

        void EnsureListener()
        {
            foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (listener.isActiveAndEnabled) return;
            gameObject.AddComponent<AudioListener>();
        }

        public void SetMusicEnabled(bool enabled)
        {
            if (music) music.mute = !enabled;
        }

        void LateUpdate() => UpdatePlayback();

        void OnApplicationFocus(bool value)
        {
            focused = value;
            UpdatePlayback();
        }

        void OnApplicationPause(bool value)
        {
            suspended = value;
            UpdatePlayback();
        }

        void OnDisable()
        {
            if (music) music.Pause();
            playing = false;
        }

        void UpdatePlayback()
        {
            if (!music || !isActiveAndEnabled) return;
            bool shouldPlay = focused && !suspended && isMenu();
            if (playing == shouldPlay) return;
            playing = shouldPlay;
            if (!playing)
            {
                music.Pause();
                return;
            }

            EnsureListener();
            SetMusicEnabled(PlayerPrefs.GetInt("HeartOfTheRain.Settings.v1.music", 1) != 0);
            if (started) music.UnPause();
            else
            {
                music.Play();
                started = true;
            }
        }
    }
}
