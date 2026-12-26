using System;

namespace BlindsUp.Domain {
    [Serializable]
    public class BlindLevel {
        public int durationSeconds;
        public int smallBlind;
        public int bigBlind;
        public int ante;

        public BlindLevel(int durationSeconds, int smallBlind, int bigBlind, int ante) {
            this.durationSeconds = Math.Max(1, durationSeconds);
            this.smallBlind = Math.Max(0, smallBlind);
            this.bigBlind = Math.Max(0, bigBlind);
            this.ante = Math.Max(0, ante);
        }

        public BlindLevel Clone() {
            return new BlindLevel(durationSeconds, smallBlind, bigBlind, ante);
        }
    }
}
