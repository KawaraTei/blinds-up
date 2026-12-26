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
            // Home Poker Tourney's 10,000 (scaled by 100) and 300 chip examples.
            // https://homepokertourney.org/blinds_samples.htm
            var structures = new List<BlindStructure> {
                NoAnte("Standard - No Ante", 1, 2, 3, 4, 5, 7, 8, 10, 15, 20, 30, 40, 50, 60, 80),
                NoAnte("Turbo - No Ante", 1, 2, 3, 5, 10, 15, 25, 50, 75, 100, 150, 200),
                // Chicago Series of Poker 2025, levels 2-21 scaled by 100, no breaks.
                // https://www.chicagocharitablegames.com/wp-content/uploads/2025/08/2025-CSOP-Tournament-Structure-Sheets.pdf#page=2
                new("Big Blind Ante", new[] {
                    (1, 2), (1, 3), (2, 3), (2, 4), (3, 6), (4, 8), (5, 10),
                    (6, 12), (8, 16), (10, 20), (10, 30), (20, 40), (30, 60),
                    (40, 80), (50, 100), (60, 120), (80, 160), (100, 200),
                    (150, 300), (200, 400)
                }.Select((pair, index) => new BlindLevel(600, pair.Item1, pair.Item2, index < 2 ? 0 : pair.Item2)))
            };
            if (previous != null) {
                structures.Insert(0, previous);
            }
            return new BlindStructureLibrary(structures, structures[0].name);
        }

        private static BlindStructure NoAnte(string name, params int[] smallBlinds) {
            return new BlindStructure(name, smallBlinds.Select(small => new BlindLevel(600, small, small * 2, 0)));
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
