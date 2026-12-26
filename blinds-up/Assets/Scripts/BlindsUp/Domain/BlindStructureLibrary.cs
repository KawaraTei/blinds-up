using System;
using System.Collections.Generic;
using System.Linq;

namespace BlindsUp.Domain {
    public class BlindStructureLibrary {
        public IReadOnlyList<BlindStructure> Structures { get; }
        public BlindStructure Active { get; }

        public BlindStructureLibrary(IReadOnlyList<BlindStructure> structures, string activeName) {
            Structures = structures;
            Active = structures.FirstOrDefault(item => item.name == activeName) ?? structures[0];
        }

        public static BlindStructureLibrary CreateDefault(BlindStructure previous = null) {
            // At 5/10 and 25/50 the smallest denomination can leave the table.
            // Each individual bet takes at most four chips of 1, 5, 25 or 100.
            int[] standard = { 1, 2, 3, 5, 10, 15, 25, 50, 75, 100, 125, 150, 200 };
            int[] turbo = { 1, 2, 5, 10, 25, 50, 100, 200 };
            var structures = new List<BlindStructure> {
                Preset("Standard - No Ante", standard, false),
                Preset("Turbo - No Ante", turbo, false),
                Preset("Big Blind Ante", standard, true),
                Preset("Turbo - Big Blind Ante", turbo, true)
            };
            if (previous != null) {
                structures.Insert(0, previous);
            }
            return new BlindStructureLibrary(structures, structures[0].name);
        }

        private static BlindStructure Preset(string name, int[] smallBlinds, bool bigBlindAnte) {
            return new BlindStructure(name, smallBlinds.Select((small, index) => {
                var big = small * 2;
                return new BlindLevel(600, small, big, bigBlindAnte && index >= 2 ? big : 0);
            }));
        }

        public BlindStructureLibrary Select(string name) {
            if (!Structures.Any(item => item.name == name)) {
                throw new ArgumentException("Structure not found.");
            }
            return new BlindStructureLibrary(Structures, name);
        }

        public BlindStructureLibrary Save(string originalName, BlindStructure edited, bool asCopy) {
            var saved = edited.Clone();
            if (string.IsNullOrWhiteSpace(saved.name)) {
                throw new ArgumentException("Enter a structure name.");
            }
            if (asCopy && string.Equals(originalName, saved.name, StringComparison.OrdinalIgnoreCase)) {
                throw new ArgumentException("Enter a different name to save a copy.");
            }

            var next = Structures.ToList();
            var replaceIndex = -1;
            if (!asCopy && originalName != null) {
                replaceIndex = next.FindIndex(item => item.name == originalName);
                if (replaceIndex < 0) {
                    throw new ArgumentException("Structure not found.");
                }
            }
            var duplicateIndex = next.FindIndex(item => string.Equals(item.name, saved.name, StringComparison.OrdinalIgnoreCase));
            if (duplicateIndex >= 0 && duplicateIndex != replaceIndex) {
                throw new ArgumentException("That name is already in use.");
            }

            if (replaceIndex < 0) {
                next.Add(saved);
            }
            else {
                next[replaceIndex] = saved;
            }
            return new BlindStructureLibrary(next, saved.name);
        }

        public BlindStructureLibrary Delete(string name) {
            if (name == Active.name) {
                throw new ArgumentException("Select another structure before deleting this one.");
            }
            return new BlindStructureLibrary(Structures.Where(item => item.name != name).ToList(), Active.name);
        }
    }
}
