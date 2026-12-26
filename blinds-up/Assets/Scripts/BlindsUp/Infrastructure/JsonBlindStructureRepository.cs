using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BlindsUp.Domain;
using UnityEngine;

namespace BlindsUp.Infrastructure {
    public class JsonBlindStructureRepository : IBlindStructureRepository {
        private const int presetVersion = 1;
        private const string fileName = "blind-structure.json";
        private readonly string filePath;

        public JsonBlindStructureRepository() : this(Application.persistentDataPath) {
        }

        public JsonBlindStructureRepository(string saveDirectoryPath) {
            filePath = Path.Combine(saveDirectoryPath, fileName);
        }

        public BlindStructureLibrary Load() {
            if (!File.Exists(filePath)) {
                return BlindStructureLibrary.CreateDefault();
            }

            try {
                var json = File.ReadAllText(filePath);
                var data = JsonUtility.FromJson<BlindStructureSaveData>(json);
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var structures = data?.structures?
                    .Where(item => !string.IsNullOrWhiteSpace(item?.name) && HasLevels(item.levels)
                        && names.Add(item.name.Trim()))
                    .Select(item => item.Clone()).ToList();
                if (structures != null && structures.Count > 0) {
                    if (data.presetVersion < presetVersion) {
                        UpgradeOriginalPresets(structures);
                    }
                    return new BlindStructureLibrary(structures, data.activeName);
                }

                var legacy = JsonUtility.FromJson<LegacyBlindStructureSaveData>(json);
                if (HasLevels(legacy?.levels)) {
                    return BlindStructureLibrary.CreateDefault(new BlindStructure("My Structure", legacy.levels));
                }
            }
            catch (Exception exception) {
                Debug.LogWarning($"Failed to load blind structures from {filePath}: {exception.Message}");
            }
            return BlindStructureLibrary.CreateDefault();
        }

        // The original format saved presets and user edits together without IDs.
        // Only replace exact originals. Keep edits, deletions and the active name.
        private static void UpgradeOriginalPresets(List<BlindStructure> structures) {
            var defaults = BlindStructureLibrary.CreateDefault().Structures;
            foreach (var preset in defaults) {
                var index = structures.FindIndex(s => s.name == preset.name);
                if (index >= 0 && IsOriginalPreset(structures[index])) {
                    structures[index] = preset;
                }
            }

            var turboAnte = defaults.Single(s => s.name == "Turbo - Big Blind Ante");
            if (!structures.Any(s => string.Equals(s.name, turboAnte.name, StringComparison.OrdinalIgnoreCase))) {
                structures.Add(turboAnte);
            }
        }

        private static bool IsOriginalPreset(BlindStructure structure) {
            if (structure.levels.Any(l => l.durationSeconds != 600)) {
                return false;
            }

            var blinds = structure.levels.Select(l => (l.smallBlind, l.bigBlind, l.ante));
            if (structure.name == "Big Blind Ante") {
                var original = new[] {
                    (1, 2), (1, 3), (2, 3), (2, 4), (3, 6), (4, 8), (5, 10),
                    (6, 12), (8, 16), (10, 20), (10, 30), (20, 40), (30, 60),
                    (40, 80), (50, 100), (60, 120), (80, 160), (100, 200),
                    (150, 300), (200, 400)
                };
                return blinds.SequenceEqual(original.Select((p, i) => (p.Item1, p.Item2, i < 2 ? 0 : p.Item2)));
            }
            var amounts = structure.name switch {
                "Standard - No Ante" => new[] { 1, 2, 3, 4, 5, 7, 8, 10, 15, 20, 30, 40, 50, 60, 80 },
                "Turbo - No Ante" => new[] { 1, 2, 3, 5, 10, 15, 25, 50, 75, 100, 150, 200 },
                _ => Array.Empty<int>()
            };
            return blinds.SequenceEqual(amounts.Select(s => (s, 2 * s, 0)));
        }

        private static bool HasLevels(List<BlindLevel> levels) {
            return levels != null && levels.Count > 0 && levels.All(level => level != null);
        }

        public void Save(BlindStructureLibrary library) {
            var directoryPath = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directoryPath)) {
                Directory.CreateDirectory(directoryPath);
            }

            var saveData = new BlindStructureSaveData {
                presetVersion = presetVersion,
                activeName = library.Active.name,
                structures = library.Structures.ToList()
            };
            var tempPath = filePath + ".tmp";
            File.WriteAllText(tempPath, JsonUtility.ToJson(saveData, true));
            if (File.Exists(filePath)) {
                File.Replace(tempPath, filePath, null);
            }
            else {
                File.Move(tempPath, filePath);
            }
        }
    }
}
