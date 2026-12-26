using System.Collections;
using System.Linq;
using BlindsUp.Domain;
using BlindsUp.Infrastructure;
using BlindsUp.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BlindsUp.Editor {
    public class AnnouncementPlaybackTests {
        [UnityTest]
        public IEnumerator TimerButtonsReplaceOrCancelTheCurrentAnnouncement() {
            yield return new EnterPlayMode();
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var audio = Object.FindFirstObjectByType<TournamentAudio>();
            var sources = audio.GetComponents<AudioSource>();
            Assert.AreEqual(2, sources.Length);
            var effects = sources[0];
            var voice = sources[1];
            var keys = new[] { "Audio.Announce", "Audio.VoiceVolume", "Audio.EffectsVolume" };
            var original = keys.Select(key => PlayerPrefs.GetInt(key, -1)).ToArray();
            try {
                audio.SetOptions(true, 90, 80);
                Click("Sound");
                yield return null;
                Click("Preview");
                Assert.IsNotNull(voice.clip);
                Assert.AreEqual(0.9f, voice.volume, 0.001f);
                Click("Blind announcements");
                Assert.IsNull(voice.clip);
                Assert.IsFalse(audio.Announce);
                Click("Blind announcements");
                Assert.AreEqual(90, audio.VoiceVolume);
                Assert.AreEqual(80, audio.EffectsVolume);
                Click("Close");
                // Main uses the local library, which can have a single-level structure.
                var levels = new JsonBlindStructureRepository().Load().Active.levels;
                Click("Reset");
                Click("Next");
                if (levels.Count > 1) {
                    Assert.AreEqual(BlindAnnouncement.Recording(levels[1]), voice.clip.name);
                }
                else {
                    Assert.IsNull(voice.clip);
                    audio.Preview(levels[0]);
                }
                Click("Prev");
                Assert.IsNull(voice.clip);
                Click("Next");
                Click("Reset");
                Assert.IsNull(voice.clip);

                audio.Advance(new BlindLevel(60, 2, 4, 0));
                Assert.AreEqual("2_4_0", voice.clip.name);
                Assert.IsTrue(effects.isPlaying);
                audio.Advance(new BlindLevel(60, 125, 250, 25));
                Assert.AreEqual("125_250_25", voice.clip.name);
                yield return new WaitForSecondsRealtime(1.2f);
                Assert.IsTrue(voice.isPlaying);
                Assert.AreEqual(0.08f, effects.volume, 0.001f);
                audio.StopRound();
                Assert.IsFalse(voice.isPlaying);
                Assert.AreEqual(0.8f, effects.volume, 0.001f);
                audio.SetOptions(true, 100, 0);
                audio.Advance(new BlindLevel(60, 100, 200, 0));
                Assert.IsFalse(effects.isPlaying);
                yield return new WaitForSecondsRealtime(0.3f);
                Assert.Greater(voice.timeSamples, 0);
                audio.SetOptions(false, 100, 100);
                audio.Advance(new BlindLevel(60, 100, 200, 0));
                Assert.IsNull(voice.clip);
            }
            finally {
                for (var i = 0; i < keys.Length; i++) {
                    if (original[i] == -1) {
                        PlayerPrefs.DeleteKey(keys[i]);
                    }
                    else {
                        PlayerPrefs.SetInt(keys[i], original[i]);
                    }
                }
            }
            yield return new ExitPlayMode();
        }

        private static void Click(string name) {
            var button = GameObject.Find(name + "Button").GetComponent<Button>();
            Assert.IsTrue(button.interactable, name);
            button.onClick.Invoke();
        }
    }
}
