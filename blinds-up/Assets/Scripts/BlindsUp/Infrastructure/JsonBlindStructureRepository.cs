using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BlindsUp.Domain;
using UnityEngine;

namespace BlindsUp.Infrastructure {
    public class JsonBlindStructureRepository : IBlindStructureRepository {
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

        private static bool HasLevels(List<BlindLevel> levels) {
            return levels != null && levels.Count > 0 && levels.All(level => level != null);
        }

        public void Save(BlindStructureLibrary library) {
            var directoryPath = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directoryPath)) {
                Directory.CreateDirectory(directoryPath);
            }

            var saveData = new BlindStructureSaveData {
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
