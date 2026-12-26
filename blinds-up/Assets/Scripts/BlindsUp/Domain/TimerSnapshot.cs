using System.Collections.Generic;

namespace BlindsUp.Domain {
    public class TimerSnapshot {
        public BlindStructure structure;
        public int currentRoundIndex;
        public int remainingSeconds;
        public bool isRunning;
        public bool isWarning;
        public bool isFinished;
        public List<BlindLevel> upcomingLevels;

        public BlindLevel currentLevel => structure.GetLevel(currentRoundIndex);
    }
}
