using System;
using System.Collections.Generic;
using BlindsUp.Domain;

namespace BlindsUp.Infrastructure {
    [Serializable]
    public class BlindStructureSaveData {
        public int presetVersion;
        public string activeName;
        public List<BlindStructure> structures;
    }

    [Serializable]
    internal class LegacyBlindStructureSaveData {
        public List<BlindLevel> levels;
    }
}
