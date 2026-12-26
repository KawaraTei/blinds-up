using System;
using System.Collections.Generic;
using System.Linq;

namespace BlindsUp.Domain {
    [Serializable]
    public class BlindStructure {
        public string name;
        public List<BlindLevel> levels;

        public BlindStructure(string name, IEnumerable<BlindLevel> levels) {
            this.name = name.Trim();
            this.levels = levels.Select(level => level.Clone()).ToList();
            if (this.levels.Count == 0) {
                this.levels.Add(new BlindLevel(600, 1, 2, 0));
            }
        }

        public BlindLevel GetLevel(int index) {
            var clampedIndex = Math.Clamp(index, 0, levels.Count - 1);
            return levels[clampedIndex];
        }

        public BlindStructure Clone() {
            return new BlindStructure(name, levels);
        }
    }
}
