using System.Collections.Generic;
using BlindsUp.Domain;
using UnityEngine;

namespace BlindsUp.Infrastructure {
    public static class BlindAnnouncementClips {
        private const string root = "JP3/";

        public static AudioClip FindRecording(BlindLevel level) =>
            Resources.Load<AudioClip>(root + "Rounds/" + BlindAnnouncement.Recording(level));

        // Only custom amounts need a transient clip. Join in PCM so a slow
        // frame or a busy phone cannot introduce pauses inside a number.
        public static AudioClip Assemble(BlindLevel level) {
            var segments = new List<(AudioClip clip, int offset)>();
            var length = 0;
            var frequency = 0;
            foreach (var word in BlindAnnouncement.Words(level)) {
                var part = Resources.Load<AudioClip>(root + "Parts/" + word);
                if (part == null || part.channels != 1 || (frequency != 0 && part.frequency != frequency)) {
                    Debug.LogWarning($"Missing or incompatible JP3 voice clip: {word}");
                    return null;
                }
                frequency = part.frequency;
                if (word is "small" or "big" or "ante" or "anteAlso") {
                    length += frequency / 4;
                }
                segments.Add((part, length));
                length += part.samples;
            }

            var samples = new float[length];
            foreach (var (clip, offset) in segments) {
                var data = new float[clip.samples];
                if (!clip.GetData(data, 0)) {
                    return null;
                }
                data.CopyTo(samples, offset);
            }

            var result = AudioClip.Create(BlindAnnouncement.Recording(level), length, 1, frequency, false);
            result.SetData(samples, 0);
            return result;
        }
    }
}
