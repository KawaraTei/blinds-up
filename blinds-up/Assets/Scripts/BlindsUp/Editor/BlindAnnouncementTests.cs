using System.Linq;
using BlindsUp.Domain;
using BlindsUp.Infrastructure;
using NUnit.Framework;
using UnityEngine;

namespace BlindsUp.Editor {
    public class BlindAnnouncementTests {
        [Test]
        public void EveryPresetRoundHasItsOwnMatchingRecording() {
            foreach (var level in BlindStructureLibrary.CreateDefault().Structures.SelectMany(s => s.levels)) {
                var clip = BlindAnnouncementClips.FindRecording(level);
                Assert.IsNotNull(clip, BlindAnnouncement.Recording(level));
                Assert.Greater(clip.length, 3);
            }
        }

        [TestCase(0, 0, 0, "up small 0 big 0 end")]
        [TestCase(1250, 2500, 2500, "up small 1000 200 50 big 2000 500 anteAlso 2000 500 end")]
        [TestCase(300, 800, 600, "up small 300 big 800 ante 600 end")]
        [TestCase(30000001, 100000000, 0, "up small 3000 man 1 big 1 oku end")]
        [TestCase(8000, int.MaxValue, 0, "up small 8000 big 20 1 oku 4000 700 40 8 man 3000 600 40 7 end")]
        public void CustomAmountsUseJapanesePlaceValues(int small, int big, int ante, string expected) {
            var level = new BlindLevel(60, small, big, ante);
            CollectionAssert.AreEqual(expected.Split(' '), BlindAnnouncement.Words(level));
        }

        [Test]
        public void AllNumberPartsCanBeDecodedAndAssembled() {
            var words = new System.Collections.Generic.HashSet<string>();
            for (int digit = 0; digit <= 9; digit++) {
                var level = new BlindLevel(60, digit * 1111, digit * 10001, digit * 100000001);
                words.UnionWith(BlindAnnouncement.Words(level));
                var clip = BlindAnnouncementClips.Assemble(level);
                try {
                    Assert.IsNotNull(clip);
                    Assert.Greater(clip.length, 3);
                    var data = new float[clip.samples];
                    Assert.IsTrue(clip.GetData(data, 0));
                    Assert.IsTrue(data.Any(sample => Mathf.Abs(sample) > 0.01f));
                }
                finally {
                    Object.DestroyImmediate(clip);
                }
            }
            words.UnionWith(BlindAnnouncement.Words(new BlindLevel(60, 5, 10, 10)));
            foreach (var word in words) {
                var part = Resources.Load<AudioClip>("JP3/Parts/" + word);
                Assert.IsNotNull(part, word);
                var data = new float[part.samples];
                Assert.IsTrue(part.GetData(data, 0), word);
                Assert.IsTrue(data.Any(sample => Mathf.Abs(sample) > 0.01f), word);
            }
        }
    }
}
