using System.Collections.Generic;
using System.Linq;
using BlindsUp.Domain;
using BlindsUp.Infrastructure;
using UnityEngine;

namespace BlindsUp.Runtime {
    public sealed class TournamentAudio : MonoBehaviour {
        private const float voiceDelay = 0.8f;
        private const string voiceKey = "Audio.Announce";
        private const string speechKey = "Audio.VoiceVolume";
        private const string effectsKey = "Audio.EffectsVolume";
        private AudioSource effects;
        private AudioSource voice;
        private AudioClip start;
        private AudioClip warning;
        private AudioClip[] advances;
        private AudioClip custom;
        private double speechStart;

        public bool Announce { get; private set; }
        public int VoiceVolume { get; private set; }
        public int EffectsVolume { get; private set; }

        public void Initialize(IEnumerable<AudioClip> clips) {
            effects = gameObject.AddComponent<AudioSource>();
            voice = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = voice.playOnAwake = false;
            start = clips.FirstOrDefault(c => c != null && c.name == "Horagai");
            warning = clips.FirstOrDefault(c => c != null && c.name == "Hyoshigi2");
            advances = clips.Where(c => c != null && c != start && c != warning).ToArray();

            Announce = PlayerPrefs.GetInt(voiceKey, 1) != 0;
            VoiceVolume = Mathf.Clamp(PlayerPrefs.GetInt(speechKey, 100), 0, 100);
            EffectsVolume = Mathf.Clamp(PlayerPrefs.GetInt(effectsKey, 100), 0, 100);
            voice.volume = VoiceVolume / 100f;
            effects.volume = EffectsVolume / 100f;
        }

        public void SetOptions(bool announce, int speechPercent, int effectsPercent) {
            Announce = announce;
            VoiceVolume = Mathf.Clamp(speechPercent, 0, 100);
            EffectsVolume = Mathf.Clamp(effectsPercent, 0, 100);
            PlayerPrefs.SetInt(voiceKey, Announce ? 1 : 0);
            PlayerPrefs.SetInt(speechKey, VoiceVolume);
            PlayerPrefs.SetInt(effectsKey, EffectsVolume);
            voice.volume = VoiceVolume / 100f;
            if (!Announce || VoiceVolume == 0) {
                StopVoice();
            }
            effects.volume = EffectsVolume / 100f;
            RefreshDucking();
        }

        public void StartSound() => PlayEffect(start);
        public void WarningSound() => PlayEffect(warning);

        private void PlayEffect(AudioClip clip) {
            if (clip != null && EffectsVolume > 0) {
                effects.PlayOneShot(clip);
            }
        }

        public void StopRound() {
            effects.Stop();
            StopVoice();
        }

        public void Advance(BlindLevel level) {
            StopRound();
            var playEffect = advances.Length > 0 && EffectsVolume > 0;
            if (playEffect) {
                PlayEffect(advances[Random.Range(0, advances.Length)]);
            }
            Speak(level, playEffect ? voiceDelay : 0f);
        }

        public void Preview(BlindLevel level) {
            StopVoice();
            Speak(level, 0f);
        }

        private void Speak(BlindLevel level, float delay) {
            if (!Announce || VoiceVolume == 0) {
                return;
            }
            var clip = BlindAnnouncementClips.FindRecording(level);
            if (clip == null) {
                custom = BlindAnnouncementClips.Assemble(level);
                clip = custom;
            }
            if (clip == null) {
                return;
            }
            voice.clip = clip;
            speechStart = AudioSettings.dspTime + delay;
            voice.PlayDelayed(delay);
        }

        private void Update() => RefreshDucking();

        private void RefreshDucking() {
            if (voice.clip == null) {
                return;
            }
            var elapsed = (float)(AudioSettings.dspTime - speechStart);
            if (elapsed > 0f && !voice.isPlaying) {
                StopVoice();
                return;
            }
            // Fade the chime down just before the first spoken word.
            var fade = Mathf.InverseLerp(-0.28f, 0f, elapsed);
            effects.volume = EffectsVolume / 100f * Mathf.Lerp(1f, 0.10f, fade);
        }

        private void StopVoice() {
            voice.Stop();
            voice.clip = null;
            if (custom != null) {
                Destroy(custom);
                custom = null;
            }
            effects.volume = EffectsVolume / 100f;
        }

        private void OnDestroy() {
            if (custom != null) {
                Destroy(custom);
            }
        }
    }
}
